using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Collections.Generic;

namespace DesktopHover
{
    internal static class FolderCard
    {
        private const int EntryLimit = 10000;
        private const int CandidateLimit = 12;

        internal sealed class Totals
        {
            internal long Bytes, Files, Folders;
            internal bool Partial;

            private static bool LatvianSingular(long count)
            { return count % 10 == 1 && count % 100 != 11; }

            internal string Summary(string language)
            {
                bool lv = L10n.Culture(language).TwoLetterISOLanguageName == "lv";
                string file = lv ? (LatvianSingular(Files) ? "fails" : "faili") : (Files == 1 ? "file" : "files");
                string folder = lv ? (LatvianSingular(Folders) ? "mape" : "mapes") : (Folders == 1 ? "folder" : "folders");
                return Files + " " + file + "   ·   " + Folders + " " + folder + (Partial ? " +" : "");
            }
        }

        // Hover reads just one directory. Only an explicit size request walks
        // descendants. Use the attributes and length returned by enumeration.
        private static Totals Scan(string path, AppSettings settings, CancellationToken token, List<string> tiles)
        {
            token.ThrowIfCancellationRequested();
            if (!ShellResolver.LocalDirectory(path) || settings.IsExcluded(path)) throw new DirectoryNotFoundException();
            var totals = new Totals();
            var pending = new Stack<string>();
            pending.Push(path);
            while (pending.Count != 0)
            {
                token.ThrowIfCancellationRequested();
                string folder = pending.Pop();
                if (folder != path && !ShellResolver.LocalDirectory(folder)) { totals.Partial = true; continue; }
                try
                {
                    int examined = 0;
                    foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos())
                    {
                        token.ThrowIfCancellationRequested();
                        if (tiles != null && ++examined > EntryLimit) { totals.Partial = true; break; }
                        if ((entry.Attributes & ShellResolver.SkipInFolder) != 0 || settings.IsExcluded(entry.FullName)) continue;
                        var file = entry as FileInfo;
                        if (file == null)
                        {
                            totals.Folders++;
                            if (tiles == null) pending.Push(entry.FullName);
                            continue;
                        }
                        long length = file.Length;
                        if (length == 0)
                        {
                            var kind = MediaFiles.Kind(file.FullName);
                            if (kind == MediaKind.Audio || kind == MediaKind.Video) continue;
                        }
                        totals.Files++;
                        totals.Bytes += length;
                        if (tiles != null && tiles.Count < CandidateLimit && settings.PreviewImages &&
                            MediaFiles.Kind(file.FullName) == MediaKind.Image && !settings.IsExtensionDisabled(file.Extension))
                            tiles.Add(file.FullName);
                    }
                }
                catch (UnauthorizedAccessException) { if (folder == path) throw; totals.Partial = true; }
                catch (IOException) { if (folder == path) throw; totals.Partial = true; }
            }
            return totals;
        }

        internal static ImagePreviewResult Load(string path, AppSettings options, CancellationToken token)
        {
            var tiles = new List<string>(CandidateLimit);
            string summary = Scan(path, options, token, tiles).Summary(options.Language);
            var image = new Bitmap(640, 280);
            try
            {
                using (var g = Graphics.FromImage(image))
                using (var font = new Font("Segoe UI", 18))
                {
                    g.Clear(Brand.Surface);
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    SettingsWindow.FillRound(g, new Rectangle(42,72,86,60), 12, Brand.Accent);
                    SettingsWindow.FillRound(g, new Rectangle(42,94,186,118), 12, Brand.AccentFill);
                    int drawn = 0;
                    foreach (string tile in tiles)
                    {
                        token.ThrowIfCancellationRequested();
                        using (var data = ImagePreviewLoader.Load(tile, new Size(164,112),token))
                        {
                            if (data.Image == null) continue;
                            var rect = new Rectangle(270 + drawn % 2 * 178, 20 + drawn / 2 * 126, 164, 112);
                            float f = Math.Max(164f / data.Image.Width,112f / data.Image.Height);
                            var src = new RectangleF((data.Image.Width-164/f)/2, (data.Image.Height-112/f)/2,164/f,112/f);
                            using (var clip = Brand.RoundRect(rect, 9)) g.SetClip(clip);
                            g.DrawImage(data.Image,rect,src,GraphicsUnit.Pixel); g.ResetClip();
                            if (++drawn == 4) break;
                        }
                    }
                    if (drawn == 0)
                        using (var brush = new SolidBrush(Brand.Text))
                        using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString(summary, font, brush, new RectangleF(244, 20, 384, 240), format);
                }
                return new ImagePreviewResult { Image = image, Description = summary, Width = 640, Height = 280 };
            }
            catch { image.Dispose(); throw; }
        }

        internal static Totals Size(string path, AppSettings settings, CancellationToken token)
        {
            return Scan(path, settings, token, null);
        }
    }
}
