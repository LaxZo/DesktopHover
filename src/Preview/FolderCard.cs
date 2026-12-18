using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Collections.Generic;

namespace DesktopHover
{
    internal static class FolderCard
    {
        internal static ImagePreviewResult Load(string path, AppSettings options, CancellationToken token)
        {
            int files = 0, directories = 0;
            var tiles = new List<string>();
            bool more = false;
            foreach (string entry in Directory.EnumerateFileSystemEntries(path))
            {
                token.ThrowIfCancellationRequested();
                if (files + directories == 10000) { more = true; break; }
                if (options.IsExcluded(entry)) continue;
                if (ShellResolver.LocalDirectory(entry)) directories++;
                else if (ShellResolver.IsLocalFile(entry, true))
                {
                    files++;
                    if (tiles.Count < 4 && options.Allows(entry) && MediaFiles.Kind(entry) == MediaKind.Image)
                        tiles.Add(entry);
                }
            }
            bool lv = L10n.Culture(options.Language).TwoLetterISOLanguageName == "lv";
            string summary = String.Format(lv ? "{0} faili   ·   {1} mapes" : "{0} files   ·   {1} folders", files, directories) + (more ? " +" : "");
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
                    if (tiles.Count == 0)
                        using (var brush = new SolidBrush(Brand.Text)) g.DrawString(summary, font, brush, 260, 120);
                    for (int i = 0; i < tiles.Count; i++)
                    {
                        token.ThrowIfCancellationRequested();
                        using (var data = ImagePreviewLoader.Load(tiles[i], new Size(164,112),token))
                        {
                            if (data.Image == null) continue;
                            var rect = new Rectangle(270 + i % 2 * 178, 20 + i / 2 * 126, 164, 112);
                            float f = Math.Max(164f / data.Image.Width,112f / data.Image.Height);
                            var src = new RectangleF((data.Image.Width-164/f)/2, (data.Image.Height-112/f)/2,164/f,112/f);
                            using (var clip = Brand.RoundRect(rect, 9)) g.SetClip(clip);
                            g.DrawImage(data.Image,rect,src,GraphicsUnit.Pixel); g.ResetClip();
                        }
                    }
                }
                return new ImagePreviewResult { Image = image, Description = summary, Width = 640, Height = 280 };
            }
            catch { image.Dispose(); throw; }
        }

        internal static long Size(string path, AppSettings settings, CancellationToken token)
        {
            var queue = new Stack<string>();
            queue.Push(path);
            long bytes = 0;
            while (queue.Count > 0)
            {
                string folder = queue.Pop();
                if (!ShellResolver.LocalDirectory(folder)) continue;
                foreach (string entry in Directory.EnumerateFileSystemEntries(folder))
                {
                    token.ThrowIfCancellationRequested();
                    if (settings.IsExcluded(entry)) continue;
                    if (ShellResolver.LocalDirectory(entry)) queue.Push(entry);
                    else if (ShellResolver.IsLocalFile(entry, true)) bytes += new FileInfo(entry).Length;
                }
            }
            return bytes;
        }
    }
}
