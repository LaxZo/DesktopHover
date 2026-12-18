using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static void Personalization()
        {
            var at = new Point(300, 300);
            string root = Directory.CreateDirectory(Path.Combine(output, "profile-" + Guid.NewGuid().ToString("N"))).FullName;
            string storage = Path.Combine(root, "prefs.ini");
            var prefs = new AppSettings { Language = "lv", AnimationsEnabled = false, CornerRadius = 24,
                AccentHex = "48B4DF", Transparency = 25, CheckUpdates = false, DelayMs = 750 };
            prefs.SetFolderExcluded(Path.Combine(root, "Privāts = 2"), true);
            prefs.SetExtensionDisabled("zip", true);
            prefs.SetFormat("PNG", new FormatOptions { Width = 480, Delay = 0 });
            prefs.SetFormat(".avi", new FormatOptions { Autoplay = false, Volume = 25, Delay = 1500 });
            prefs.Save(storage);
            AppSettings original = AppSettings.Import(storage, true);
            Check(original.StartWithWindows && !original.CheckUpdates && original.AccentHex == "48B4DF" &&
                original.CornerRadius == 24 && original.Transparency == 25 && original.ExcludedFolders.Length == 1 &&
                original.DisabledExtensions == ".zip", "complete backup preserves preferences and the destination startup registration");
            Check(original.OptionsFor("TEST.PNG").Width == 480 && original.OptionsFor("media.AVI").Autoplay == false &&
                original.OptionsFor("other.bmp").Inherits && original.EarliestDelay == 0, "extension rules survive export with independent inherited values");
            var copy = original.Clone();
            copy.SetFormat(".PNG", new FormatOptions());
            Check(copy.EarliestDelay == 750 && copy.OptionsFor(".png").Inherits && !original.OptionsFor(".png").Inherits,
                "resetting a cloned rule does not alter the original");
            string backup = File.ReadAllText(storage);
            foreach (string broken in new[] { "width=500", "# Desktop Hover", backup.Replace("corner_radius=24", "corner_radius=500"),
                backup.Replace("language=lv", "language=unknown"), backup.Replace("format.png=480", "format.png=broken"),
                backup.Replace("shortcut_pin=Ctrl+Alt+P", "shortcut_pin=Ctrl+Alt+H"), backup + "unrelated=true" })
            {
                string bad = Path.Combine(root, "bad.ini");
                File.WriteAllText(bad, broken);
                bool rejected = false;
                try { AppSettings.Import(bad, false); } catch (InvalidDataException) { rejected = true; }
                Check(rejected && File.ReadAllText(storage) == backup, "import rejects unrelated, partial or invalid data without changing stored settings");
            }

            string imagePath = Path.Combine(root, "first.png"), other = Path.Combine(root, "two.txt");
            WriteImage(imagePath, Color.Coral); File.WriteAllText(other, "second file");
            using (var hover = new PreviewWindow())
            {
                hover.Configure(prefs);
                hover.ShowFile(imagePath, at, Rectangle.Empty);
                Until(() => hover.HasImage, 6000);
                Check(hover.DisplayedImageSize.Width == 480 && Math.Abs(hover.Opacity - .75) < .01 &&
                    Brand.AccentFill.ToArgb() == Color.FromArgb(72,180,223).ToArgb(), "custom color, transparency and per-file size reach a real preview");
                Check(!hover.Region.IsVisible(4,4), "larger corner radius clips more of the outer corner");
                var tiny = prefs.Clone(); tiny.CornerRadius = 4;
                hover.Configure(tiny);
                Check(hover.Region.IsVisible(4,4) && hover.HasImage, "switching the radius updates the cached region without losing the image");
                hover.ShowFile(other, at, Rectangle.Empty);
                Check(Field<int>(hover, "maximumPreviewWidth") == prefs.MaxWidth, "switching formats restores global sizes");
                string video = Path.Combine(root, "video.avi"); WriteVideo(video);
                hover.ShowFile(video, at, Rectangle.Empty);
                Until(() => hover.MediaState == "media_paused", 15000);
                Check(hover.Opacity == 1 && !hover.AllowTransparency && Field<int>(hover, "volumePercent") == 25,
                    "per-format playback starts paused at the configured volume on a non-layered surface");
                hover.ShowFile(imagePath, at, Rectangle.Empty);
                Until(() => hover.HasImage, 5000);
                Check(Math.Abs(hover.Opacity - .75) < .01, "transparency returns after leaving video playback");
                tiny.Theme = "glass"; hover.Configure(tiny);
                Check(hover.Opacity == 1 && WindowBackdrop.IsRequested(hover), "glass keeps its non-layered material");
            }

            string firstRun = Path.Combine(root, "welcome.ini");
            using (var context = new HoverContext())
            {
                Field<Timer>(context, "timer").Stop();
                typeof(HoverContext).GetField("settings", Private).SetValue(context, prefs);
                context.StartServices(firstRun);
                Call(context, "ShowSettingsAt", at); Pump(80);
                var owner = Field<SettingsWindow>(context, "settingsWindow");
                var welcome = Field<PersonalizationWindow>(owner, "personalization");
                Check(welcome.Visible && Field<Panel[]>(welcome, "pages")[3].Visible && File.Exists(firstRun),
                    "first launch opens the quick guide and records initial preferences");
                Field<HoverButton>(welcome, "done").PerformClick();
                Call(context, "ShowSettingsAt", at);
                Check(Field<PersonalizationWindow>(owner, "personalization") == null, "guide closes without reopening on every settings visit");
                owner.Close();
                prefs.PinnedDisplay = Screen.FromPoint(at).DeviceName;
                var pins = Field<List<PreviewWindow>>(context, "pins");
                foreach (string file in new[] { imagePath, other, imagePath })
                {
                    typeof(HoverContext).GetField("lastPreview", Private).SetValue(context, new HoverItem { Path = file });
                    Call(context, "PinPreview");
                }
                Until(() => pins.Count == 2 && pins[0].HasImage, 6000);
                Check(pins[0].CurrentPath == imagePath && pins[1].CurrentPath == other && pins[0].Visible && pins[1].Visible &&
                    pins[0].Location != pins[1].Location && pins.TrueForAll(p => Screen.FromPoint(at).WorkingArea.Contains(p.Bounds)),
                    "independent windows cascade on the requested display and re-pinning reuses the visible file");
                var first = pins[0];
                prefs.RoundedCorners = false; Call(context, "ConfigurePins");
                Check(pins.TrueForAll(p => p.Region == null), "appearance changes reach all pins");
                prefs.SetExtensionDisabled(".txt", true); Call(context, "ConfigurePins");
                Check(pins.Count == 1 && pins[0] == first && first.HasImage, "disabling a type removes only its windows");
                first.Close();
                Check(pins.Count == 0, "closing a pin removes its reference");
                prefs.SetExtensionDisabled(".txt", false); prefs.RoundedCorners = true;
            }
            using (var context = new HoverContext())
            {
                Field<Timer>(context, "timer").Stop();
                context.StartServices(firstRun);
                Check(Field<string>(context, "welcomePath") == null, "returning users skip automatic onboarding");
            }
            TestReleaseChecker(root);
            using (var owner = new SettingsWindow(prefs, false, value => { prefs = value; value.Save(storage); }, null))
            {
                owner.Releases = new ReleaseChecker(Path.Combine(root, "ui-cache"), () =>
                    "{\"tag_name\":\"v2.0.0\",\"draft\":false,\"prerelease\":false}");
                owner.ShowCentered(at); Pump(90);
                var entry = Field<HoverButton>(owner, "personalizeButton");
                Check(entry.Visible && !entry.Bounds.IntersectsWith(Field<HoverButton>(owner, "rulesButton").Bounds), "personalization is separate from preview rules");
                entry.PerformClick(); Pump(60);
                var panel = Field<PersonalizationWindow>(owner, "personalization");
                Check(panel.Visible && Screen.FromPoint(at).WorkingArea.Contains(panel.Bounds), "preferences stay on the owner display");
                Field<HoverSlider>(panel, "radius").Value = 18;
                Field<HoverSlider>(panel, "transparency").Value = 20;
                Check(AppSettings.Load(storage).CornerRadius == 18 && prefs.Transparency == 20, "appearance sliders persist");
                panel.SelectPage(1);
                Field<HoverSearchBox>(panel, "search").Editor.Text = ".mp4";
                var fields = Field<WorksheetPicker[]>(panel, "fields");
                fields[0].SelectedIndex = 5; fields[1].SelectedIndex = 3; fields[2].SelectedIndex = 6; fields[3].SelectedIndex = 2;
                var applied = AppSettings.Load(storage).OptionsFor("movie.mp4");
                Check(applied.Width == 1080 && applied.Delay == 250 && applied.Volume == 40 && applied.Autoplay == false,
                    "format editor saves only the selected extension");
                panel.SelectPage(2);
                Field<HoverToggle>(panel, "updates").PerformClick();
                Check(AppSettings.Load(storage).CheckUpdates, "automatic check toggle persists");
                Field<HoverButton>(panel, "check").PerformClick();
                Until(() => { owner.Releases.Tick(false, DateTime.UtcNow); return !owner.Releases.Busy; }, 3000);
                Check(Field<Label>(panel, "status").Text.Contains(L10n.Text("lv", "up_to_date")), "manual check shows its result in the current language");
                foreach (var language in new[] { "lv", "en" })
                {
                    prefs.Language = language; owner.UpdateSettings(prefs);
                    for (int i = 0; i < 4; i++)
                    {
                        panel.SelectPage(i); Pump(50);
                        Snapshot(panel, "preferences-" + language + "-" + i + ".png");
                    }
                }
                panel.SelectPage(1); Field<HoverButton>(panel, "resetFormat").PerformClick();
                Check(prefs.OptionsFor(".mp4").Inherits && !prefs.OptionsFor(".avi").Inherits, "resetting a single type preserves unrelated rules");
                panel.Close(); owner.Close();
            }
            Brand.SetTheme("dark");
        }

        private static void TestReleaseChecker(string root)
        {
            string cache = Path.Combine(root, "release-check");
            int requests = 0, notices = 0;
            string response = "{\"tag_name\":\"v2.10.0\",\"draft\":false,\"prerelease\":false}";
            var releases = new ReleaseChecker(cache, () => { requests++; return response; });
            releases.Notification += tag => notices++;
            DateTime now = DateTime.UtcNow.AddMinutes(1);
            releases.Tick(false, now);
            Check(!releases.Busy && requests == 0, "disabled update checks do not contact GitHub");
            releases.Tick(true, now);
            Until(() => { releases.Tick(true, now); return !releases.Busy; }, 3000);
            Check(releases.Available == "v2.10.0" && notices == 1 && requests == 1, "new stable version notifies once");
            releases.Tick(true, now.AddHours(23));
            var cached = new ReleaseChecker(cache, () => { requests++; return response; });
            cached.Tick(true, now);
            Check(!cached.Busy && cached.Available == "v2.10.0" && requests == 1, "successful checks persist across restarts for a day");
            response = "{\"tag_name\":\"v3.0\",\"draft\":false,\"prerelease\":true}";
            releases.CheckNow();
            Until(() => { releases.Tick(false, now); return !releases.Busy; }, 3000);
            Check(releases.Status == "check_failed" && notices == 1, "pre-release metadata cannot trigger notifications");
            Check(ReleaseChecker.ParseTag("2.0") == ReleaseChecker.ParseTag("v2.0.0") &&
                ReleaseChecker.ParseTag("2.10") > ReleaseChecker.ParseTag("2.9"), "version comparison is numeric with equivalent zero components");
        }
    }
}
