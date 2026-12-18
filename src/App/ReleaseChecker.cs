using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Windows.Data.Json;

namespace DesktopHover
{
    // All state changes happen on the UI timer. Only the HTTPS read runs on a worker.
    internal sealed class ReleaseChecker
    {
        internal const string Page = "https://github.com/LaxZo/DesktopHover/releases/latest";
        private const string Endpoint = "https://api.github.com/repos/LaxZo/DesktopHover/releases/latest";
        private readonly string cache;
        private readonly Func<string> fetch;
        private DateTime next;
        private Task<string> request;
        private bool manual;
        internal string Available { get; private set; }
        internal string Status { get; private set; }
        internal bool Busy { get { return request != null; } }
        internal event Action Changed;
        internal event Action<string> Notification;

        internal ReleaseChecker(string cache, Func<string> fetch = null)
        {
            this.cache = cache;
            this.fetch = fetch ?? Fetch;
            next = DateTime.UtcNow.AddSeconds(12);
            try
            {
                if (!File.Exists(cache) || new FileInfo(cache).Length > 80) return;
                string tag = File.ReadAllText(cache);
                DateTime modified = File.GetLastWriteTimeUtc(cache);
                if (modified > DateTime.UtcNow || modified.AddDays(1) <= DateTime.UtcNow) return;
                SetVersion(tag);
                next = modified.AddDays(1);
            }
            catch (Exception error) { AppLog.Write("Reading release cache", error); }
        }

        private static string Fetch()
        {
            // Legacy .NET Framework executables can default to TLS 1.0.
            if (ServicePointManager.SecurityProtocol != SecurityProtocolType.SystemDefault &&
                (ServicePointManager.SecurityProtocol & SecurityProtocolType.Tls12) == 0)
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var http = (HttpWebRequest)WebRequest.Create(Endpoint);
            http.UserAgent = "DesktopHover/" + AppInfo.Version;
            http.Accept = "application/vnd.github+json";
            http.Timeout = http.ReadWriteTimeout = 10000;
            http.AllowAutoRedirect = false;
            using (var response = (HttpWebResponse)http.GetResponse())
            using (var input = response.GetResponseStream())
            using (var bytes = new MemoryStream())
            {
                if (response.StatusCode != HttpStatusCode.OK) throw new InvalidDataException();
                byte[] buffer = new byte[8192];
                int count;
                while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (bytes.Length + count > 1024 * 1024) throw new InvalidDataException();
                    bytes.Write(buffer, 0, count);
                }
                return Encoding.UTF8.GetString(bytes.ToArray());
            }
        }

        internal static Version ParseTag(string tag)
        {
            if (String.IsNullOrEmpty(tag) || tag.Length > 48) throw new InvalidDataException();
            if (tag[0] == 'v' || tag[0] == 'V') tag = tag.Substring(1);
            foreach (char c in tag) if (c != '.' && (c < '0' || c > '9')) throw new InvalidDataException();
            Version version;
            if (!Version.TryParse(tag, out version)) throw new InvalidDataException();
            return new Version(version.Major, version.Minor, Math.Max(0, version.Build), Math.Max(0, version.Revision));
        }

        private void SetVersion(string tag)
        {
            Available = ParseTag(tag) > ParseTag(AppInfo.Version) ? tag : null;
            Status = Available == null ? "up_to_date" : "update_ready";
        }

        internal void CheckNow()
        {
            manual = true;
            if (!Busy) Begin();
        }

        private void Begin()
        {
            Status = "media_loading";
            request = Task.Run(fetch);
            if (Changed != null) Changed();
        }

        internal void Tick(bool enabled, DateTime now)
        {
            if (!Busy)
            {
                if (enabled && now >= next) Begin();
                return;
            }
            if (!request.IsCompleted) return;
            var completed = request;
            request = null;
            bool notify = !manual && enabled;
            bool handle = manual || enabled;
            manual = false;
            next = now.AddHours(1);
            try
            {
                string json = completed.GetAwaiter().GetResult();
                if (handle)
                {
                    var release = JsonObject.Parse(json);
                    if (release.GetNamedBoolean("draft") || release.GetNamedBoolean("prerelease"))
                        throw new InvalidDataException();
                    string tag = release.GetNamedString("tag_name");
                    string previous = Available;
                    SetVersion(tag);
                    next = now.AddDays(1);
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(cache));
                        File.WriteAllText(cache, tag);
                    }
                    catch (Exception error) { AppLog.Write("Saving release cache", error); }
                    if (notify && Available != null && previous != Available && Notification != null)
                        Notification(Available);
                }
                else Status = null;
            }
            catch (Exception error)
            {
                Status = handle ? "check_failed" : null;
                if (handle) AppLog.Write("Checking GitHub releases", error);
            }
            if (Changed != null) Changed();
        }
    }
}
