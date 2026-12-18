using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Threading;

namespace DesktopHover
{
    internal static class ArchiveListing
    {
        internal sealed class EntryLimitException : IOException { }

        internal static bool Supports(string path)
        {
            string ext = Path.GetExtension(path ?? "").ToLowerInvariant();
            return ext == ".cbz" || ext == ".cbr" || ext == ".epub" || ext == ".zip" || ext == ".7z" || ext == ".rar" || ext == ".edoc" || ext == ".asice";
        }

        internal static TextPreviewContent Load(FileInfo file, CancellationToken cancellation)
        {
            string extension = file.Extension.ToLowerInvariant();
            bool signed = extension == ".edoc" || extension == ".asice";
            var rows = new List<string[]>();
            int files = 0, entries = 0;
            bool shortened = false;
            Action<string, long, bool> add = delegate(string path, long size, bool folder)
            {
                cancellation.ThrowIfCancellationRequested();
                if (++entries > DocumentArchiveGuard.MaximumEntries) throw new EntryLimitException();
                if (!folder) files++;
                string name = path.Replace('\\', '/');
                if (folder && !name.EndsWith("/", StringComparison.Ordinal)) name += "/";
                if (name.Length > 500) { shortened = true; name = name.Substring(0, 499) + "…"; }
                string display = TextPreviewContent.NormalizeLine(name, 0, name.Length);
                rows.Add(new[] { display, folder || size < 0 ? "—" : size.ToString(CultureInfo.InvariantCulture) + " B" });
            };
            if (extension == ".7z" || extension == ".rar" || extension == ".cbr")
                DocumentPreviewWorker.ListArchive(file, cancellation, add);
            else using (var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                bool entryLimitExceeded;
                if (!DocumentArchiveGuard.CheckDirectory(stream, cancellation, out entryLimitExceeded))
                {
                    if (entryLimitExceeded) throw new EntryLimitException();
                    throw new InvalidDataException("Unsupported archive directory.");
                }
                stream.Position = 0;
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    cancellation.ThrowIfCancellationRequested();
                    string name = entry.FullName.Replace('\\', '/');
                    bool folder = name.EndsWith("/", StringComparison.Ordinal);
                    if (signed && (folder || name.Equals("mimetype", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("META-INF/", StringComparison.OrdinalIgnoreCase))) continue;
                    add(name, entry.Length, folder);
                }
            }
            return new TextPreviewContent { LanguageName = file.Extension.TrimStart('.').ToUpperInvariant(), TableRows = rows.ToArray(),
                TableColumns = 2, FileBytes = file.Length, ArchiveFileCount = files, Truncated = shortened || entries > rows.Count };
        }
    }
}
