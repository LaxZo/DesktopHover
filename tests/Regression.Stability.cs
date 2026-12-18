using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static void Stability()
        {
            RegionalData();
            PendingSettingsAndClose();
            PinnedTextRecovery();
            SearchLayout();
        }

        private static void RegionalData()
        {
            string path = Path.Combine(output, "amounts.csv");
            File.WriteAllText(path, "Rīga;1,20;2,40\r\nCēsis;5;4,50\r\nValka;4,20;6,00");
            var rows = TextPreviewContent.Load(path).TableRows;
            Check(rows.All(r => r.Length == 3) && rows[0][0] == "Rīga" && rows[1][2] == "4,50",
                "consistent semicolon columns win over varying numbers of decimal commas");
            File.WriteAllText(path, "\"Rīga, LV\";-1,20;+2,40\nCēsis;5,10;4,50");
            rows = TextPreviewContent.Load(path).TableRows;
            Check(rows[0][0] == "Rīga, LV" && rows[0][1] == "-1,20" && rows[1][2] == "4,50",
                "decimal ties support quoted labels and signed amounts");
            File.WriteAllText(path, "Name,Note,Amount\nAlice,\"a;b;c\",12.25\nBob,one;two,3");
            rows = TextPreviewContent.Load(path).TableRows;
            Check(rows[1][1] == "a;b;c" && rows[2][2] == "3", "ordinary comma CSV keeps literal semicolons");

            path = Path.Combine(output, "channel.svg");
            File.WriteAllText(path, "<svg xmlns='http://www.w3.org/2000/svg' width='30' height='10'>" +
                "<rect width='10' height='10' fill='rgb(100%, 50%, 0%)'/>" +
                "<rect x='10' width='10' height='10' fill='rgb(255,128,0)'/>" +
                "<rect x='20' width='10' height='10' fill='#ff8000'/></svg>");
            int width, height;
            using (var image = SvgPreview.Load(path, new Size(30, 10), CancellationToken.None, out width, out height))
                Check(new[] { 5, 15, 25 }.All(x => image.GetPixel(x, 5).ToArgb() == Color.FromArgb(255, 128, 0).ToArgb()),
                    "percentage, byte and hexadecimal SVG colors agree");
        }

        private static void PendingSettingsAndClose()
        {
            Exception failure = null;
            ThreadExceptionEventHandler capture = (sender, e) => failure = e.Exception;
            Application.ThreadException += capture;
            try
            {
                foreach (bool close in new[] { false, true })
                {
                    var initial = new AppSettings { Language = "lv", AnimationsEnabled = false, VolumePercent = 90 };
                    AppSettings saved = null;
                    using (var w = new SettingsWindow(initial, false, value => saved = value, null))
                    {
                        w.ShowInTaskbar = false; w.Opacity = 0; w.StartPosition = FormStartPosition.Manual; w.Location = AtDisplay(300,100); w.Show();
                        w.ClientSize = new Size(1000, 780); Pump(40);
                        var toggle = Field<HoverToggle>(w, "windowsInfoTipsToggle");
                        toggle.PerformClick(); toggle.PerformClick();
                        var volume = Field<HoverSlider>(w, "volumeSlider");
                        volume.Value = 57;
                        var incoming = initial.Clone(); incoming.DelayMs = 750;
                        w.UpdateSettings(incoming);
                        Pump(400);
                        Check(saved != null && saved.VolumePercent == 57 && saved.DelayMs == 750,
                            "applying a tray preference retains pending slider edits");
                        volume.Value = 44;
                        incoming.VolumePercent = 22;
                        w.UpdateSettings(incoming);
                        Check(volume.Value == 22 && !Field<bool>(w, "pendingSave"), "a newer edit to the same setting wins");
                        w.ClientSize = new Size(650, 600); Pump(40);
                        w.SettingsViewport.ScrollControlIntoView(toggle); Pump(30);
                        volume.Value = 38;
                        if (close) w.Close();
                    }
                    Pump(30);
                    if (failure != null) throw new InvalidOperationException("Closing a resized settings window failed", failure);
                    Check(saved.VolumePercent == 38, "settings close flushes the last pending edit without a tooltip exception");
                }
            }
            finally { Application.ThreadException -= capture; }
        }

        private static void PinnedTextRecovery()
        {
            string path = Path.Combine(output, "recover.txt");
            var at = AtDisplay(200, 200);
            File.WriteAllText(path, "before");
            using (var w = new PreviewWindow(true))
            {
                var settings = new AppSettings { Language = "en", AnimationsEnabled = false };
                w.Configure(settings);
                w.ShowFile(path, at, Rectangle.Empty);
                // Complete the reader without pumping the timer that consumes the first stamp.
                Check(Field<Task>(w, "textTask").Wait(5000), "initial read finishes before the first polling tick");
                Call(w, "CompleteTextLoad");
                File.WriteAllLines(path, Enumerable.Range(0, 330).Select(i => i % 50 == 0 ? "target" : "line"));
                Func<TextPreviewContent> text = () => Field<TextPreviewContent>(w, "textPreview");
                Until(() => text() != null && text().RowCount == 300, 5000);
                PreviewKey(w, Keys.Control | Keys.F);
                Field<TextBox>(w, "findText").Text = "target";
                for (int i = 0; i < 4; i++) PreviewKey(w, Keys.F3);
                int offset = Field<int>(w, "textOffset");
                var count = Field<ToolStripLabel>(w, "findCount");
                RefreshAndWait(w);
                Check(offset > 0 && Field<int>(w, "textOffset") == offset && count.Text == "5 / 6",
                    "refresh preserves the fifth match and the scrolled view");
                var previous = text();
                settings.Language = "lv"; w.Configure(settings);
                Check(text() == previous && Field<string>(w, "description").Contains(L10n.Text("lv", "text_truncated")) &&
                    w.AccessibleName == L10n.Text("lv", "text_preview"), "language change refreshes pinned metadata without disk reload");

                using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    RefreshAndWait(w);
                    Check(w.MediaState == "text_unavailable" && Field<int>(w, "matchIndex") == -1, "a locked file invalidates stale matches");
                    foreach (Keys key in new[] { Keys.F3, Keys.Shift | Keys.F3, Keys.Enter }) PreviewKey(w, key);
                    Pump(900);
                    Check(text() == null && !Property<bool>(w, "IsPreviewLoading"), "a held lock does not repeatedly redraw the loading screen");
                }
                Until(() => text() != null, 5000);
                Check(count.Text == "5 / 6", "releasing a lock without changing the timestamp restores the search automatically");
                File.WriteAllLines(path, Enumerable.Range(0, 300).Select(i => i > 0 && i % 50 == 0 ? "target" : "line"));
                RefreshAndWait(w);
                Check(count.Text == "4 / 5", "removing an earlier hit keeps the selected source row");
                File.Delete(path); RefreshAndWait(w);
                Check(w.MediaState == "file_unavailable", "a missing text file keeps the pinned viewer open");
                File.WriteAllText(path, "only target");
                Until(() => text() != null, 5000);
                Check(count.Text == "1 / 1" && Field<int>(w, "textOffset") == 0, "returning shorter text selects the nearest remaining hit");

                string csv = Path.Combine(output, "repin.csv");
                File.WriteAllText(csv, "old,values");
                w.ShowFile(csv, at, Rectangle.Empty);
                Check(Field<Task>(w, "textTask").Wait(5000), "initial CSV read completes");
                Call(w, "CompleteTextLoad");
                File.WriteAllText(csv, "new,values,here");
                w.ShowFile(csv, at, Rectangle.Empty);
                Until(() => !Field<bool>(w, "repinRequested") && text() != null, 5000);
                Check(text().TableColumns == 3 && !Field<bool>(w, "findOpen"),
                    "an immediate second pin catches the rewrite without the previous file's search");
                w.ClearPreview();
                using (File.Open(csv, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    w.ShowFile(csv, at, Rectangle.Empty);
                    Until(() => w.MediaState == "text_unavailable", 5000);
                }
                Until(() => text() != null, 5000);
                Check(text().TableRows[0][0] == "new", "a CSV locked on first open recovers without an edit");
            }
        }

        private static void SearchLayout()
        {
            string path = Path.Combine(output, "counts.log");
            File.WriteAllLines(path, Enumerable.Repeat(new string('a', 480), 300));
            using (var w = new PreviewWindow(true))
            {
                w.Configure(new AppSettings { AnimationsEnabled = false });
                w.ShowFile(path, AtDisplay(200, 200), Rectangle.Empty);
                Until(() => Field<TextPreviewContent>(w, "textPreview") != null, 5000);
                w.Size = w.MinimumSize;
                PreviewKey(w, Keys.Control | Keys.F);
                Field<TextBox>(w, "findText").Text = "a";
                PreviewKey(w, Keys.Shift | Keys.F3);
                foreach (var language in L10n.Languages)
                {
                    w.Configure(new AppSettings { Language = language.Code, AnimationsEnabled = false });
                    var bar = Field<ToolStrip>(w, "findBar");
                    Check(Field<ToolStripLabel>(w, "findCount").Text == "144000 / 144000" &&
                        Field<ToolStripButton>(w, "findClose").Placement == ToolStripItemPlacement.Main &&
                        bar.Items.Cast<ToolStripItem>().Where(item => item.Available).All(item => item.Bounds.Right <= bar.Width),
                        "minimum-width search keeps the counter and close button visible in " + language.Code);
                }
            }
        }
    }
}
