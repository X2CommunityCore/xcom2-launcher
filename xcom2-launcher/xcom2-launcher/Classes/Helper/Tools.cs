using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace XCOM2Launcher.Helper {
    internal static class Tools {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(nameof(Tools));
        
        public static void StartProcess(string fileName, string arguments = "")
        {
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                Process.Start(fileName, arguments);
            }
            catch (Win32Exception ex)
            {
                Log.Warn($"Unable start process '{fileName}' {arguments}", ex);
                MessageBox.Show("Unable to open target process. " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {

                Cursor.Current = Cursors.Default;
            }

        }

        public static void HandleNavigateWebBrowserControl(object sender, WebBrowserNavigatingEventArgs args)
        {
            string url = args.Url.ToString();

            if (url.Equals("about:blank", System.StringComparison.InvariantCultureIgnoreCase))
            {
                return;
            }
                
            //cancel the current event
            args.Cancel = true;

            // open URLs in the user's default browser
            //Process.Start(e.Url.ToString());
            StartProcess(args.Url.ToString());
        }


        /// <summary>
        /// Writes the text <paramref name="content"/> to the file specified in <paramref name="path"/>.
        /// Used FileOptions.WriteThrough to write directly to disk.
        /// Creates a backup file with .bak extension.
        /// Creates a temporary file with .tmp extension that will be used to atomically replace the target file.
        /// </summary>
        /// <param name="path"></param>
        /// <param name="content"></param>
        public static void WriteTextToFileSave(string path, string content)
        {
            var backupFileName = path + ".bak";
            var tempFileName = path + ".tmp";

            var data = Encoding.UTF8.GetBytes(content);

            // Write data to temporary file
            using (var tempFile = File.Create(tempFileName, 4096, FileOptions.WriteThrough))
            {
                tempFile.Write(data, 0, data.Length);
            }

            // delete any existing backups
            if (File.Exists(backupFileName))
            {
                File.Delete(backupFileName);
            }

            // replace the content
            if (File.Exists(path))
            {
                File.Replace(tempFileName, path, backupFileName);
            }
            else
            {
                File.Move(tempFileName, path);
            }
        }

        public static string GetRtfEscapedString(string s)
        {
            var sb = new StringBuilder();

            foreach (var c in s)
            {
                if (c == '\\' || c == '{' || c == '}')
                {
                    // \, { and } are RTF control chars and need to be escaped
                    sb.Append(@"\" + c);
                }
                else sb.Append(c);
            }

            return sb.ToString();
        }

        // <summary>
        // Processes the input string translating all unicode characters to RTF format using different fonts for different languages.
        // This is necessary because the usual default fonts does not support CJK characters so they are not correctly displayed in Wine/Proton.
        // Output: Complete RTF string with header and font table.
        // </summary>
        public static string ConvertUnicodeToRTF(string s)
        { 
            var sb = new StringBuilder();

            var rtfHeader = @"{\rtf1\ansi\deff0{\fonttbl" +
                    @"{\f0\fnil\fcharset0 Segoe UI;}{\f1\fnil\fcharset134 Microsoft YaHei;}" +
                    @"{\f2\fnil\fcharset129 Malgun Gothic;}}\fs18\f0 ";

            int currentLang = 0; // 0 = Segoe UI; 1 = Microsoft YaHei; 2 = Malgun Gothic    

            // Inserts a space after every 7 CJK characters to avoid line breaking issues.
            int charCount = 0;
            void InsertSpace()
            {
                if (charCount >= 6)
                {
                    sb.Append(@" ");
                    charCount = 0;
                }
                else charCount++;
            }

            foreach (var c in s)
            {
                if (c <= 0x7f) // Latin characters
                {
                    if (currentLang != 0)
                    {
                        sb.Append(@"\f0 ");
                        currentLang = 0;
                    }
                    sb.Append(c);
                }
                else if ((c >= 0xAC00) && (c <= 0xD7AF) || // Hangul Syllables
                         (c >= 0x1100) && (c <= 0x11FF) || // Hangul Jamo
                         (c >= 0x3130) && (c <= 0x318F))   // Hangul Compatibility Jamo
                {
                    if (currentLang != 2)
                    {
                        sb.Append(@"\f2 ");
                        currentLang = 2;
                    }
                    sb.Append(@"\u" + (short)c + "?");
                    InsertSpace();
                }
                else if ((c >= 0x3000 && c <= 0x30FF) || // Hiragana, Katakana y puntuación CJK
                         (c >= 0x31F0 && c <= 0x31FF) || // Katakana Phonetic Extensions
                         (c >= 0x3400 && c <= 0x4DBF) || // CJK Extension A
                         (c >= 0x4E00 && c <= 0x9FFF) || // CJK Unified Ideographs
                         (c >= 0xF900 && c <= 0xFAFF) || // CJK Compatibility Ideographs
                         (c >= 0xFF00 && c <= 0xFFEF) || // Fullwidth ASCII y Halfwidth Katakana
                         (c >= 0x2190 && c <= 0x27BF) || // Arrows, geometric shapes, stars and symbols
                         (c >= 0x2B00 && c <= 0x2BFF))   // Additional diamonds, stars and arrows (⭐, ⬥)
                {
                    if (currentLang != 1)
                    {
                        sb.Append(@"\f1 ");
                        currentLang = 1;
                    }
                    if ((c >= 0x2700 && c <= 0x27BF) || (c >= 0x2B00 && c <= 0x2BFF))
                    {
                        // Specific dingbats and modern arrows/stars that are missing in Microsoft YaHei font.
                        switch (c)
                        {
                            case '\u2713': // ✓ Check
                            case '\u2714': // ✔ Check
                                sb.Append("+"); // o \u8226? (•)
                                break;
                            case '\u2715': // ✕ Cross
                            case '\u2716': // ✖ Cross
                            case '\u2717': // ✗ Cross
                            case '\u2718': // ✘ Cross
                                sb.Append("x");
                                break;
                            case '\u2794': // ➔ Arrow
                            case '\u279C': // ➜ Arrow
                            case '\u27A1': // ➡ Arrow
                            case '\u27A4': // ➤ Arrow
                                sb.Append(@"\u8594?"); // → Standard Arrow
                                break;
                            default: // Other stars, diamonds and decorative symbols (✦, ✧, ❖, ⭐, etc.)
                                sb.Append(@"\u9670?"); // ◆ Black Diamond (or \u9733? for ★)
                                break;
                        }
                    }
                    else
                    {
                        sb.Append(@"\u" + (short)c + "?");
                        InsertSpace();
                    }
                }
                else if (c > 0x7f)
                { 
                    if (currentLang != 0)
                    {
                        sb.Append(@"\f0 ");
                        currentLang = 0;
                    }
                    // In RTF, every char above 7-bit ASCII needs to be escaped.
                    sb.Append(@"\u" + (short)c + "?");
                }
            }

            return $"{rtfHeader}{sb.ToString()}}}";
        }

        public static bool CompareDirectories(string dir1, string dir2)
        {
            if (dir1 == null || dir2 == null)
            {
                return false;
            }

            // Trim/ignore trailing directory separators for the comparison
            dir1 = dir1.TrimEnd(Path.DirectorySeparatorChar).TrimEnd(Path.AltDirectorySeparatorChar);
            dir2 = dir2.TrimEnd(Path.DirectorySeparatorChar).TrimEnd(Path.AltDirectorySeparatorChar);

            // Create DirectoryInfo to get a consistent directory style for comparison
            var dirInfo1 = new DirectoryInfo(dir1);
            var dirInfo2 = new DirectoryInfo(dir2);
            var result = string.Compare(dirInfo1.FullName, dirInfo2.FullName, StringComparison.InvariantCultureIgnoreCase);

            return result == 0;
        }
        
        public static long CalculateDirectorySize(string path)
        {
            long size = 0;
            var fileEntries = Directory.GetFiles(path);

            foreach (string fileName in fileEntries)
            {
                Interlocked.Add(ref size, new FileInfo(fileName).Length);
            }
            
            var subdirs = Directory.GetDirectories(path);
            
            Parallel.For<long>(0, subdirs.Length, () => 0, (i, loop, subtotal) =>
                {
                    if ((File.GetAttributes(subdirs[i]) & FileAttributes.ReparsePoint) != FileAttributes.ReparsePoint)
                    {
                        subtotal += CalculateDirectorySize(subdirs[i]);
                        return subtotal;
                    }
                    return 0;
                },
                x => Interlocked.Add(ref size, x)
            );
            
            return size;
        }
    }
}
