using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Windows.Data.Json;

namespace DesktopHover
{
    // The UI timer consumes the results of background HTTPS requests.
    internal sealed class ReleaseChecker
    {
        internal const string Page = "https://github.com/LaxZo/DesktopHover/releases/latest";
        private const string Endpoint = "https://api.github.com/repos/LaxZo/DesktopHover/releases/latest";
        private readonly string cache;
        private readonly Func<string> fetch;
        private readonly Func<Uri, int, Action<int>, byte[]> readAsset;
        private DateTime next, remind;
        private string skipped;
        internal void Dismiss(bool skip)
        {
            if (Busy || Available == null) return;
            skipped = skip ? Available : "";
            remind = skip ? DateTime.MinValue : DateTime.UtcNow.AddHours(4);
            try { File.WriteAllLines(cache + ".choice", new[] { skipped, remind.Ticks.ToString() }); }
            catch (Exception error) { AppLog.Write("Saving update preference", error); }
            Available = Status = null;
            next = skip ? DateTime.UtcNow.AddDays(1) : remind;
            if (Changed != null) Changed();
        }

        private string AcceptRelease(string json, bool automatic)
        {
            var release = StableRelease(json);
            string tag = release.GetNamedString("tag_name");
            if (ParseTag(tag) > ParseTag(AppInfo.Version)) AppUpdate.ValidateAsset(release, tag);
            SetVersion(tag);
            if (automatic && (tag == skipped || DateTime.UtcNow < remind)) Available = Status = null;
            return tag;
        }
        private Task<string> request;
        private Task<AppUpdate> download;
        private volatile int progress;
        private int reported;
        private bool manual, completing;
        internal string Available { get; private set; }
        internal string Status { get; private set; }
        internal bool Updating { get { return download != null; } }
        internal bool Busy { get { return request != null || Updating; } }
        internal event Action<AppUpdate> Install;
        internal event Action UpdateFailed;
        internal event Action Changed;
        internal event Action<string> Notification;

        internal ReleaseChecker(string cache, Func<string> fetch = null, Func<Uri, int, Action<int>, byte[]> readAsset = null)
        {
            this.cache = cache;
            this.fetch = fetch ?? Fetch;
            this.readAsset = readAsset;
            next = DateTime.UtcNow.AddSeconds(12);
            try
            {
                if (File.Exists(cache + ".choice") && new FileInfo(cache + ".choice").Length < 150)
                {
                    var lines = File.ReadAllLines(cache + ".choice");
                    long ticks;
                    if (lines.Length == 2 && Int64.TryParse(lines[1], out ticks) && ticks >= 0 && ticks <= DateTime.MaxValue.Ticks)
                    { skipped = lines[0]; remind = new DateTime(ticks, DateTimeKind.Utc); }
                }
                if (!File.Exists(cache) || new FileInfo(cache).Length > 1024 * 1024) return;
                string json = File.ReadAllText(cache);
                if (!json.TrimStart().StartsWith("{")) return;
                DateTime modified = File.GetLastWriteTimeUtc(cache);
                if (modified > DateTime.UtcNow || modified.AddDays(1) <= DateTime.UtcNow) return;
                AcceptRelease(json, true);
                next = remind > modified ? remind : modified.AddDays(1);
            }
            catch (Exception error) { AppLog.Write("Reading release cache", error); }
        }

        internal static HttpWebRequest Request(Uri address)
        {
            // Legacy .NET Framework executables can default to TLS 1.0.
            if (ServicePointManager.SecurityProtocol != SecurityProtocolType.SystemDefault &&
                (ServicePointManager.SecurityProtocol & SecurityProtocolType.Tls12) == 0)
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var http = (HttpWebRequest)WebRequest.Create(address);
            http.UserAgent = "DesktopHover/" + AppInfo.Version;
            http.AllowAutoRedirect = false;
            return http;
        }

        private static string Fetch()
        {
            var http = Request(new Uri(Endpoint));
            http.Accept = "application/vnd.github+json";
            http.Timeout = http.ReadWriteTimeout = 10000;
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

        internal static JsonObject StableRelease(string json)
        {
            var release = JsonObject.Parse(json);
            if (release.GetNamedBoolean("draft") || release.GetNamedBoolean("prerelease"))
                throw new InvalidDataException("A published stable release is required.");
            return release;
        }

        private void SetVersion(string tag)
        {
            Available = ParseTag(tag) > ParseTag(AppInfo.Version) ? tag : null;
            Status = Available == null ? "up_to_date" : "update_ready";
        }

        internal void CheckNow()
        {
            if (Updating) return;
            manual = true;
            if (!Busy) Begin();
        }

        internal void UpdateNow()
        {
            if (Busy || Available == null || Install == null) return;
            string tag = Available;
            progress = reported = 0;
            Status = "update_running";
            download = Task.Run(() => AppUpdate.Download(fetch(), tag, percent => progress = percent, readAsset));
            if (Changed != null) Changed();
        }

        internal string ButtonText(string language)
        {
            return Updating ? reported + "%" : L10n.Text(language, "update_now");
        }

        private void PollUpdate()
        {
            if (!download.IsCompleted)
            {
                if (reported == progress) return;
                reported = progress;
                if (Changed != null) Changed();
                return;
            }
            if (completing) return;
            completing = true;
            try
            {
                var package = download.GetAwaiter().GetResult();
                Install(package);
                Available = null;
                Status = null;
            }
            catch (Exception error)
            {
                if (error is InvalidDataException && error.Message == AppUpdate.ReleaseChanged)
                {
                    Available = null;
                    next = DateTime.UtcNow;
                }
                Status = "update_failed";
                AppLog.Write("Updating Desktop Hover", error);
            }
            finally { download = null; completing = false; }
            if (Changed != null) Changed();
            if (Status == "update_failed" && UpdateFailed != null) UpdateFailed();
        }

        private void Begin()
        {
            Status = "media_loading";
            request = Task.Run(fetch);
            if (Changed != null) Changed();
        }

        internal void Tick(bool enabled, DateTime now)
        {
            if (Updating) { PollUpdate(); return; }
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
                    string previous = Available;
                    string tag = AcceptRelease(json, notify);
                    next = now.AddDays(1);
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(cache));
                        File.WriteAllText(cache, json);
                    }
                    catch (Exception error) { AppLog.Write("Saving release cache", error); }
                    if (notify && Available != null && previous != Available && Notification != null)
                        Notification(Available);
                }
                else Status = null;
            }
            catch (Exception error)
            {
                if (handle) Available = null;
                Status = handle ? "check_failed" : null;
                if (handle) AppLog.Write("Checking GitHub releases", error);
            }
            if (Changed != null) Changed();
        }
    }
}
