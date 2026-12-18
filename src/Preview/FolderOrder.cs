using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;

namespace DesktopHover
{
    // Share only immutable, local folder orders, scoped to a tab and its active filters.
    internal static class FolderOrder
    {
        private class Entry { internal string[] Items; internal DateTime Until; }
        private static readonly Dictionary<string,Entry> recent = new Dictionary<string,Entry>();
        internal static string[] Load(HoverItem origin, AppSettings settings, CancellationToken token, bool refresh)
        {
            string dir = Path.GetDirectoryName(origin.Path);
            string key = dir + "|" + origin.Root + "|" + origin.Tab + "|" +
                Directory.GetLastWriteTimeUtc(dir).Ticks + "|" + settings.FolderKey();
            Entry hit;
            lock (recent)
                if (!refresh && recent.TryGetValue(key, out hit) && hit.Until > DateTime.UtcNow &&
                    Array.IndexOf(hit.Items,origin.Path) >= 0) return hit.Items;
            using (var resolver = new ShellResolver { Trace = false })
            {
                var files = resolver.FolderFiles(origin, settings, token);
                if (files.Length <= 20000)
                    lock (recent)
                    {
                        if (recent.Count >= 8) recent.Clear();
                        recent[key] = new Entry { Items = files, Until = DateTime.UtcNow.AddSeconds(3) };
                    }
                return files;
            }
        }

        internal static void Prepare(string[] files, int index, CancellationToken token)
        {
            if (files == null || index < 0) return;
            Task.Run(async delegate
            {
                try
                {
                    await Task.Delay(350,token).ConfigureAwait(false);
                    foreach (int i in new[] { index + 1,index - 1 })
                    {
                        if (i < 0 || i >= files.Length) continue;
                        token.ThrowIfCancellationRequested();
                        string path = files[i];
                        if (MediaFiles.Kind(path) != MediaKind.Image || !ShellResolver.IsLocalFile(path,true) ||
                            new FileInfo(path).Length > 16 * 1024 * 1024 || path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) continue;
                        using (ImagePreviewLoader.Load(path,new Size(1600,1200),token)) { }
                    }
                }
                catch (Exception) { /* Speculative work must never interrupt the current file. */ }
            });
        }
    }
}
