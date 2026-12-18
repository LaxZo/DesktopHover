using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DesktopHover
{
    internal static partial class DocumentPreviewWorker
    {
        private const string ArchiveArgument = "--archive-list";
        private const int TooManyEntries = 10, ReaderMissing = 11;
        private const int MaxListingBytes = 8 * 1024 * 1024;

        internal static void ListArchive(FileInfo file, CancellationToken token, Action<string, long, bool> add)
        {
            token.ThrowIfCancellationRequested();
            if (!IsLocalFile(file.FullName)) throw new InvalidDataException();
            // Opening here also preserves normal sharing violations for pinned retry.
            string format = ArchiveFormat(file.FullName);
            int code;
            string path = QuoteArgument(file.FullName);
            byte[] data = ReadListing(typeof(DocumentPreviewWorker).Assembly.Location, ArchiveArgument + " " + path, token, out code);
            if (code == TooManyEntries) throw new ArchiveListing.EntryLimitException();
            if (code == 0)
            {
                using (var input = new BinaryReader(new MemoryStream(data, false), Encoding.UTF8))
                {
                    while (input.BaseStream.Position < data.Length)
                        add(input.ReadString(), input.ReadInt64(), input.ReadBoolean());
                }
                return;
            }

            // Older Windows builds may lack the system reader or a format handler.
            // Only use a local installation. Never resolve an executable beside the archive.
            if (code != ReaderMissing) throw new InvalidDataException();
            string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "7-Zip", "7z.exe");
            if (!Path.IsPathRooted(exe) || !File.Exists(exe)) throw new InvalidDataException();
            data = ReadListing(exe, "l -slt -ba -sccUTF-8 -bd -bse0 -t" + format + " -- " + path, token, out code);
            if (code != 0) throw new InvalidDataException();
            ParseSevenZip(Encoding.UTF8.GetString(data), add);
        }

        private static string ArchiveFormat(string path)
        {
            using (var input = new BinaryReader(new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete)))
            {
                byte[] start = input.ReadBytes(8);
                if (start.Length == 8)
                {
                    string signature = BitConverter.ToString(start);
                    if (String.Equals(Path.GetExtension(path), ".7z", StringComparison.OrdinalIgnoreCase) &&
                        signature.StartsWith("37-7A-BC-AF-27-1C-", StringComparison.Ordinal)) return "7z";
                    if (String.Equals(Path.GetExtension(path), ".rar", StringComparison.OrdinalIgnoreCase) ||
                        String.Equals(Path.GetExtension(path), ".cbr", StringComparison.OrdinalIgnoreCase))
                    {
                        if (signature == "52-61-72-21-1A-07-01-00") return "rar5";
                        if (signature.StartsWith("52-61-72-21-1A-07-00-", StringComparison.Ordinal)) return "rar";
                    }
                }
                throw new InvalidDataException();
            }
        }

        private static byte[] ReadListing(string executable, string arguments, CancellationToken token, out int exitCode)
        {
            var start = new ProcessStartInfo(executable, arguments) {
                UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardOutput = true, RedirectStandardInput = true, WorkingDirectory = Environment.SystemDirectory
            };
            token.ThrowIfCancellationRequested();
            Process worker = Process.Start(start);
            if (worker == null) throw new IOException();
            try
            {
                worker.StandardInput.Close();
                Stream pipe = worker.StandardOutput.BaseStream;
                var elapsed = Stopwatch.StartNew();
                var read = Task.Run(delegate
                {
                    using (var buffer = new MemoryStream())
                    {
                        var block = new byte[8192];
                        int count;
                        while ((count = pipe.Read(block, 0, block.Length)) > 0)
                        {
                            if (buffer.Length + count > MaxListingBytes) throw new InvalidDataException();
                            buffer.Write(block, 0, count);
                        }
                        return buffer.ToArray();
                    }
                });
                while (!worker.WaitForExit(30))
                {
                    token.ThrowIfCancellationRequested();
                    if (read.IsFaulted) read.GetAwaiter().GetResult();
                    // A small listing can finish between WaitForExit and the memory
                    // sample. In that case the exit code and pipe are still valid.
                    long bytes;
                    try { worker.Refresh(); bytes = worker.PrivateMemorySize64; }
                    catch (InvalidOperationException)
                    {
                        if (worker.WaitForExit(100)) break;
                        throw;
                    }
                    if (elapsed.ElapsedMilliseconds > ShellTimeoutMilliseconds || bytes > 256L * 1024 * 1024)
                        throw new InvalidDataException("Archive listing exceeded preview limits.");
                }
                token.ThrowIfCancellationRequested();
                exitCode = worker.ExitCode;
                if (!read.Wait(1000, token)) throw new InvalidDataException();
                return read.GetAwaiter().GetResult();
            }
            finally { CleanupWorker(worker, null, null, false); }
        }

        internal static void ParseSevenZip(string listing, Action<string, long, bool> add)
        {
            using (var lines = new StringReader(listing + "\n\n"))
            {
                string path = null, line;
                long size = -1;
                bool folder = false;
                while ((line = lines.ReadLine()) != null)
                {
                    if (line.Length == 0 && path != null)
                    {
                        if (size < 0 && !folder) throw new InvalidDataException();
                        add(path, size, folder);
                        path = null; folder = false; size = -1;
                    }
                    else if (line.StartsWith("Path = ", StringComparison.Ordinal)) path = line.Substring(7);
                    else if (line.StartsWith("Size = ", StringComparison.Ordinal))
                    {
                        if (!Int64.TryParse(line.Substring(7), NumberStyles.None, CultureInfo.InvariantCulture, out size))
                            throw new InvalidDataException();
                    }
                    else if (line == "Folder = +" || line.StartsWith("Attributes = D", StringComparison.Ordinal)) folder = true;
                }
            }
        }

        // Only this short-lived child calls the native format readers. No payload
        // is opened or extracted. Only bounded names, sizes and folder flags cross the pipe.
        private static int RunArchiveWorker(string[] args)
        {
            if (args.Length != 2 || !IsLocalFile(args[1])) return 1;
            using (var watchdog = new System.Threading.Timer(_ => Environment.Exit(3), null,
                ShellTimeoutMilliseconds + 1500, Timeout.Infinite))
            try
            {
                SetErrorMode(0x0001 | 0x0002 | 0x8000);
                string format = ArchiveFormat(args[1]);
                IntPtr reader = NativeArchive.archive_read_new();
                if (reader == IntPtr.Zero) return ReaderMissing;
                try
                {
                    int supported = format == "7z" ? NativeArchive.archive_read_support_format_7zip(reader) :
                        format == "rar5" ? NativeArchive.archive_read_support_format_rar5(reader) :
                        NativeArchive.archive_read_support_format_rar(reader);
                    if (supported != 0) return ReaderMissing;
                    if (NativeArchive.archive_read_open_filename_w(reader, args[1], (UIntPtr)65536) != 0) return 1;
                    using (var output = new BinaryWriter(Console.OpenStandardOutput(), Encoding.UTF8))
                    {
                        int count = 0;
                        while (true)
                        {
                            IntPtr entry;
                            int status = NativeArchive.archive_read_next_header(reader, out entry);
                            if (status == 1) return 0; // ARCHIVE_EOF
                            if (status != 0 || entry == IntPtr.Zero) return 1;
                            if (++count > DocumentArchiveGuard.MaximumEntries) return TooManyEntries;
                            string name = Marshal.PtrToStringUni(NativeArchive.archive_entry_pathname_w(entry));
                            if (String.IsNullOrEmpty(name)) return 1;
                            output.Write(name.Length > 501 ? name.Substring(0, 501) : name);
                            output.Write(NativeArchive.archive_entry_size(entry));
                            output.Write(NativeArchive.archive_entry_filetype(entry) == 0x4000);
                        }
                    }
                }
                finally { NativeArchive.archive_read_free(reader); }
            }
            catch (DllNotFoundException) { return ReaderMissing; }
            catch (EntryPointNotFoundException) { return ReaderMissing; }
            catch (BadImageFormatException) { return ReaderMissing; }
            catch { return 1; }
        }

        private static class NativeArchive
        {
            private const string Library = "archiveint.dll";
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library)]
            internal static extern IntPtr archive_read_new();
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library)]
            internal static extern int archive_read_support_format_7zip(IntPtr reader);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library)]
            internal static extern int archive_read_support_format_rar(IntPtr reader);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library)]
            internal static extern int archive_read_support_format_rar5(IntPtr reader);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library, CharSet = CharSet.Unicode, ExactSpelling = true)]
            internal static extern int archive_read_open_filename_w(IntPtr reader, string path, UIntPtr blockSize);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library)]
            internal static extern int archive_read_next_header(IntPtr reader, out IntPtr entry);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library)]
            internal static extern IntPtr archive_entry_pathname_w(IntPtr entry);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library)]
            internal static extern long archive_entry_size(IntPtr entry);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library)]
            internal static extern int archive_entry_filetype(IntPtr entry);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Library)]
            internal static extern int archive_read_free(IntPtr reader);
        }
    }
}
