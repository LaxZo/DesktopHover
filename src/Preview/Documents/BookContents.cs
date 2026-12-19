using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;

namespace DesktopHover
{
    internal static class BookContents
    {
        private const int ChapterLimit = 1024 * 1024;
        private const int ImageLimit = 16 * 1024 * 1024;
        private static readonly string[] Images = { ".jpg", ".jpeg", ".png" };
        private static readonly string[] Chapters = { ".xhtml", ".html", ".htm" };

        internal static ZipArchiveEntry[] Pages(ZipArchive archive, bool comic)
        {
            var extensions = comic ? Images : Chapters;
            var pages = archive.Entries.Where(x => x.Length > 0 && x.Length < (comic ? ImageLimit : ChapterLimit) &&
                extensions.Contains(Path.GetExtension(x.Name), StringComparer.OrdinalIgnoreCase))
                .OrderBy(x => x.FullName, ShellResolver.NameOrder).ToArray();
            if (comic || pages.Length < 2) return pages;

            // The EPUB spine defines reading order. Keep unlisted HTML content
            // available at the end, and tolerate books without a usable package.
            try
            {
                var container = Metadata(archive.GetEntry("META-INF/container.xml"));
                if (container == null) return pages;
                var root = container.SelectSingleNode("//*[local-name()='rootfile']/@full-path");
                if (root == null || root.Value.Length == 0 || root.Value.Length >= 4096) return pages;
                var package = Metadata(archive.GetEntry(root.Value));
                if (package == null) return pages;
                string folder = root.Value.Substring(0, root.Value.LastIndexOf('/') + 1);
                var manifest = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (XmlElement item in package.SelectNodes("/*/*[local-name()='manifest']/*[local-name()='item']"))
                {
                    if (manifest.Count >= DocumentArchiveGuard.MaximumEntries) break;
                    string id = item.GetAttribute("id");
                    string href = item.GetAttribute("href");
                    if (id.Length > 0 && href.Length > 0 && href.Length < 4096)
                        manifest[id] = EntryName(folder, href);
                }
                var order = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (XmlElement item in package.SelectNodes("/*/*[local-name()='spine']/*[local-name()='itemref']"))
                {
                    string name;
                    if (item.GetAttribute("linear") != "no" && manifest.TryGetValue(item.GetAttribute("idref"), out name) &&
                        name != null && !order.ContainsKey(name)) order.Add(name, order.Count);
                }
                return pages.OrderBy(x => { int index; return order.TryGetValue(x.FullName, out index) ? index : Int32.MaxValue; }).ToArray();
            }
            catch (XmlException) { return pages; }
            catch (IOException) { return pages; }
            catch (InvalidDataException) { return pages; }
            catch (UriFormatException) { return pages; }
        }

        // Resolve names inside the ZIP only. No file or network URI is opened.
        private static string EntryName(string folder, string href)
        {
            string path = Uri.UnescapeDataString(href.Split('#', '?')[0]);
            if (path.Contains(":") || path.StartsWith("//", StringComparison.Ordinal)) return null;
            var parts = new List<string>();
            foreach (string part in (path.StartsWith("/", StringComparison.Ordinal) ? path : folder + path).Split('/'))
            {
                if (part == "" || part == ".") continue;
                if (part != "..") parts.Add(part);
                else if (parts.Count > 0) parts.RemoveAt(parts.Count - 1);
                else return null;
            }
            return String.Join("/", parts);
        }

        private static XmlDocument Metadata(ZipArchiveEntry entry)
        {
            if (entry == null || entry.Length <= 0 || entry.Length >= ChapterLimit) return null;
            var document = new XmlDocument { XmlResolver = null };
            using (var stream = entry.Open())
            using (var reader = XmlReader.Create(stream, new XmlReaderSettings
                { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = ChapterLimit }))
                document.Load(reader);
            return document;
        }
    }
}
