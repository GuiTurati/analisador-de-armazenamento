using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

// Implementa INotifyPropertyChanged vazio porque, sem ele, os bindings do WPF prendem a árvore inteira na memória.
public sealed class Node : INotifyPropertyChanged
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("pt-BR");

    public readonly Node Parent;
    public readonly string Name; // na raiz, é o caminho completo
    public long Size;
    public string Note;

    public Node(Node parent, string name, bool isFolder)
    {
        Parent = parent;
        Name = name;
        if (isFolder) Children = new List<Node>();
    }

    public List<Node> Children { get; private set; } // null para arquivos
    public bool Expanded { get; set; }
    public bool IsFolder { get { return Children != null; } }

    public string Label
    {
        get
        {
            string label = Name;
            if (Parent == null)
            {
                string trimmed = Name.TrimEnd('\\');
                string last = trimmed.Substring(trimmed.LastIndexOf('\\') + 1);
                if (!last.EndsWith(":")) label = last;
            }
            return Note == null ? label : label + " (" + Note + ")";
        }
    }

    public string FullPath
    {
        get
        {
            string path = Name;
            for (Node n = Parent; n != null; n = n.Parent) path = n.Name.TrimEnd('\\') + "\\" + path;
            return path;
        }
    }

    public double Percent
    {
        get { return Parent == null ? 100 : Parent.Size == 0 ? 0 : 100.0 * Size / Parent.Size; }
    }

    public string PercentText { get { return Percent.ToString("0", Culture) + "%"; } }
    public string SizeText { get { return Format(Size); } }

    public static string Format(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB", "PB" };
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return value.ToString(unit == 0 ? "0" : "0.0", Culture) + " " + units[unit];
    }

    public override string ToString() { return Label + ", " + SizeText; }

    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged { add { } remove { } }
}

// shortcut: hard links contam uma vez por nome, como no Explorer; deduplicar por FileId se C:\Windows precisar de exatidão.
public sealed class Scanner
{
    long items, bytes;

    public long Items { get { return Interlocked.Read(ref items); } }
    public long Bytes { get { return Interlocked.Read(ref bytes); } }
    public int Unreadable { get; private set; }

    public Node Run(string path, CancellationToken cancel)
    {
        var root = new Node(null, path, true);
        var folders = new List<Node> { root };
        IntPtr buffer = Marshal.AllocHGlobal(BufferSize);
        try
        {
            for (int i = 0; i < folders.Count; i++)
            {
                cancel.ThrowIfCancellationRequested();
                if (!ReadFolder(folders[i], folders, buffer))
                {
                    folders[i].Note = "sem acesso";
                    Unreadable++;
                }
            }
        }
        finally { Marshal.FreeHGlobal(buffer); }

        // As subpastas vêm sempre depois da pasta-mãe na lista, então de trás para frente elas já estão somadas.
        for (int i = folders.Count - 1; i >= 0; i--)
        {
            Node folder = folders[i];
            foreach (Node child in folder.Children) folder.Size += child.Size;
            folder.Children.Sort(BySizeThenName);
            folder.Children.TrimExcess();
        }
        return root;
    }

    static int BySizeThenName(Node a, Node b)
    {
        int bySize = b.Size.CompareTo(a.Size);
        return bySize != 0 ? bySize : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
    }

    bool ReadFolder(Node folder, List<Node> folders, IntPtr buffer)
    {
        using (SafeFileHandle handle = CreateFile(LongPath(folder.FullPath), FileListDirectory, ShareAll,
            IntPtr.Zero, OpenExisting, BackupSemantics, IntPtr.Zero))
        {
            if (handle.IsInvalid) return false;
            while (GetFileInformationByHandleEx(handle, FileFullDirectoryInfo, buffer, BufferSize))
            {
                long count = 0, sum = 0;
                for (IntPtr entry = buffer; ; )
                {
                    // Posições dos campos de FILE_FULL_DIR_INFO.
                    int next = Marshal.ReadInt32(entry, 0);
                    long allocated = Marshal.ReadInt64(entry, 48);
                    int attributes = Marshal.ReadInt32(entry, 56);
                    int nameBytes = Marshal.ReadInt32(entry, 60);
                    int reparseTag = Marshal.ReadInt32(entry, 64);
                    string name = Marshal.PtrToStringUni(IntPtr.Add(entry, 68), nameBytes / 2);

                    if (name != "." && name != "..")
                    {
                        bool isLink = (attributes & AttributeReparsePoint) != 0 && (reparseTag & NameSurrogate) != 0;
                        bool isFolder = (attributes & AttributeDirectory) != 0 && !isLink;
                        var node = new Node(folder, name, isFolder);
                        // A compactação de sistema (CompactOS) aparece como 0 na listagem da pasta; só o próprio arquivo informa o tamanho.
                        if (!isFolder && !isLink && allocated == 0 && Marshal.ReadInt64(entry, 40) > 0)
                            allocated = CompressedSize(node.FullPath);
                        if (isLink) node.Note = "atalho";
                        if (isFolder) folders.Add(node);
                        else { node.Size = allocated; sum += allocated; }
                        folder.Children.Add(node);
                        count++;
                    }
                    if (next == 0) break;
                    entry = IntPtr.Add(entry, next);
                }
                Interlocked.Add(ref items, count);
                Interlocked.Add(ref bytes, sum);
            }
            int error = Marshal.GetLastWin32Error();
            return error == ErrorNoMoreFiles || error == ErrorFileNotFound;
        }
    }

    static long CompressedSize(string path)
    {
        uint high, low = GetCompressedFileSize(LongPath(path), out high);
        if (low == uint.MaxValue && Marshal.GetLastWin32Error() != 0) return 0;
        return ((long)high << 32) + low;
    }

    // O prefixo \\?\ permite caminhos com mais de 260 caracteres.
    public static string LongPath(string path)
    {
        if (path.StartsWith(@"\\?\")) return path;
        return path.StartsWith(@"\\") ? @"\\?\UNC\" + path.Substring(2) : @"\\?\" + path;
    }

    const int BufferSize = 64 * 1024;
    const int FileFullDirectoryInfo = 14;
    const int FileListDirectory = 1, ShareAll = 7, OpenExisting = 3, BackupSemantics = 0x02000000;
    const int AttributeDirectory = 0x10, AttributeReparsePoint = 0x400, NameSurrogate = 0x20000000;
    const int ErrorFileNotFound = 2, ErrorNoMoreFiles = 18;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string name, int access, int share, IntPtr security, int mode, int flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int infoClass, IntPtr buffer, int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern uint GetCompressedFileSize(string path, out uint high);
}
