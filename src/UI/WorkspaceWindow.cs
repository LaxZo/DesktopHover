using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace DesktopHover
{
    internal sealed class WorkspaceWindow : Form
    {
        private readonly AppSettings draft;
        private readonly bool lv;
        private readonly System.Collections.Generic.List<Panel> pages = new System.Collections.Generic.List<Panel>();
        private readonly System.Collections.Generic.List<HoverButton> tabs = new System.Collections.Generic.List<HoverButton>();
        private readonly Panel sample = new Panel();
        private readonly Timer timer = new Timer { Interval = 24 };
        private readonly ListBox rules = new ListBox();
        private int frame;
        private readonly float scale;
        private string T(string en, string lat) { return lv ? lat : en; }
        private int D(int n) { return (int)Math.Round(n * scale); }

        internal WorkspaceWindow(AppSettings source, float scale, Func<AppSettings,bool> apply)
        {
            this.scale = scale;
            draft = source.Clone();
            lv = L10n.Culture(source.Language).TwoLetterISOLanguageName == "lv";
            Text = "Desktop Hover   ·   " + T("Workspace", "Darbvieta");
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            KeyPreview = true; DoubleBuffered = true;
            ClientSize = new Size(D(668), D(604));
            using (var shape = Brand.RoundRect(new RectangleF(0,0,Width,Height),D(14))) Region = new Region(shape);
            Font = new Font("Segoe UI", 14 * scale, GraphicsUnit.Pixel);
            BackColor = Brand.Background; ForeColor = Brand.Text;
            var footer = new Panel { Dock = DockStyle.Bottom, Height = D(62) };
            Controls.Add(footer);
            var heading = Place(this,new Label { Text=Text, Font = new Font("Segoe UI", 18 * scale,FontStyle.Bold,GraphicsUnit.Pixel),
                TextAlign=ContentAlignment.MiddleLeft },24,10,530,38);
            heading.BackColor = Brand.Background;
            heading.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                { ReleaseCapture(); SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero); }
            };
            var close = Place(this,new WindowCaptionButton(2){UiScale=scale},608,10,38,32);
            close.Click += delegate { Close(); };
            var save = ButtonAt(footer, T("Apply", "Saglabāt"), 484, 12, 164, delegate
            {
                draft.Validate();
                if (apply(draft.Clone())) DialogResult = DialogResult.OK;
            });
            save.Selected = true;
            CancelButton = ButtonAt(footer, T("Cancel", "Atcelt"), 302, 12, 164, Close);
            ButtonAt(footer, T("Identify monitors", "Atpazīt monitorus"), 16, 12, 218, DisplayNames.Identify);
            var general = Page(T("General", "Vispārīgi"));
            Toggle(general, T("Folder previews", "Mapju priekšskatījumi"), 20, draft.FolderPreview, b => draft.FolderPreview = b);
            Toggle(general, T("Quick Look   ·   Space on the selected file", "Quick Look   ·   atstarpes taustiņš atlasītam failam"),
                65, draft.QuickLook, b => draft.QuickLook = b);
            Toggle(general, T("Restore pinned windows on startup (stores local paths)", "Atjaunot piespraustos logus startējot (saglabā failu ceļus)"),
                110, draft.RestorePins, b => draft.RestorePins = b);
            Toggle(general, T("Pause hover during full-screen apps", "Pauzēt priekšskatījumus pilnekrāna režīmā"),
                155, draft.PauseFullscreen, b => draft.PauseFullscreen = b);
            LabelAt(general, T("Pause in these apps   ·   example   game.exe, obs64.exe", "Pauzēt lietotnēs   ·   piemēram, game.exe, obs64.exe"), 24, 212, 580);
            var apps = Place(general, new TextBox { Text = draft.PauseApps, MaxLength = 1024 }, 24, 250, 578, 36);
            apps.TextChanged += delegate { draft.PauseApps = apps.Text.Trim(); };
            LabelAt(general, T("Preview position", "Priekšskatījuma vieta"), 24, 316, 255);
            Pick(general, 286, 316, 316, T("Auto|Above|Below|Left|Right", "Automātiski|Augšā|Apakšā|Pa kreisi|Pa labi"), draft.Placement, i => draft.Placement = i);
            var motion = Page(T("Motion", "Animācijas"));
            LabelAt(motion, T("Transition", "Pāreja"), 24, 10, 160);
            LabelAt(motion, T("Style", "Veids"), 219, 10, 140);
            LabelAt(motion, T("Duration (ms)", "Ilgums (ms)"), 450, 10, 166);
            Transition(motion, T("Open", "Atvērt"), 54, draft.OpenMs, draft.OpenStyle, n => draft.OpenMs = n, i => draft.OpenStyle = i);
            Transition(motion, T("Close", "Aizvērt"), 104, draft.CloseMs, draft.CloseStyle, n => draft.CloseMs = n, i => draft.CloseStyle = i);
            Transition(motion, T("Switch file", "Mainīt failu"), 154, draft.SwitchMs, draft.SwitchStyle, n => draft.SwitchMs = n, i => draft.SwitchStyle = i);
            Place(motion, sample, 24, 216, 580, 186);
            sample.Paint += delegate(object sender, PaintEventArgs e)
            {
                int i = frame / 1200 % 3, ms = new[] { draft.OpenMs, draft.SwitchMs, draft.CloseMs }[i];
                int style = new[] { draft.OpenStyle, draft.SwitchStyle, draft.CloseStyle }[i];
                double t = style == 2 || !draft.AnimationsEnabled ? 1 : Math.Min(1, (frame % 1200) / (double)Math.Max(1, ms));
                if (i == 2) t = 1 - t;
                if (t <= 0) return;
                int distance = D((int)(24 * (1 - t)));
                e.Graphics.TranslateTransform(style == 1 ? distance : 0, style == 0 ? distance : 0);
                PaintSample(e.Graphics, new Rectangle(D(104), D(12), D(352), D(130)), draft.RoundedCorners ? D(draft.CornerRadius) : 0, draft.Transparency);
            };
            timer.Tick += delegate { frame += 24; sample.Invalidate(); };

            BuildRules(Page(T("Folder rules", "Mapju noteikumi")));
            BuildProfiles(Page(T("Profiles", "Profili")), apply);
            var diagnostics = Page(T("Diagnostics", "Diagnostika"));
            var report = Place(diagnostics, new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical }, 24, 28, 578, 248);
            report.Text = Summary();
            ButtonAt(diagnostics, T("Check a file", "Pārbaudīt failu"), 24, 302, 272, delegate
            {
                using (var file = new OpenFileDialog())
                    if (file.ShowDialog(this) == DialogResult.OK)
                    {
                        string path = file.FileName;
                        report.Text = Summary() + "\r\n\r\n" + (draft.IsExcluded(path) ? T("Excluded folder", "Izslēgta mape") :
                            !draft.Allows(path) ? T("File type disabled", "Formāts izslēgts") :
                            !ShellResolver.Supported(path) ? T("Unsupported type", "Neatbalstīts formāts") :
                            !ShellResolver.IsLocalFile(path) ? T("Unavailable or online-only", "Nav pieejams lokāli") :
                            T("Eligible for preview. Check installed codecs if decoding fails.", "Priekšskatījums atļauts. Pārbaudi kodekus, ja failu nevar nolasīt."));
                    }
            });
            ButtonAt(diagnostics, T("Copy report", "Kopēt pārskatu"), 320, 302, 282, delegate { try { Clipboard.SetText(report.Text); } catch { } });
            SelectSection(0);
            Shown += delegate
            {
                WindowBackdrop.ApplyCaption(this);
                var screen = Screen.FromControl(Owner ?? this).WorkingArea;
                Location = new Point(Math.Max(screen.Left, Math.Min(screen.Right-Width,Left)),
                    Math.Max(screen.Top, Math.Min(screen.Bottom-Height,Top)));
            };
        }

        private string Summary()
        {
            return "Desktop Hover " + AppInfo.Version + "   ·   " + Environment.OSVersion.Version + "\r\n" +
                String.Join("\r\n", Screen.AllScreens.Select(s => DisplayNames.Name(s) + "   " + s.Bounds.Size)) +
                "\r\n" + draft.Theme + "   ·   " + draft.Language + "   ·   " + draft.DelayMs + " ms   ·   " + draft.HoldKey +
                "\r\n" + T("Excluded folders", "Izslēgtās mapes") + "   " + draft.ExcludedFolders.Length;
        }

        internal static void PaintSample(Graphics g, Rectangle box, int radius, int transparency)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            SettingsWindow.FillRound(g, box, Math.Max(1, radius), UiMotion.Blend(Brand.Surface, Brand.Background, transparency / 100.0));
            box.Inflate(-7, -7);
            SettingsWindow.FillRound(g, new Rectangle(box.Left, box.Top, box.Width, box.Height * 2 / 3), Math.Max(1, radius - 4),
                UiMotion.Blend(Brand.Accent, Brand.Background, transparency / 100.0));
            TextRenderer.DrawText(g, "Desktop Hover    ·    2560 × 1080", SystemFonts.MessageBoxFont,
                new Rectangle(box.Left, box.Bottom - box.Height / 3, box.Width, box.Height / 3), Brand.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        }

        private void BuildProfiles(Panel page, Func<AppSettings,bool> apply)
        {
            string root = Path.Combine(Path.GetDirectoryName(AppSettings.DefaultPath), "Profiles");
            int y = 18;
            foreach (string name in new[] { "Work", "Editing", "Gaming", "Presentation" })
            {
                string path = Path.Combine(root, name + ".ini");
                LabelAt(page, name, 24, y, 170);
                var load = ButtonAt(page, T("Load", "Ielādēt"), 430, y, 172, delegate
                {
                    if (apply(AppSettings.Import(path, draft.StartWithWindows))) DialogResult = DialogResult.OK;
                });
                load.Enabled = File.Exists(path);
                ButtonAt(page, T("Save profile", "Saglabāt profilu"), 215, y, 194, delegate
                {
                    if (File.Exists(path) && MessageBox.Show(this, T("Replace profile?", "Aizstāt profilu?"), name,
                        MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    draft.Save(path); load.Enabled = true;
                });
                y += 68;
            }
        }

        private void BuildRules(Panel page)
        {
            Place(page, rules, 24, 22, 578, 174);
            rules.HorizontalScrollbar = true;
            rules.Items.AddRange(draft.Rules.ToArray());
            LabelAt(page, "px", 24, 208, 98); LabelAt(page, "ms", 166, 208, 100);
            LabelAt(page, "%", 312, 208, 100); LabelAt(page, T("Hold", "Taustiņš"), 456, 208, 130);
            var w = Number(page, 24, 246, 320, 1600, draft.MaxWidth);
            var d = Number(page, 166, 246, 0, 2000, draft.DelayMs);
            var v = Number(page, 312, 246, 0, 100, draft.VolumePercent);
            var key = Pick(page, 456, 246, 144, T("Auto|Shift|Ctrl|Alt", "Auto|Shift|Ctrl|Alt"), 0, i => { });
            ButtonAt(page, T("Choose folder and add", "Izvēlēties un pievienot mapi"), 24, 316, 304, delegate
            {
                using (var dialog = new FolderBrowserDialog { ShowNewFolderButton = false })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedPath.StartsWith(@"\\")) return;
                    var rule = new FolderRule(dialog.SelectedPath, (int)w.Value, (int)d.Value, (int)v.Value, PreviewRuleChoices.Modifiers[key.SelectedIndex]);
                    draft.Rules.RemoveAll(r => String.Equals(r.Path,rule.Path,StringComparison.OrdinalIgnoreCase));
                    draft.Rules.Add(rule);
                    rules.Items.Clear(); rules.Items.AddRange(draft.Rules.ToArray());
                }
            });
            ButtonAt(page, T("Remove", "Noņemt"), 350, 316, 252, delegate
            {
                if (rules.SelectedIndex < 0) return;
                draft.Rules.RemoveAt(rules.SelectedIndex); rules.Items.RemoveAt(rules.SelectedIndex);
            });
        }

        private void Transition(Control page, string text, int y, int ms, int style, Action<int> duration, Action<int> change)
        {
            LabelAt(page, text, 24, y, 190);
            Pick(page, 219, y, 206, T("Vertical|Horizontal|Off", "Vertikāla|Horizontāla|Izslēgta"), style, change);
            Number(page, 450, y, 0, 800, ms).ValueChanged += (sender,e) => duration((int)((NumericUpDown)sender).Value);
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h,int m,IntPtr wp,IntPtr lp);

        internal void SelectSection(int index)
        {
            for (int i=0; i<pages.Count; i++)
            {
                pages[i].Visible=i==index;
                tabs[i].Selected=i==index;
            }
            frame=0; timer.Enabled=index==1 && draft.AnimationsEnabled;
        }

        private Panel Page(string name)
        {
            int index=pages.Count;
            tabs.Add(ButtonAt(this,name,17+128*index,58,120,()=>SelectSection(index)));
            var page = Place(this,new Panel { AutoScroll=true },12,108,644,428);
            page.BackColor=Brand.Background;
            pages.Add(page); return page;
        }
        private C Place<C>(Control page, C c, int x, int y, int w, int h = 34) where C : Control
        {
            c.SetBounds(D(x),D(y),D(w),D(h)); c.BackColor = Brand.Surface; c.ForeColor = Brand.Text;
            page.Controls.Add(c); return c;
        }
        private NumericUpDown Number(Control page, int x, int y, int min, int max, int value)
        { return Place(page, new NumericUpDown { Minimum = min, Maximum = max, Value = value }, x, y, 126); }
        private void LabelAt(Control page, string text, int x, int y, int width)
        { Place(page, new Label { Text = text, TextAlign = ContentAlignment.MiddleLeft }, x, y, width).BackColor = Brand.Background; }
        private void Toggle(Control page, string text, int y, bool value, Action<bool> change)
        {
            var toggle = Place(page, new HoverToggle { Text = text, Checked = value, Detail = T("Disabled","Izslēgts"), UiScale=scale }, 24, y, 578, 43);
            Action state = () => toggle.Detail = toggle.Checked ? T("Enabled","Ieslēgts") : T("Disabled","Izslēgts");
            state();
            toggle.Click += delegate { toggle.Checked=!toggle.Checked; state(); change(toggle.Checked); };
        }
        private WorksheetPicker Pick(Control page, int x, int y, int w, string items, int index, Action<int> change)
        {
            var field = Place(page, new WorksheetPicker(), x, y, w);
            field.SetMetrics(scale, Font); field.SetChoices(items.Split('|'),index);
            field.SelectedIndexChanged += delegate { change(field.SelectedIndex); };
            return field;
        }
        private HoverButton ButtonAt(Control page, string text, int x, int y, int w, Action click)
        {
            var b = Place(page, new HoverButton { Compact = true, UiScale = scale, Text = text }, x,y,w,38);
            b.Click += delegate
            {
                try { click(); }
                catch (Exception ex) { AppNotice.Show(this, ex.Message, Text, MessageBoxIcon.Warning); }
            };
            return b;
        }
        protected override void Dispose(bool disposing)
        { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }
}
