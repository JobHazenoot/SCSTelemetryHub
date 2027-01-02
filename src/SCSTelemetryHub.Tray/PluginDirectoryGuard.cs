using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using static SCSTelemetryHub.Tray.UiLanguage;

namespace SCSTelemetryHub.Tray;

internal sealed class PluginDirectoryGuard : IDisposable
{
    private const uint ListDirectoryAndReadAttributes = 0x81;
    private const uint OpenExisting = 3;
    private const uint OpenDirectory = 0x02000000;
    private const uint OpenReparsePoint = 0x00200000;
    private const int FileAttributeTagInfo = 9;
    private readonly List<SafeFileHandle> _directories = [];

    public static PluginDirectoryGuard Open(string destination, bool create)
    {
        var target = new DirectoryInfo(destination);
        string root = target.Root.FullName;
        if (root.Length != 3 || root[1] != ':' || new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Removable))
            throw UnsafeFolder();

        var path = new Stack<DirectoryInfo>();
        for (var directory = target; directory is not null; directory = directory.Parent)
            path.Push(directory);

        var guard = new PluginDirectoryGuard();
        try
        {
            while (path.TryPop(out var directory))
            {
                if (create && path.Count == 0) directory.Create();
                // Keep each parent open without delete sharing until the update completes.
                var handle = CreateFile(directory.FullName, ListDirectoryAndReadAttributes, FileShare.Read | FileShare.Write,
                    IntPtr.Zero, OpenExisting, OpenDirectory | OpenReparsePoint, IntPtr.Zero);
                guard._directories.Add(handle);
                if (handle.IsInvalid ||
                    !GetFileInformationByHandleEx(handle, FileAttributeTagInfo, out var info, 8) ||
                    (info.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
                    throw UnsafeFolder();
            }
            return guard;
        }
        catch
        {
            guard.Dispose();
            throw;
        }
    }

    public static void CheckFile(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
                throw UnsafeFolder();
        }
        catch (FileNotFoundException) { }
    }

    private static IOException UnsafeFolder() => new(T("UnsafeAdminPluginFolder"));

    public void Dispose()
    {
        for (int index = _directories.Count - 1; index >= 0; index--)
            _directories[index].Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AttributeTagInfo
    {
        public FileAttributes Attributes;
        public uint ReparseTag;
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern SafeFileHandle CreateFile(string fileName, uint access, FileShare shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flags, IntPtr template);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int informationClass,
        out AttributeTagInfo information, uint size);
}
