using System;
using System.IO;
using System.Runtime.InteropServices;

namespace AshLan
{
    internal static class ReplayExchangePicker
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        const int Capacity = 32768; // UTF-16 code units, including the terminator.
        const uint HideReadOnly = 0x4, NoChangeDir = 0x8, PathMustExist = 0x800,
            FileMustExist = 0x1000, NoTestFileCreate = 0x10000, Explorer = 0x80000,
            EnableSizing = 0x800000, DontAddToRecent = 0x2000000;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct OpenFileName
        {
            public int size;
            public IntPtr owner, instance, filter, customFilter;
            public int maxCustomFilter, filterIndex;
            public IntPtr file;
            public int maxFile;
            public IntPtr fileTitle;
            public int maxFileTitle;
            public IntPtr initialDir;
            public string title;
            public uint flags;
            public ushort fileOffset, fileExtension;
            public string defaultExtension;
            public IntPtr customData, hook, templateName, reserved;
            public uint reservedValue, flagsEx;
        }

        [DllImport("user32.dll", ExactSpelling = true)]
        static extern IntPtr GetActiveWindow();
        [DllImport("comdlg32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        static extern bool GetOpenFileNameW(ref OpenFileName options);
        [DllImport("comdlg32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        static extern bool GetSaveFileNameW(ref OpenFileName options);
        [DllImport("comdlg32.dll", ExactSpelling = true)]
        static extern uint CommDlgExtendedError();
#endif

        // Call on the window thread. The exporter must still commit without replacing a file.
        internal static string Pick(bool save)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            IntPtr file = IntPtr.Zero, filter = IntPtr.Zero;
            try
            {
                file = Marshal.AllocHGlobal(Capacity * sizeof(char));
                string initial = save ? "灰烬交汇_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".arkreplay" : "";
                Marshal.Copy((initial + "\0").ToCharArray(), 0, file, initial.Length + 1);
                // Embedded NULs separate the label and wildcard, followed by a second terminator.
                filter = Marshal.StringToHGlobalUni("灰烬交汇录像 (*.arkreplay)\0*.arkreplay\0");
                var options = new OpenFileName
                {
                    size = Marshal.SizeOf(typeof(OpenFileName)), owner = GetActiveWindow(),
                    filter = filter, filterIndex = 1, file = file, maxFile = Capacity,
                    defaultExtension = "arkreplay",
                    title = save ? "导出录像（请使用新文件名）" : "导入录像",
                    flags = Explorer | EnableSizing | HideReadOnly | NoChangeDir | PathMustExist |
                        DontAddToRecent | (save ? NoTestFileCreate : FileMustExist)
                };
                if (!(save ? GetSaveFileNameW(ref options) : GetOpenFileNameW(ref options)))
                {
                    uint error = CommDlgExtendedError();
                    if (error == 0) return null;
                    if (error == 0x3003) throw new IOException("录像路径过长，请选择较短的路径。");
                    throw new IOException("无法选择录像文件，系统错误 0x" + error.ToString("X") + "。");
                }
                string path = Marshal.PtrToStringUni(file);
                if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path))
                    throw new IOException("请选择完整的录像路径。");
                if (save && !Path.HasExtension(path)) path += ".arkreplay";
                if (!string.Equals(Path.GetExtension(path), ".arkreplay", StringComparison.OrdinalIgnoreCase))
                    throw new IOException("请选择 .arkreplay 录像文件。");
                if (save && (File.Exists(path) || Directory.Exists(path)))
                    throw new IOException("该名称已存在，请换一个名字导出。");
                return path;
            }
            finally
            {
                if (filter != IntPtr.Zero) Marshal.FreeHGlobal(filter);
                if (file != IntPtr.Zero) Marshal.FreeHGlobal(file);
            }
#else
            throw new PlatformNotSupportedException("录像文件选择仅支持 Windows 客户端。");
#endif
        }
    }
}
