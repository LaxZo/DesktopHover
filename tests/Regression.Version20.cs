using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static void Version20()
        {
            var at = new Point(300, 300);
            string path = Path.Combine(output, "edge-test.png");
            WriteImage(path, Color.Lime);
            foreach (bool pinned in new[] { false, true })
            using (var window = new PreviewWindow(pinned))
            {
                var settings = new AppSettings { Theme = "dark", AnimationsEnabled = false };
                window.Configure(settings);
                window.ShowFile(path, at, Rectangle.Empty);
                Until(() => window.HasImage, 5000);
                Bitmap loaded = Field<Bitmap>(window, "preview");
                foreach (string theme in new[] { "dark", "light", "glass" })
                foreach (bool round in new[] { true, false, true })
                {
                    settings.Theme = theme; settings.RoundedCorners = round;
                    window.Configure(settings); Pump(30);
                    Check(window.Visible && loaded == Field<Bitmap>(window, "preview") &&
                        (round ? window.Region != null && !window.Region.IsVisible(0, 0) : window.Region == null),
                        theme + " outer corner switches live without decoding again, pinned=" + pinned);
                    var area = ViewBounds(window);
                    using (var bmp = new Bitmap(window.Width, window.Height))
                    {
                        window.DrawToBitmap(bmp, new Rectangle(Point.Empty, bmp.Size));
                        foreach (int x in new[] { area.Left + 1, area.Right - 2 })
                        foreach (int y in new[] { area.Top + 1, area.Bottom - 2 })
                        {
                            Color pixel = bmp.GetPixel(x, y);
                            Check((pixel.G > 220 && pixel.R < 30 && pixel.B < 30) != round, "inner corner follows the same switch");
                        }
                        Color edge = bmp.GetPixel(area.Left + 15, area.Top + 2);
                        Check(edge.G > 220 && edge.R < 30 && edge.B < 30, "rounding preserves the adjacent image");
                    }
                }
            }
            // Standalone test archives, each containing the five bytes of "Hello".
            ArchiveSample(at, "Paraugs 1.7Z", "Paraugs/Āboli 3/Sveika pasaule.txt",
                "N3q8ryccAATfQMYfmwAAAAAAAAAiAAAAAAAAAF+llRABAARIZWxsbwAAAIEzB64P4OxyY2LTejR4Zaj6VcxzqN913KG1r1xHElEcf0DTZJ8fCS4xf0o13AYnsMn1Ecgiov3I6/f44eUpm038rlHPb5dAt+7x8ITzOojkSep1Lq/HkC93JrGx0ZdAEpgBubF/zLyAT7vqdjF2+exHf7pDo8lsVCezmvyqGWiZfksopbYwtzDpdAYNbcwAABcGCQEJgJIABwsBAAEjAwEBBV0AEAAADID+CgF6cyvDAAA=");
            ArchiveSample(at, "Paraugs 4.rar", "docs/Notes 01.txt",
                "UmFyIRoHAM+QcwAADQAAAAAAAAA4lnQAgDEABQAAAAUAAAACgonR9wAAIVQUMBEAIAAAAGRvY3MvTm90ZXMgMDEudHh0SGVsbG8EsHsAAAcA");
            ArchiveSample(at, "Līgumi 5.RAR", "docs/Līgums.txt",
                "UmFyIRoHAQDFGjMyAwEAAIdwheIdAgIFBAUggonR9wAAEGRvY3MvTMSrZ3Vtcy50eHRIZWxsbxmyOjUDBQAA");
            string many = Path.Combine(output, "many.rar");
            byte[] rar = File.ReadAllBytes(Path.Combine(output, "archives", "Līgumi 5.RAR"));
            foreach (int total in new[] { 301, DocumentArchiveGuard.MaximumEntries + 1 })
            {
                using (var stream = File.Create(many))
                {
                    // Copy the self-contained RAR5 file record between the two headers.
                    stream.Write(rar, 0, 16);
                    for (int i = 0; i < total; i++) stream.Write(rar, 16, 39);
                    stream.Write(rar, 55, 8);
                }
                if (total == 301)
                {
                    var result = TextPreviewContent.Load(many);
                    Check(result.Truncated && result.TableRows.Length == 300 && result.ArchiveFileCount == total,
                        "RAR counts the full directory while showing the first 300 rows");
                }
                else
                {
                    bool limited = false;
                    try { TextPreviewContent.Load(many); } catch (ArchiveListing.EntryLimitException) { limited = true; }
                    Check(limited, "the native process enforces the same archive entry limit as ZIP");
                }
            }
            int parsed = 0;
            DocumentPreviewWorker.ParseSevenZip("Path = map\r\nSize = 0\r\nAttributes = D\r\n\r\nPath = map\\a = b.png\r\nSize = 35",
                delegate(string name, long size, bool folder)
                {
                    Check(parsed == 0 ? folder && size == 0 : !folder && size == 35 && name == @"map\a = b.png",
                        "7-Zip fallback preserves names and folders");
                    parsed++;
                });
            Check(parsed == 2, "7-Zip fallback handles the final record");
            foreach (string extension in new[] { ".7z", ".rar" })
            {
                path = Path.Combine(output, "broken" + extension);
                File.WriteAllText(path, "not an archive");
                bool rejected = false;
                try { TextPreviewContent.Load(path); } catch (InvalidDataException) { rejected = true; }
                Check(rejected, "rejects a wrong signature " + extension);
            }
        }

        private static void ArchiveSample(Point at, string name, string expected, string base64)
        {
            string dir = Directory.CreateDirectory(Path.Combine(output, "archives")).FullName;
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, Convert.FromBase64String(base64));
            string ext = Path.GetExtension(path).ToLowerInvariant();
            var settings = new AppSettings { Language = "en", AnimationsEnabled = false };
            Check(PreviewFormats.Extensions.Contains(ext) && MediaFiles.Kind(path) == MediaKind.Document,
                "catalog classifies " + ext + " as document");
            settings.SetExtensionDisabled(ext, true);
            Check(!settings.Allows(path), "per-extension filter blocks " + ext);
            settings.SetExtensionDisabled(ext, false);
            var listing = TextPreviewContent.Load(path);
            Check(listing.ArchiveFileCount == 1 && listing.TableRows.Any(r => r[0] == expected && r[1] == "5 B"),
                name + " lists Unicode paths and uncompressed bytes");
            if (ext == ".7z") Check(listing.TableRows.Any(r => r[0] == "Paraugs/Empty/" && r[1] == "—"),
                "7-Zip includes empty directories");
            using (var hover = new PreviewWindow(false))
            {
                hover.Configure(settings);
                Check(hover.ShowFile(path, at, Rectangle.Empty), "hover accepts " + name);
                Until(() => Field<TextPreviewContent>(hover, "textPreview") != null, 8000);
                Check(Field<TextPreviewContent>(hover, "textPreview").TableRows.Any(r => r[0] == expected),
                    "hover lists the same archive content");
                Snapshot(hover, name + ".png");
            }
            using (var window = new PreviewWindow(true))
            {
                window.Configure(settings);
                Check(window.ShowFile(path, at, Rectangle.Empty), "pinned viewer accepts " + name);
                Until(() => Field<TextPreviewContent>(window, "textPreview") != null, 8000);
                PreviewKey(window, Keys.Control | Keys.F);
                Field<TextBox>(window, "findText").Text = ".txt";
                Check(Field<int>(window, "matchIndex") == 0, "archive search finds the filename");
                RefreshAndWait(window);
                Check(Field<int>(window, "matchIndex") == 0, "refresh keeps archive search");
            }
            Check(!Directory.Exists(Path.Combine(dir, "docs")) && !Directory.Exists(Path.Combine(dir, "Paraugs")),
                "listing leaves the archive contents on disk untouched");
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        }
    }
}
