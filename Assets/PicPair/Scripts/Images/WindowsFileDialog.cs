#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PicPair.Images
{
    /// <summary>Native Windows "Open file" dialog (comdlg32) with multi-select. Blocks the main thread while open.</summary>
    internal static class WindowsFileDialog
    {
        private const int OFN_ALLOWMULTISELECT = 0x00000200;
        private const int OFN_PATHMUSTEXIST = 0x00000800;
        private const int OFN_FILEMUSTEXIST = 0x00001000;
        private const int OFN_NOCHANGEDIR = 0x00000008;
        private const int OFN_EXPLORER = 0x00080000;
        private const int BufferChars = 32 * 1024;

        [StructLayout(LayoutKind.Sequential)]
        private struct OpenFileName
        {
            public int lStructSize;
            public IntPtr hwndOwner;
            public IntPtr hInstance;
            public IntPtr lpstrFilter;
            public IntPtr lpstrCustomFilter;
            public int nMaxCustFilter;
            public int nFilterIndex;
            public IntPtr lpstrFile;
            public int nMaxFile;
            public IntPtr lpstrFileTitle;
            public int nMaxFileTitle;
            public IntPtr lpstrInitialDir;
            public IntPtr lpstrTitle;
            public int Flags;
            public short nFileOffset;
            public short nFileExtension;
            public IntPtr lpstrDefExt;
            public IntPtr lCustData;
            public IntPtr lpfnHook;
            public IntPtr lpTemplateName;
            public IntPtr pvReserved;
            public int dwReserved;
            public int FlagsEx;
        }

        [DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW", ExactSpelling = true, SetLastError = true)]
        private static extern int GetOpenFileNameW(ref OpenFileName ofn);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr GetActiveWindow();

        /// <summary>Returns the selected file paths, or an empty list if the user cancelled.</summary>
        public static List<string> OpenImages(string title)
        {
            var result = new List<string>();
            // Filter pairs are separated by \0 and the list ends with \0\0. Marshal manually so embedded nulls survive.
            IntPtr filter = Marshal.StringToHGlobalUni("Ảnh (*.png;*.jpg;*.jpeg)\0*.png;*.jpg;*.jpeg\0\0");
            IntPtr titlePtr = Marshal.StringToHGlobalUni(title ?? "");
            IntPtr buffer = Marshal.AllocHGlobal(BufferChars * 2);
            try
            {
                // Zero the buffer: the dialog treats its first char as the initial file name.
                Marshal.Copy(new byte[BufferChars * 2], 0, buffer, BufferChars * 2);

                var ofn = new OpenFileName
                {
                    lStructSize = Marshal.SizeOf(typeof(OpenFileName)),
                    hwndOwner = GetActiveWindow(),
                    lpstrFilter = filter,
                    nFilterIndex = 1,
                    lpstrFile = buffer,
                    nMaxFile = BufferChars,
                    lpstrTitle = titlePtr,
                    Flags = OFN_EXPLORER | OFN_ALLOWMULTISELECT | OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR
                };

                if (GetOpenFileNameW(ref ofn) == 0) return result; // cancelled or error

                var chars = new char[BufferChars];
                Marshal.Copy(buffer, chars, 0, BufferChars);
                var parts = new List<string>();
                int start = 0;
                for (int i = 0; i < chars.Length; i++)
                {
                    if (chars[i] != '\0') continue;
                    if (i == start) break; // double null => end of list
                    parts.Add(new string(chars, start, i - start));
                    start = i + 1;
                }

                if (parts.Count == 1)
                {
                    result.Add(parts[0]); // single selection: full path
                }
                else if (parts.Count > 1)
                {
                    string dir = parts[0]; // multi selection: directory then file names
                    for (int i = 1; i < parts.Count; i++) result.Add(System.IO.Path.Combine(dir, parts[i]));
                }
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(filter);
                Marshal.FreeHGlobal(titlePtr);
                Marshal.FreeHGlobal(buffer);
            }
        }
    }
}
#endif
