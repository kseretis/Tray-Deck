using System.Runtime.InteropServices;
using TrayDeck.Models;

namespace TrayDeck;

/// <summary>Gets the same icons that Explorer shows.</summary>
internal static class ShellIcons
{
    private const uint AttributeDirectory = 0x10;
    private const uint AttributeNormal = 0x80;
    private const uint GetIcon = 0x100;
    private const uint UseFileAttributes = 0x10; // do not look at the disk, use the type only

    public static Bitmap? Get(Item item)
    {
        if (item is not Shortcut shortcut)
            return Load("folder", AttributeDirectory, GetIcon | UseFileAttributes);

        return Load(shortcut.Path, 0, GetIcon)
            ?? Load(shortcut.Path, AttributeNormal, GetIcon | UseFileAttributes); // the file is missing
    }

    private static Bitmap? Load(string path, uint attributes, uint flags)
    {
        var info = new SHFILEINFO();
        if (SHGetFileInfo(path, attributes, ref info, (uint)Marshal.SizeOf<SHFILEINFO>(), flags) == 0
            || info.hIcon == 0) return null;
        try
        {
            using var icon = Icon.FromHandle(info.hIcon);
            return icon.ToBitmap();
        }
        finally
        {
            DestroyIcon(info.hIcon);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string path, uint attributes, ref SHFILEINFO info, uint size, uint flags);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
