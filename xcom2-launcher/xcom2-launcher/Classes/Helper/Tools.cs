using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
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

        #region Wine
        // Helper used to detect if AML is running under Wine/Proton.
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        private static readonly Lazy<bool> _isRunningUnderWine = new Lazy<bool>(() =>
        {
            try
            {
                IntPtr hModule = GetModuleHandle("ntdll.dll");
                if (hModule == IntPtr.Zero)
                {
                    return false;
                }

                bool isWine = GetProcAddress(hModule, "wine_get_version") != IntPtr.Zero;
                if (isWine) Log.Info("Wine/Proton detected.");
                    Log.Info("Wine/Proton detected.");
                return isWine;
            }
            catch (Exception ex)
            {
                Log.Error("Failed to get wine version/status.", ex);
                return false;
            }
        });

        public static bool IsRunningUnderWine => _isRunningUnderWine.Value;
        #endregion
    }
}
