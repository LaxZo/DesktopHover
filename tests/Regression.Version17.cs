using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static void Version17()
        {
            var names = new FolderNameIndex();
            names.AddLocal("chapter.txt"); names.AddLocal("chapter.txt.png");
            names.AddLocal("cover.jpg"); names.AddLocal("cover.png");
            Check(names.Find("chapter.txt", Path.GetFileNameWithoutExtension) == "chapter.txt.png",
                "a visible name takes priority over a raw filename with hidden extensions");
            Check(names.Find("cover", Path.GetFileNameWithoutExtension) == null, "ambiguous display names remain unresolved");
            Check(names.Find("cover.jpg", Path.GetFileNameWithoutExtension) == "cover.jpg", "exact filenames still resolve");

            string dir = Directory.CreateDirectory(Path.Combine(output, "browse-" + Guid.NewGuid().ToString("N"))).FullName;
            string first = Path.Combine(dir, "chapter1.png"), middle = Path.Combine(dir, "chapter2.txt");
            string last = Path.Combine(dir, "chapter10.tsv"), extra = Path.Combine(dir, "chapter3.md");
            WriteImage(first, Color.RoyalBlue);
            File.WriteAllText(middle, "Chapter 2\r\n\r\nBrowse this folder with Alt + Left or Alt + Right.");
            File.WriteAllText(last, "Name\tValue\r\nFirst\t123");
            File.WriteAllText(Path.Combine(dir, "hidden.txt"), "hidden");
            File.SetAttributes(Path.Combine(dir, "hidden.txt"), FileAttributes.Hidden);
            File.WriteAllText(Path.Combine(dir, "unknown.unknown"), "");
            File.WriteAllText(Path.Combine(dir, "empty.wav"), "");
            WriteImage(Path.Combine(dir, "excluded.jpg"), Color.Green);
            Directory.CreateDirectory(Path.Combine(dir, "folder.zip"));
            var settings = new AppSettings { Language = "en", AnimationsEnabled = false, DisabledExtensions = ".jpg" };
            using (var window = new PreviewWindow(true))
            {
                window.Configure(settings);
                window.PinFile(new HoverItem { Path = first }, null);
                PreviewKey(window, Keys.Alt | Keys.Right);
                Until(() => window.CurrentPath == middle && Field<TextPreviewContent>(window, "textPreview") != null, 5000);
                var count = Field<ToolStripLabel>(window, "filePosition");
                var prev = Field<ToolStripButton>(window, "previousFile");
                var next = Field<ToolStripButton>(window, "nextFile");
                Check(count.Visible && count.Text == "2 / 3" && prev.Enabled && next.Enabled,
                    "queued file navigation uses numeric order and excludes folders, hidden, disabled and unavailable files");
                window.ClientSize = new Size(540, 380);
                Pump(100); Snapshot(window, "file-switcher.png");
                prev.PerformClick();
                Check(window.CurrentPath == first && !prev.Enabled, "the previous file button stops at the beginning");
                PreviewKey(window, Keys.Alt | Keys.Left);
                Check(window.CurrentPath == first, "navigation does not wrap at the beginning");
                PreviewKey(window, Keys.Alt | Keys.Right);
                next.PerformClick();
                Until(() => window.CurrentPath == last && Field<TextPreviewContent>(window, "textPreview") != null, 5000);
                PreviewKey(window, Keys.Left);
                Check(window.CurrentPath == last && !next.Enabled && count.Text == "3 / 3", "table arrows stay within the file");
                PreviewKey(window, Keys.Alt | Keys.Left);
                settings.SetExtensionDisabled(".tsv", true); window.Configure(settings);
                Until(() => count.Text == "2 / 2", 5000);
                Check(!next.Enabled && window.CurrentPath == middle, "changing format filters updates the pinned file list");
                var content = new StringBuilder("# Title\r\n");
                for (int i = 0; i < 50; i++) content.AppendLine("Paragraph " + i + " " + new string('a', 240) + "\U0001F331");
                File.WriteAllText(extra, content.ToString());
                settings.SetExtensionDisabled(".tsv", false); window.Configure(settings);
                PreviewKey(window, Keys.F5);
                Until(() => count.Text == "2 / 4" && Field<TextPreviewContent>(window, "textPreview") != null, 5000);
                next.PerformClick();
                Until(() => window.CurrentPath == extra && Field<TextPreviewContent>(window, "textPreview") != null, 5000);
                var md = Field<TextPreviewContent>(window, "textPreview");
                int rows = md.Lines.Length;
                var widths = md.MarkdownExtents;
                Set(window, "textOffset", 36);
                int anchor = md.Lines[36].MarkdownBlock;
                window.ClientSize = new Size(860, 450);
                Pump(100);
                Check(widths != null && widths == md.MarkdownExtents && md.Lines.Length < rows &&
                    md.Lines[Field<int>(window, "textOffset")].MarkdownBlock == anchor,
                    "resizing Markdown reuses measured widths and keeps the paragraph in view");
                Check(Array.TrueForAll(md.Lines, line => line.Text.Length == 0 || !Char.IsLowSurrogate(line.Text[0])),
                    "Markdown wrapping keeps surrogate pairs together");
                File.Delete(middle);
                PreviewKey(window, Keys.Alt | Keys.Left);
                Until(() => window.CurrentPath == first && count.Text == "1 / 3", 5000);
                Check(next.Enabled, "a deleted file is skipped and the count refreshed");
                window.PinFile(new HoverItem { Path = last }, null);
                string only = Path.Combine(Directory.CreateDirectory(Path.Combine(dir, "other")).FullName, "only.txt");
                File.WriteAllText(only, "single");
                window.PinFile(new HoverItem { Path = only }, null);
                Until(() => Field<object>(window, "folderTask") == null, 5000);
                Check(!count.Visible && !next.Visible && window.CurrentPath == only, "a new pin supersedes the older folder scan");
            }
            PinMedia(dir);
        }

        private static void PinMedia(string directory)
        {
            string path = Path.Combine(directory, "resume.wav");
            WriteSilentWav(path);
            var origin = new HoverItem { Path = path };
            using (var hover = new PreviewWindow())
            using (var pinned = new PreviewWindow(true))
            {
                var settings = new AppSettings { AutoPlayMedia = false, AnimationsEnabled = false, VolumePercent = 0 };
                hover.Configure(settings);
                hover.ShowFile(path, new Point(200, 200), Rectangle.Empty);
                Until(() => hover.MediaState == "media_paused", 16000);
                Field<MediaPlayback>(hover, "media").Seek(TimeSpan.FromMilliseconds(1100));
                Until(() => hover.PlaybackPosition.TotalMilliseconds > 1000, 3000);
                var paused = hover.CapturePlayback();
                hover.ClearPreview();
                settings.AutoPlayMedia = true; pinned.Configure(settings);
                pinned.PinFile(origin, paused);
                Until(() => pinned.MediaState == "media_paused", 16000);
                Pump(200);
                Check(Math.Abs(pinned.PlaybackPosition.TotalMilliseconds - 1100) < 120, "pin preserves paused audio and the seek position");
                Field<HoverSlider>(pinned, "mediaSeek").Value = 700;
                Until(() => pinned.PlaybackPosition.TotalMilliseconds > 1900, 3000);
                pinned.PinFile(origin, paused);
                Pump(200);
                Check(pinned.PlaybackPosition.TotalMilliseconds > 1900, "repinning the same file leaves the pinned position alone");
                pinned.ClearPreview();
                hover.Configure(settings);
                hover.ShowFile(path, new Point(200, 200), Rectangle.Empty);
                Until(() => hover.PlaybackPosition.TotalMilliseconds >= 450, 16000);
                var playing = hover.CapturePlayback();
                hover.ClearPreview();
                pinned.PinFile(origin, playing);
                Until(() => pinned.MediaState == "media_playing", 16000);
                Pump(120);
                Check(pinned.PlaybackPosition.TotalMilliseconds >= 400, "playing audio continues from the hover position");
                pinned.ClearPreview();

                string video = Path.Combine(directory, "resume.avi");
                WriteVideo(video);
                settings.AutoPlayMedia = false; hover.Configure(settings);
                hover.ShowFile(video, new Point(200, 200), Rectangle.Empty);
                Until(() => hover.MediaState == "media_paused", 16000);
                Field<MediaPlayback>(hover, "media").Seek(TimeSpan.FromMilliseconds(300));
                Until(() => hover.PlaybackPosition.TotalMilliseconds >= 200, 3000);
                var frame = hover.CapturePlayback();
                hover.ClearPreview();
                pinned.PinFile(new HoverItem { Path = video }, frame);
                Until(() => pinned.MediaState == "media_paused", 16000);
                Pump(180);
                Check(Field<MediaPlayback>(pinned, "media").HasVideo &&
                    Math.Abs(pinned.PlaybackPosition.TotalMilliseconds - frame.Position.TotalMilliseconds) < 120,
                    "pinning a paused video retains its timestamp");
            }
        }
    }
}
