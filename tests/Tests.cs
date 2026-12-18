using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

// Cria uma pasta temporária com casos conhecidos e confere o que o programa mede.
static class Tests
{
    static int failures;

    static int Main()
    {
        string root = Path.Combine(Path.GetTempPath(), "analisador-" + Guid.NewGuid().ToString("N"));
        string outside = root + "-fora";
        string denied = Path.Combine(root, "negada");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(outside);
        try
        {
            // Em pasta já compactada o NTFS compacta depois, em segundo plano, e o resultado varia.
            Cmd("compact /u \"" + root + "\"");
            Write(Path.Combine(root, "solto.bin"), 10000);
            Write(Path.Combine(root, "a", "grande.bin"), 1000000);
            Write(Path.Combine(root, "a", "b", "pequeno.bin"), 50000);
            Write(Path.Combine(root, "vazio.bin"), 0);
            Write(Path.Combine(outside, "nao-contar.bin"), 5000000);
            Write(Path.Combine(denied, "oculto.bin"), 20000);
            File.WriteAllBytes(Path.Combine(root, "compactado.bin"), new byte[4000000]);
            Cmd("compact /c \"" + Path.Combine(root, "compactado.bin") + "\"");
            File.WriteAllText(Path.Combine(root, "sistema.bin"), string.Concat(Enumerable.Range(0, 200000)));
            Cmd("compact /c /exe:xpress4k \"" + Path.Combine(root, "sistema.bin") + "\"");
            File.Copy(Path.Combine(root, "a", "grande.bin"), Path.Combine(root, "a", "copia.bin"));
            Cmd("mklink /H \"" + Path.Combine(root, "a", "b", "link.bin") + "\" \"" + Path.Combine(root, "a", "grande.bin") + "\"");
            Cmd("mklink /J \"" + Path.Combine(root, "juncao") + "\" \"" + outside + "\"");
            Cmd("icacls \"" + denied + "\" /deny *S-1-1-0:(RD)");

            string deep = root;
            for (int i = 0; i < 6; i++)
            {
                deep = Path.Combine(deep, new string('x', 60));
                CreateDirectory(Scanner.LongPath(deep), IntPtr.Zero);
            }
            Write(outside + "\\fundo.bin", 30000);
            MoveFile(outside + "\\fundo.bin", Scanner.LongPath(deep + "\\fundo.bin"));

            var scanner = new Scanner();
            Node result = scanner.Run(root, CancellationToken.None);
            Node a = Child(result, "a");

            Check("arquivo solto", Child(result, "solto.bin").Size == OnDisk(Path.Combine(root, "solto.bin")));
            long big = OnDisk(Path.Combine(root, "a", "grande.bin"));
            Check("link físico conta uma vez", Child(a, "grande.bin").Size == big && Child(Child(a, "b"), "link.bin").Size == 0 && Child(Child(a, "b"), "link.bin").Note == "link, já contado");
            Check("cópia idêntica conta inteira", Child(a, "copia.bin").Size == big && Child(a, "copia.bin").Note == null);
            Check("soma da subpasta", a.Size == 2 * big + OnDisk(Path.Combine(root, "a", "b", "pequeno.bin")));
            Check("arquivo vazio", Child(result, "vazio.bin").Size == 0);
            Check("compactado ocupa menos", Child(result, "compactado.bin").Size == OnDisk(Path.Combine(root, "compactado.bin")) && Child(result, "compactado.bin").Size < 4000000);
            Node system = Child(result, "sistema.bin");
            Check("compactação de sistema", system.Size > 0 && system.Size < 1000000 && system.Size == OnDisk(system.FullPath));
            Check("junção não é seguida", Child(result, "juncao").Size == 0 && !Child(result, "juncao").IsFolder);
            Check("pasta sem acesso", scanner.Unreadable == 1 && Child(result, "negada").Protected && Child(result, "negada").SizeText == "–");
            Check("pasta sem acesso fica no fim", result.Children.Last().Name == "negada");
            Check("caminho longo", Child(result, new string('x', 60)).Size >= 30000);
            Check("raiz é a soma", result.Size == result.Children.Sum(c => c.Size) && result.Size == scanner.Bytes);
            Check("ordem decrescente", result.Children.Zip(result.Children.Skip(1), (x, y) => x.Size >= y.Size).All(ok => ok));
            Check("caminho completo", Child(a, "b").FullPath == Path.Combine(root, "a", "b"));

            var missing = new Scanner();
            missing.Run(Path.Combine(root, "nao-existe"), CancellationToken.None);
            Check("pasta inexistente", missing.Unreadable == 1);

            bool cancelled = false;
            try { new Scanner().Run(root, new CancellationToken(true)); }
            catch (OperationCanceledException) { cancelled = true; }
            Check("cancelamento", cancelled);
            Check("progresso", new Scanner().Progress == 0 && scanner.Progress == 1 && missing.Progress == 1);

            var blocks = Treemap.Folders(result, new Rect(0, 0, 600, 400));
            Check("mapa sem arquivos", blocks.Count > 0 && blocks.All(b => b.Key.IsFolder));
            Check("mapa proporcional", blocks.All(b => Near(b.Value.Width * b.Value.Height, 240000.0 * b.Key.Size / result.Size)));
        }
        finally
        {
            Cmd("icacls \"" + denied + "\" /remove:d *S-1-1-0");
            Cmd("rd /s /q \"" + Scanner.LongPath(root) + "\"");
            Cmd("rd /s /q \"" + outside + "\"");
        }

        Rect[] rects = Treemap.Layout(new double[] { 6, 6, 4, 3, 2, 2, 1 }, new Rect(0, 0, 600, 400));
        Check("layout preenche a área", Near(rects.Sum(r => r.Width * r.Height), 240000));
        Check("layout dentro da área", rects.All(r => r.Right <= 600.001 && r.Bottom <= 400.001));
        Check("layout sem sobreposição", !rects.Any(r => rects.Any(o => o != r && Overlaps(r, o))));
        Check("formato", Node.Format(0) == "0 B" && Node.Format(1536) == "1,5 KB" && Node.Format(48L << 30) == "48,0 GB");

        Check("espaço em uso do disco", Node.DiskUsageText(80L << 30, 90L << 30) == "O Windows informa 90,0 GB em uso. Os 10,0 GB restantes não puderam ser identificados.");
        Check("disco sem restante", Node.DiskUsageText(90L << 30, 80L << 30) == "O Windows informa 80,0 GB em uso.");

        Console.WriteLine(failures == 0 ? "Todos os testes passaram." : failures + " teste(s) falharam.");
        return failures == 0 ? 0 : 1;
    }

