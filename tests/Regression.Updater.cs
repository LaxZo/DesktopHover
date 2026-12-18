using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using Microsoft.CSharp;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static string ReleaseJson(string tag, byte[] bytes)
        {
            string digest;
            using (var sha = SHA256.Create()) digest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            return "{\"tag_name\":\"" + tag + "\",\"draft\":false,\"prerelease\":false,\"assets\":[{\"name\":\"notes.txt\"}," +
                "{\"name\":\"DesktopHover.exe\",\"state\":\"uploaded\",\"size\":" + bytes.Length +
                ",\"digest\":\"sha256:" + digest + "\",\"browser_download_url\":\"https://github.com/LaxZo/DesktopHover/releases/download/" +
                tag + "/DesktopHover.exe\"}]}";
        }

        private static void UpdateWorkflow()
        {
            string root = Directory.CreateDirectory(Path.Combine(output, "update " + Guid.NewGuid().ToString("N"))).FullName;
            string cache = Path.Combine(root, "tag.txt");
            string target = Path.Combine(root, "Desktop Hover.exe");
            File.Copy(Application.ExecutablePath, target);
            // Build a local fixture with a genuine Windows version resource. No
            // request goes to GitHub and the user's executable is never opened for writing.
            string fixture = Path.Combine(root, "next.exe");
            Version current = ReleaseChecker.ParseTag(AppInfo.Version);
            string next = new Version(current.Major, current.Minor + 1).ToString();
            string tag = "v" + next;
            using (var compiler = new CSharpCodeProvider())
            {
                var result = compiler.CompileAssemblyFromSource(new CompilerParameters { GenerateExecutable = true,
                    OutputAssembly = fixture, CompilerOptions = "/platform:x64 /target:winexe" },
                    "using System.Reflection; [assembly: AssemblyTitle(\"Desktop Hover\")] " +
                    "[assembly: AssemblyProduct(\"Desktop Hover\")] [assembly: AssemblyVersion(\"" + next + ".0.0\")] " +
                    "[assembly: AssemblyInformationalVersion(\"" + next + "\")] class Fixture { static int Main() { return 17; } }");
                if (result.Errors.HasErrors) throw new Exception(result.Errors[0].ErrorText);
            }
            byte[] valid = File.ReadAllBytes(fixture);
            string metadata = ReleaseJson(tag, valid);
            int reads = 0, installs = 0, failed = 0;
            string response = ReleaseJson("v" + AppInfo.Version, valid);
            AppUpdate installed = null;
            var at = AtDisplay(300, 300);
            using (var resume = new ManualResetEvent(false))
            using (var owner = new SettingsWindow(new AppSettings { Language = "en", AnimationsEnabled = false }, false, null, null))
            {
                var releases = new ReleaseChecker(cache, () => response, delegate(Uri address, int size, Action<int> progress)
                {
                    Interlocked.Increment(ref reads);
                    progress(42);
                    if (!resume.WaitOne(5000)) throw new TimeoutException();
                    var copy = (byte[])valid.Clone();
                    if (reads == 1) copy[0] ^= 1;
                    return copy;
                });
                releases.Install += package => { installs++; package.Install(target); installed = package; };
                releases.UpdateFailed += delegate { failed++; };
                owner.Releases = releases;
                owner.ShowCentered(at);
                owner.ShowPersonalization(2);
                var panel = Field<PersonalizationWindow>(owner, "personalization");
                var footer = Field<HoverButton>(owner, "updateButton");
                var app = Field<HoverButton>(panel, "updateButton");
                var check = Field<HoverButton>(panel, "check");
                Action wait = () => Until(() => { releases.Tick(false, DateTime.UtcNow); return !releases.Busy; }, 6000);
                Check(!footer.Visible && !app.Visible, "no update action before a release is known");
                check.PerformClick(); wait();
                Check(!footer.Visible && !app.Visible && reads == 0, "equal version hides both buttons without downloading");
                response = metadata;
                check.PerformClick(); wait(); Pump(60);
                Check(footer.Visible && app.Visible && footer.Enabled && app.Enabled && footer.Text == "Update" &&
                    app.Text == "Update" && reads == 0, "checking a newer stable release shows both actions without installing");
                Check(footer.Right < owner.SettingsViewport.Controls["github-project"].Left &&
                    footer.Left > Field<Label>(owner, "autosavedLabel").Right && owner.SettingsViewport.ClientRectangle.Contains(footer.Bounds),
                    "the footer update action fits ahead of the GitHub, theme and language controls");
                Check(!app.Bounds.IntersectsWith(check.Bounds) && !app.Bounds.IntersectsWith(Field<Label>(panel, "status").Bounds),
                    "the App update action has its own space next to the version");
                Snapshot(owner, "update-settings-en.png"); Snapshot(panel, "update-app-en.png");
                var prefs = new AppSettings { Language = "lv", AnimationsEnabled = false };
                owner.UpdateSettings(prefs);
                Check(footer.Text == "Atjaunināt" && app.Text == footer.Text, "both buttons follow language changes");
                Snapshot(owner, "update-settings-lv.png"); Snapshot(panel, "update-app-lv.png");
                owner.ClientSize = new Size(520, 600);
                owner.SettingsViewport.ScrollControlIntoView(footer); Pump(60);
                Check(owner.SettingsViewport.ClientRectangle.Contains(footer.Bounds) &&
                    !footer.Bounds.IntersectsWith(Field<Label>(owner, "autosavedLabel").Bounds),
                    "a narrow window stacks the footer without clipping the update button");
                Snapshot(owner, "update-narrow.png");
                app.PerformClick();
                Until(() => { releases.Tick(false, DateTime.UtcNow); return footer.Text == "42%"; }, 3000);
                Check(footer.Text == app.Text && !footer.Enabled && !app.Enabled && !check.Enabled, "the same download progress disables both actions");
                releases.UpdateNow(); releases.CheckNow();
                resume.Set(); wait();
                Check(failed == 1 && reads == 1 && installs == 0 && footer.Enabled && app.Enabled &&
                    FileVersionInfo.GetVersionInfo(target).ProductVersion == AppInfo.Version,
                    "bad hashes and concurrent clicks leave the old executable intact and allow retry");
                footer.PerformClick(); wait();
                Check(reads == 2 && installs == 1 && installed != null && !footer.Visible && !app.Visible &&
                    FileVersionInfo.GetVersionInfo(target).ProductVersion == next &&
                    FileVersionInfo.GetVersionInfo(target + ".previous").ProductVersion == AppInfo.Version,
                    "footer installs only the verified executable and preserves the previous version");
                bool restored = false;
                using (File.OpenRead(target + ".previous"))
                {
                    try { installed.Restart(delegate { throw new IOException("test launch failure"); }); }
                    catch (IOException) { restored = FileVersionInfo.GetVersionInfo(target).ProductVersion == AppInfo.Version; }
                }
                Check(restored, "a launch failure restores the original executable");
                var crash = AppUpdate.Download(metadata,tag,delegate { },delegate { return valid; });
                crash.Install(target);
                restored = false;
                try { crash.Restart(AppUpdate.Launch); }
                catch (IOException) { restored = FileVersionInfo.GetVersionInfo(target).ProductVersion == AppInfo.Version; }
                Check(restored,"early nonzero process exit rolls back the updated EXE");
                panel.Close(); owner.Close();
            }

            var cached = new ReleaseChecker(cache);
            Check(cached.Available == tag, "an update survives closing settings or restarting before installation");
            foreach (string invalid in new[] { metadata.Replace("github.com/", "example.org/"),
                metadata.Replace("sha256:", "other:"), metadata.Replace("\"draft\":false", "\"draft\":true"),
                metadata.Replace("DesktopHover.exe", "Another.exe"), metadata.Replace(tag, "v2.0") })
            {
                bool rejected = false;
                try { AppUpdate.Download(invalid, tag, delegate { }, delegate { throw new Exception("unexpected download"); }); }
                catch (InvalidDataException) { rejected = true; }
                Check(rejected, "untrusted or obsolete assets are rejected before downloading");
            }
            bool mismatched = false;
            try
            {
                AppUpdate.Download(metadata.Replace(tag, tag + ".1"), tag + ".1", delegate { }, delegate { return valid; }).Install(target);
            }
            catch (InvalidDataException) { mismatched = true; }
            Check(mismatched && Directory.GetFiles(root, "*.tmp").Length == 0 &&
                FileVersionInfo.GetVersionInfo(target).ProductVersion == AppInfo.Version, "wrong executable version leaves no staged file");
        }
    }
}
