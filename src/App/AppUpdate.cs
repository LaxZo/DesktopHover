using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using Windows.Data.Json;

namespace DesktopHover
{
    // Stage only an explicitly requested stable release from this repository.
    // The local version cache is a UI hint, never a download URL or a checksum.
    internal sealed class AppUpdate
    {
        internal const string ReleaseChanged = "Release changed. Check for updates again.";
        private const string AssetName = "DesktopHover.exe";
        private const int MaxBytes = 32 * 1024 * 1024;
        private readonly Version version;
        private readonly string digest;
        private readonly byte[] content;
        private string installedPath;
        private string Backup { get { return installedPath + ".previous"; } }

        private AppUpdate(Version version, string digest, byte[] content)
        {
            this.version = version;
            this.digest = digest;
            this.content = content;
        }

        internal static AppUpdate Download(string json, string expectedTag, Action<int> progress,
            Func<Uri, int, Action<int>, byte[]> read = null)
        {
            JsonObject release = ReleaseChecker.StableRelease(json);
            string tag = release.GetNamedString("tag_name");
            Version version = ReleaseChecker.ParseTag(tag);
            if (tag != expectedTag || version <= ReleaseChecker.ParseTag(AppInfo.Version))
                throw new InvalidDataException(ReleaseChanged);

            var asset = ValidateAsset(release, tag);
            string hash = asset.GetNamedString("digest").Substring(7);
            int size = (int)asset.GetNamedNumber("size");
            if (read == null) read = ReadAsset;
            byte[] bytes = read(new Uri(asset.GetNamedString("browser_download_url")), size, progress);
            if (bytes.Length != size) throw new InvalidDataException("Incomplete release asset.");
            var update = new AppUpdate(version, hash, bytes);
            using (var stream = new MemoryStream(bytes, false)) update.VerifyHash(stream);
            return update;
        }

        internal static JsonObject ValidateAsset(JsonObject release, string tag)
        {
            string url = "https://github.com/LaxZo/DesktopHover/releases/download/" + tag + "/" + AssetName;
            foreach (var item in release.GetNamedArray("assets"))
            {
                JsonObject asset = item.GetObject();
                if (asset.GetNamedString("name") != AssetName) continue;
                string hash = asset.GetNamedString("digest");
                double size = asset.GetNamedNumber("size");
                if (asset.GetNamedString("state") != "uploaded" || asset.GetNamedString("browser_download_url") != url ||
                    size < 1 || size > MaxBytes || size != Math.Truncate(size) ||
                    !hash.StartsWith("sha256:", StringComparison.Ordinal) || hash.Length != 71)
                    throw new InvalidDataException("Invalid Desktop Hover release asset.");
                for (int i = 7; i < hash.Length; i++)
                    if (!Uri.IsHexDigit(hash[i])) throw new InvalidDataException("Malformed SHA-256.");
                return asset;
            }
            throw new InvalidDataException("DesktopHover.exe is missing from this release.");
        }

        private static byte[] ReadAsset(Uri address, int size, Action<int> progress)
        {
            var elapsed = Stopwatch.StartNew();
            for (int hop = 0; hop <= 3; hop++)
            {
                if (address.Scheme != Uri.UriSchemeHttps || !address.IsDefaultPort || address.UserInfo.Length != 0 ||
                    (address.Host != "github.com" && address.Host != "release-assets.githubusercontent.com" &&
                     address.Host != "objects.githubusercontent.com" && address.Host != "github-releases.githubusercontent.com"))
                    throw new InvalidDataException("Unexpected release asset host.");
                var http = ReleaseChecker.Request(address);
                http.Accept = "application/octet-stream";
                http.Timeout = http.ReadWriteTimeout = 30000;
                using (var response = (HttpWebResponse)http.GetResponse())
                {
                    if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400)
                    {
                        address = new Uri(address, response.Headers[HttpResponseHeader.Location]);
                        continue;
                    }
                    if (response.StatusCode != HttpStatusCode.OK ||
                        (response.ContentLength >= 0 && response.ContentLength != size))
                        throw new InvalidDataException("Unexpected release asset size.");
                    using (var stream = response.GetResponseStream())
                    {
                        byte[] bytes = new byte[size];
                        int used = 0;
                        while (used < bytes.Length)
                        {
                            if (elapsed.Elapsed.TotalMinutes > 3) throw new TimeoutException();
                            int count = stream.Read(bytes, used, Math.Min(bytes.Length - used, 65536));
                            if (count == 0) throw new EndOfStreamException();
                            used += count;
                            progress((int)(used * 100L / size));
                        }
                        if (stream.ReadByte() != -1) throw new InvalidDataException("Unexpected trailing data.");
                        return bytes;
                    }
                }
            }
            throw new InvalidDataException("Too many release redirects.");
        }

        private void VerifyHash(Stream stream)
        {
            using (var sha = SHA256.Create())
            {
                string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
                if (!String.Equals(actual, digest, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Release SHA-256 mismatch.");
            }
        }

        private static Version ProductVersion(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Unexpected link at the update destination.");
            var info = FileVersionInfo.GetVersionInfo(path);
            if (info.ProductName != "Desktop Hover" || info.FileDescription != "Desktop Hover")
                throw new InvalidDataException("Expected a Desktop Hover executable.");
            return ReleaseChecker.ParseTag(info.ProductVersion);
        }

        internal void Install(string executable)
        {
            installedPath = Path.GetFullPath(executable);
            Version current = ReleaseChecker.ParseTag(AppInfo.Version);
            if (ProductVersion(installedPath) != current || version <= current ||
                (File.Exists(Backup) && ProductVersion(Backup) > current))
                throw new InvalidDataException("Unexpected installed or backup version.");

            // Keep the staged image on the same volume. ReplaceFile can rename
            // the running image into the backup without an external helper.
            string temporary = TemporaryPath();
            var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (output)
                {
                    output.Write(content, 0, content.Length);
                    output.Flush(true);
                }
                using (var file = File.OpenRead(temporary))
                {
                    VerifyHash(file);
                    if (ProductVersion(temporary) != version)
                        throw new InvalidDataException("The product version does not match the release tag.");
                }
                File.Replace(temporary, installedPath, Backup);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        private string TemporaryPath()
        {
            return Path.Combine(Path.GetDirectoryName(installedPath),
                "DesktopHover-" + Guid.NewGuid().ToString("N") + ".tmp");
        }

        // Called only after disposing the old UI, hotkeys and single-instance mutex.
        internal void Restart(Action<string> launch)
        {
            try
            {
                using (var file = File.OpenRead(installedPath))
                {
                    VerifyHash(file);
                    launch(installedPath);
                }
            }
            catch
            {
                // The old image is still mapped by this process, so Windows
                // cannot use it directly as the source of another ReplaceFile.
                string restore = TemporaryPath();
                File.Copy(Backup, restore);
                try { File.Replace(restore, installedPath, null); }
                finally { if (File.Exists(restore)) File.Delete(restore); }
                throw;
            }
        }

        internal static void Launch(string executable)
        {
            var info = new ProcessStartInfo(executable, "--settings") {
                WorkingDirectory = Path.GetDirectoryName(executable), UseShellExecute = false
            };
            using (var process = Process.Start(info))
            {
                if (process == null) throw new InvalidOperationException("Unable to restart Desktop Hover.");
                // The old instance has released the mutex. Only replace an exited
                // child, never a slow but still running instance.
                if (process.WaitForExit(6000) && process.ExitCode != 0)
                    throw new IOException("Desktop Hover failed during startup.");
            }
        }
    }
}