    static void Check(string name, bool ok)
    {
        Console.WriteLine((ok ? "ok     " : "FALHOU ") + name);
        if (!ok) failures++;
    }

    static Node Child(Node parent, string name) { return parent.Children.Single(c => c.Name == name); }
    static bool Near(double a, double b) { return Math.Abs(a - b) < 0.01; }

    static bool Overlaps(Rect a, Rect b)
    {
        a.Intersect(b);
        return !a.IsEmpty && a.Width > 0.001 && a.Height > 0.001;
    }

    static void Write(string path, int size)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var data = new byte[size];
        new Random(1).NextBytes(data);
        File.WriteAllBytes(path, data);
    }

    // Medida independente da usada pelo programa: tamanho compactado arredondado para o cluster.
    static long OnDisk(string path)
    {
        uint high, sectors, bytes, free, total;
        uint low = GetCompressedFileSize(path, out high);
        GetDiskFreeSpace(Path.GetPathRoot(path), out sectors, out bytes, out free, out total);
        long size = ((long)high << 32) + low, cluster = (long)sectors * bytes;
        return (size + cluster - 1) / cluster * cluster;
    }

    static void Cmd(string command)
    {
        var info = new ProcessStartInfo("cmd.exe", "/c \"" + command + "\" >nul 2>&1") { UseShellExecute = false, CreateNoWindow = true };
        using (Process p = Process.Start(info)) p.WaitForExit();
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern uint GetCompressedFileSize(string path, out uint high);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetDiskFreeSpace(string root, out uint sectors, out uint bytes, out uint free, out uint total);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool CreateDirectory(string path, IntPtr security);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool MoveFile(string from, string to);
}
