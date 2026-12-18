using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

// O .NET Framework só oferece o seletor de pastas antigo; este é o do próprio Explorer.
static class FolderPicker
{
    const int PickFolders = 0x20, ForceFileSystem = 0x40;
    const int Cancelled = unchecked((int)0x800704C7);
    const uint FileSystemPath = 0x80058000;

    public static string Show(Window owner)
    {
        var dialog = (IFileDialog)new FileOpenDialog();
        try
        {
            dialog.SetOptions(PickFolders | ForceFileSystem);
            dialog.SetTitle("Selecionar pasta");
            int result = dialog.Show(new WindowInteropHelper(owner).Handle);
            if (result == Cancelled) return null;
            Marshal.ThrowExceptionForHR(result);
            IShellItem item;
            dialog.GetResult(out item);
            string path;
            item.GetDisplayName(FileSystemPath, out path);
            return path;
        }
        finally { Marshal.ReleaseComObject(dialog); }
    }

    [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    class FileOpenDialog { }

    // A ordem dos métodos é a da interface COM; os não usados só guardam posição.
    [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog
    {
        [PreserveSig] int Show(IntPtr owner);
        void SetFileTypes();
        void SetFileTypeIndex();
        void GetFileTypeIndex();
        void Advise();
        void Unadvise();
        void SetOptions(int options);
        void GetOptions();
        void SetDefaultFolder();
        void SetFolder();
        void GetFolder();
        void GetCurrentSelection();
        void SetFileName();
        void GetFileName();
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel();
        void SetFileNameLabel();
        void GetResult(out IShellItem item);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem
    {
        void BindToHandler();
        void GetParent();
        void GetDisplayName(uint form, [MarshalAs(UnmanagedType.LPWStr)] out string name);
    }
}
