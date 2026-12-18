using System;
using System.IO;
using System.Text;

namespace DesktopHover
{
    internal static class PreviewFileStamp
    {
        internal static bool IsUnavailable(string stamp)
        { return stamp != null && (stamp.StartsWith("missing|") || stamp.StartsWith("unavailable|")); }
        internal static string FromFile(FileInfo file)
        { return file.Length + ":" + file.LastWriteTimeUtc.Ticks + "|"; }
        internal static string Read(string path)
        {
            if (String.IsNullOrEmpty(path)) return null;
            if (path.StartsWith(@"\\", StringComparison.Ordinal) ||
                new DriveInfo(Path.GetPathRoot(path)).DriveType == DriveType.Network) return "unavailable|";
            if (ShellResolver.LocalDirectory(path)) return "folder:" + Directory.GetLastWriteTimeUtc(path).Ticks;
            var stamp = new StringBuilder();
            Append(stamp, path);
            if (AdobeProjectFiles.IsSupported(path))
            {
                string directory = Path.GetDirectoryName(path);
                foreach (string stem in new[] { path, Path.Combine(directory, Path.GetFileNameWithoutExtension(path)) })
                    foreach (string extension in new[] { ".mp4", ".mov", ".webm", ".m4v", ".avi", ".wmv", ".png", ".jpg", ".jpeg", ".webp", ".bmp" })
                        Append(stamp, stem + ".preview" + extension);
            }
            return stamp.ToString();
        }
        private static void Append(StringBuilder stamp, string path)
        {
            try
            {
                var file = new FileInfo(path);
                stamp.Append(file.Exists ? FromFile(file) : "missing|");
            }
            catch { stamp.Append("unavailable|"); }
        }
    }
}
