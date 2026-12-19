using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace DesktopHover
{
    internal sealed class WorkspaceWindow : Form
    {
        private readonly AppSettings draft;
        private readonly Func<AppSettings> pendingSettings;
        private readonly bool lv;
        private readonly System.Collections.Generic.List<Panel> pages = new System.Collections.Generic.List<Panel>();
        private readonly System.Collections.Generic.List<HoverButton> tabs = new System.Collections.Generic.List<HoverButton>();
        private readonly HoverField sample;
        private readonly Font bodyFont, captionFont, controlFont, hintFont;
        private readonly Timer timer = new Timer { Interval = 24 };
        private readonly ListBox rules = new ListBox();
        private int frame;
        private readonly float scale;
        private string T(string en, string lat) { return lv ? lat : en; }
        private int D(int n) { return (int)Math.Round(n * scale); }

        internal WorkspaceWindow(AppSettings source, float scale, Func<AppSettings,bool> apply, Func<AppSettings> current = null)
        {
            this.scale = scale;
            draft = source.Clone();
            pendingSettings = () => current == null ? draft.Clone() : draft.MergeWorkspace(source, current());
            lv = L10n.Culture(source.Language).TwoLetterISOLanguageName == "lv";
            Text = "Desktop Hover   ·   " + L10n.Text(source.Language, "workspace");
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            KeyPreview = true; DoubleBuffered = true;
            ClientSize = new Size(D(668), D(604));
            captionFont = new Font("Segoe UI", 18 * scale, FontStyle.Bold, GraphicsUnit.Pixel);
            controlFont = new Font("Segoe UI", 14, GraphicsUnit.Pixel);
            hintFont = new Font("Segoe UI", 12 * scale, GraphicsUnit.Pixel);
            Font = bodyFont = new Font("Segoe UI", 14 * scale, GraphicsUnit.Pixel);
            BackColor = Brand.Background; ForeColor = Brand.Text;
            var footer = new Panel { Dock = DockStyle.Bottom, Height = D(62), TabIndex = 100 };
            WindowBackdrop.Apply(this, source.Theme);
            footer.Paint += delegate(object sender, PaintEventArgs e)
            {
                WindowBackdrop.Clear(e.Graphics, footer);
                using (var line = new Pen(Brand.Border)) e.Graphics.DrawLine(line, D(20), 0, Width - D(20), 0);
            };
            Controls.Add(footer);
            var heading = Place(this,new Label { Text=Text, Font = captionFont, UseMnemonic = false,
                TextAlign=ContentAlignment.MiddleLeft },24,10,530,38);
            heading.BackColor = Brand.Background;
            heading.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                { ReleaseCapture(); SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero); }
            };
            var close = Place(this, new WindowCaptionButton(2) { UiScale = scale, AccessibleName = T("Close", "Aizvērt") }, 608, 10, 38, 32);
            close.Click += delegate { Close(); };
            var save = ButtonAt(footer, T("Apply", "Saglabāt"), 484, 12, 164, delegate
            {
                var pending = pendingSettings();
                pending.Validate();
                if (apply(pending)) DialogResult = DialogResult.OK;
            });
            save.Name = "workspace-apply";
            save.Selected = true;
            CancelButton = ButtonAt(footer, T("Cancel", "Atcelt"), 302, 12, 164, Close);
            ButtonAt(footer, T("Identify monitors", "Atpazīt monitorus"), 20, 12, 218, DisplayNames.Identify);
            var general = Page(T("General", "Vispārīgi"));
            var folders = Toggle(general, T("Folder previews", "Mapju priekšskatījumi"),
                T("Show thumbnails and item counts when you hover over a folder.", "Novietojot kursoru uz mapes, rādīt sīktēlus un vienumu skaitu."),
                12, draft.FolderPreview, b => draft.FolderPreview = b);
            folders.Name = "type_folders";
            Toggle(general, "Quick Look",
                T("Press Space to open or close a preview of the selected file.", "Ar atstarpes taustiņu atvērt vai aizvērt atlasītā faila priekšskatījumu."),
                66, draft.QuickLook, b => draft.QuickLook = b);
            Toggle(general, T("Restore pinned windows on startup", "Startējot atjaunot piespraustos logus"),
                T("Save file paths and window positions on this computer.", "Saglabāt failu ceļus un logu novietojumu šajā datorā."),
                120, draft.RestorePins, b => draft.RestorePins = b);
            Toggle(general, T("Pause in full screen", "Pauzēt pilnekrāna režīmā"),
                T("Pause hover previews while a full-screen app is active.", "Apturēt priekšskatījumus, kamēr aktīva pilnekrāna lietotne."),
                174, draft.PauseFullscreen, b => draft.PauseFullscreen = b);
            var appLabel = LabelAt(general, T("Pause in these apps", "Pauzēt šajās lietotnēs"), 24, 232, 578);
            var apps = Place(general, new HoverField(scale), 24, 268, 578, 38).AddEditor(appLabel.Text);
            apps.Name = "pause-apps";
            apps.MaxLength = 1024;
            apps.Text = draft.PauseApps;
            apps.TextChanged += delegate { draft.PauseApps = apps.Text.Trim(); };
            Hint(general, T("Separate app names with commas, e.g. game.exe, obs64.exe", "Lietotņu nosaukumus atdali ar komatu, piemēram, game.exe, obs64.exe"), 24, 308, 578);
            LabelAt(general, T("Preview position", "Priekšskatījuma novietojums"), 24, 354, 270);
            Pick(general, 298, 354, 304, T("Auto|Above|Below|Left|Right", "Automātiski|Augšā|Apakšā|Pa kreisi|Pa labi"), draft.Placement, i => draft.Placement = i);
            var motion = Page(T("Motion", "Animācijas"));
            Hint(motion, T("Transition", "Pāreja"), 24, 14, 160);
            Hint(motion, T("Style", "Veids"), 219, 14, 140);
            Hint(motion, T("Duration (ms)", "Ilgums (ms)"), 450, 14, 152);
            Transition(motion, T("Open", "Atvērt"), 54, draft.OpenMs, draft.OpenStyle, n => draft.OpenMs = n, i => draft.OpenStyle = i);
            Transition(motion, T("Close", "Aizvērt"), 104, draft.CloseMs, draft.CloseStyle, n => draft.CloseMs = n, i => draft.CloseStyle = i);
            Transition(motion, T("Switch file", "Mainīt failu"), 154, draft.SwitchMs, draft.SwitchStyle, n => draft.SwitchMs = n, i => draft.SwitchStyle = i);
            sample = Place(motion, new HoverField(scale), 24, 216, 578, 186);
            sample.Paint += delegate(object sender, PaintEventArgs e)
            {
                int i = frame / 1200 % 3, ms = new[] { draft.OpenMs, draft.SwitchMs, draft.CloseMs }[i];
                int style = new[] { draft.OpenStyle, draft.SwitchStyle, draft.CloseStyle }[i];
                double t = style == 2 || !draft.AnimationsEnabled ? 1 : Math.Min(1, (frame % 1200) / (double)Math.Max(1, ms));
                if (i == 2) t = 1 - t;
                if (t <= 0) return;
                int distance = D((int)(24 * (1 - t)));
                e.Graphics.TranslateTransform(style == 1 ? distance : 0, style == 0 ? distance : 0);
                PaintSample(e.Graphics, new Rectangle(D(113), D(28), D(352), D(130)), draft.RoundedCorners ? D(draft.CornerRadius) : 0, draft.Transparency);
            };
            timer.Tick += delegate { frame += 24; sample.Invalidate(); };

            BuildRules(Page(T("Folder rules", "Mapju noteikumi")));
            BuildProfiles(Page(T("Profiles", "Profili")), apply);
            var diagnostics = Page(T("Diagnostics", "Diagnostika"));
            var reportTitle = LabelAt(diagnostics, T("System report", "Sistēmas pārskats"), 24, 8, 578);
            var report = Place(diagnostics, new HoverField(scale), 24, 50, 578, 252).AddEditor(reportTitle.Text, true);
            report.Text = Summary();
            Hint(diagnostics, T("The report does not include file paths.", "Pārskatā netiek iekļauti failu ceļi."), 24, 306, 578);
            ButtonAt(diagnostics, T("Check a file", "Pārbaudīt failu"), 24, 354, 280, delegate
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
            ButtonAt(diagnostics, T("Copy report", "Kopēt pārskatu"), 322, 354, 280, delegate { try { Clipboard.SetText(report.Text); } catch { } });
            SelectSection(0);
            Shown += delegate
            {
                var screen = Screen.FromControl(Owner ?? this).WorkingArea;
                Height = Math.Min(Height, screen.Height - D(16));
                foreach (var page in pages) page.Height = Math.Max(1, footer.Top - page.Top - D(6));
                using (var shape = Brand.RoundRect(new RectangleF(0, 0, Width, Height), D(14))) Region = new Region(shape);
                Location = new Point(Math.Max(screen.Left, Math.Min(screen.Right-Width,Left)),
                    Math.Max(screen.Top, Math.Min(screen.Bottom-Height,Top)));
            };
        }

        private string Summary()
        {
            return "Desktop Hover " + AppInfo.Version + "    ·    " + draft.Language + "    ·    " + draft.Theme +
                "\r\n" + T("OS version reported by .NET", "OS versija pēc .NET datiem") + "    " + Environment.OSVersion.Version + "\r\n\r\n" +
                String.Join("\r\n", Screen.AllScreens.Select(s => DisplayNames.Name(s) + "    ·    " + s.Bounds.Width + " × " + s.Bounds.Height)) +
                "\r\n\r\n" + T("Hover delay", "Aizkave") + "    " + draft.DelayMs + " ms" +
                "\r\n" + T("Hold key", "Taustiņš") + "    " + (draft.HoldKey == Keys.None ? T("Automatic", "Automātiski") : draft.HoldKey.ToString()) +
                "\r\n" + T("Excluded folders", "Izslēgtās mapes") + "    " + draft.ExcludedFolders.Length;
        }

        internal static void PaintSample(Graphics g, Rectangle box, int radius, int transparency)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float unit = box.Height / 130f;
            double opacity = 1 - transparency / 100.0;
            SettingsWindow.FillRound(g, box, radius, UiMotion.Blend(Brand.Background, Brand.SelectedSurface, opacity));
            int inset = (int)Math.Round(8 * unit);
            box.Inflate(-inset, -inset);
            var image = new Rectangle(box.Left, box.Top, box.Width, box.Height * 2 / 3);
            using (var clip = Brand.RoundRect(image, Math.Max(0, radius - inset / 2)))
            using (var sky = new LinearGradientBrush(image, UiMotion.Blend(Brand.Background, Brand.Accent, opacity),
                UiMotion.Blend(Brand.Background, Color.FromArgb(255, 195, 139), opacity), 85f))
            {
                g.SetClip(clip, CombineMode.Intersect);
                g.FillRectangle(sky, image);
                g.TranslateTransform(image.Left, image.Top);
                g.ScaleTransform(image.Width / 340f, image.Height / 80f);
                using (var sun = new SolidBrush(UiMotion.Blend(Brand.Background, Color.Ivory, opacity)))
                    g.FillEllipse(sun, 231, 15, 34, 34);
                using (var ridge = new SolidBrush(UiMotion.Blend(Brand.Background, Color.FromArgb(114, 75, 141), opacity)))
                    g.FillPolygon(ridge, new[] { new Point(0, 40), new Point(60, 25), new Point(156, 63), new Point(209, 39),
                        new Point(247, 52), new Point(319, 26), new Point(340, 35), new Point(340, 80), new Point(0, 80) });
                using (var hill = new SolidBrush(UiMotion.Blend(Brand.Background, Color.FromArgb(46, 37, 79), opacity)))
                    g.FillPolygon(hill, new[] { new Point(0, 36), new Point(132, 61), new Point(172, 51), new Point(229, 68),
                        new Point(340, 40), new Point(340, 80), new Point(0, 80) });
            }
            g.Restore(state);
            using (var font = new Font("Segoe UI", 13 * unit, GraphicsUnit.Pixel))
                UiDrawing.Text(g, "Desktop Hover", font, new Rectangle(box.Left, image.Bottom, box.Width, box.Height - image.Height),
                    Brand.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        }

        private void BuildProfiles(Panel page, Func<AppSettings,bool> apply)
        {
            string root = Path.Combine(Path.GetDirectoryName(AppSettings.DefaultPath), "Profiles");
            Hint(page, T("Save your current settings or load a profile saved on this computer.",
                "Saglabā pašreizējos iestatījumus vai ielādē šajā datorā saglabātu profilu."), 24, 10, 578);
            int y = 50;
            var names = new[] { "Work", "Editing", "Gaming", "Presentation" };
            var titles = lv ? new[] { "Darbs", "Rediģēšana", "Spēles", "Prezentācija" } : names;
            for (int i = 0; i < names.Length; i++)
            {
                string name = titles[i];
                string path = Path.Combine(root, names[i] + ".ini");
                var row = Place(page, new HoverField(scale), 24, y, 578, 76);
                LabelAt(row, name, 16, 8, 205).BackColor = Brand.Surface;
                var status = Hint(row, "", 16, 38, 205);
                status.BackColor = Brand.Surface;
                var load = ButtonAt(row, T("Load", "Ielādēt"), 430, 19, 132, delegate
                {
                    if (apply(AppSettings.Import(path, pendingSettings().StartWithWindows))) DialogResult = DialogResult.OK;
                });
                load.AccessibleName += " · " + name;
                Action refresh = delegate
                {
                    load.Enabled = File.Exists(path);
                    status.Text = load.Enabled ? T("Saved", "Saglabāts") : T("Empty", "Tukšs");
                    status.ForeColor = load.Enabled ? Brand.Accent : Brand.Muted;
                };
                refresh();
                var save = ButtonAt(row, T("Save profile", "Saglabāt profilu"), 238, 19, 180, delegate
                {
                    if (File.Exists(path) && MessageBox.Show(this, T("Replace profile?", "Aizstāt profilu?"), name,
                        MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    pendingSettings().Save(path);
                    refresh();
                });
                save.AccessibleName += " · " + name;
                save.TabIndex = 0;
                load.TabIndex = 1;
                y += 88;
            }
        }

        private void BuildRules(Panel page)
        {
            var listFrame = Place(page, new HoverField(scale), 24, 16, 578, 200);
            var empty = LabelAt(listFrame, T("No folder rules yet", "Vēl nav mapju noteikumu"), 12, 68, 554);
            var help = Hint(listFrame, T("Set the options below, then choose a folder.", "Norādi iestatījumus un izvēlies mapi."), 12, 100, 554);
            empty.Name = "no-rules";
            empty.TextAlign = help.TextAlign = ContentAlignment.MiddleCenter;
            empty.BackColor = help.BackColor = Brand.Surface;
            rules.Name = "folder-rules";
            rules.AccessibleName = T("Folder rules", "Mapju noteikumi");
            rules.IntegralHeight = false;
            rules.BorderStyle = BorderStyle.None;
            rules.DrawMode = DrawMode.OwnerDrawFixed;
            rules.ItemHeight = D(46);
            rules.DrawItem += DrawRule;
            UiDrawing.BindNativeTheme(rules);
            Place(listFrame, rules, 8, 8, 562, 184);
            var width = Hint(page, T("Width (px)", "Platums (px)"), 24, 232, 132);
            var delay = Hint(page, T("Delay (ms)", "Aizkave (ms)"), 172, 232, 132);
            var volume = Hint(page, T("Volume (%)", "Skaļums (%)"), 320, 232, 132);
            Hint(page, T("Hold key", "Taustiņš"), 468, 232, 134);
            var w = Number(page, width.Text, 24, 262, 320, 1600, draft.MaxWidth);
            var d = Number(page, delay.Text, 172, 262, 0, 2000, draft.DelayMs);
            var v = Number(page, volume.Text, 320, 262, 0, 100, draft.VolumePercent);
            var key = Pick(page, 468, 262, 134, "Auto|Shift|Ctrl|Alt", 0, i => { });
            var guide = Hint(page, "", 24, 305, 578);
            Action showList = delegate
            {
                bool hasRules = rules.Items.Count > 0;
                empty.Visible = help.Visible = !hasRules;
                rules.Visible = hasRules;
                guide.Text = hasRules ? T("Select a folder, edit its settings and click Update rule.",
                    "Izvēlies mapi, maini iestatījumus un spied “Atjaunināt”.") :
                    T("Subfolders inherit these settings unless they have their own rule.",
                    "Šie iestatījumi attiecas arī uz apakšmapēm, kurām nav sava noteikuma.");
            };
            Action<string> saveRule = path =>
            {
                var rule = new FolderRule(path, w.Value, d.Value, v.Value, PreviewRuleChoices.Modifiers[key.SelectedIndex]);
                int index = draft.Rules.FindIndex(r => String.Equals(r.Path, rule.Path, StringComparison.OrdinalIgnoreCase));
                if (index < 0)
                {
                    draft.Rules.Add(rule);
                    index = rules.Items.Add(rule);
                }
                else
                {
                    draft.Rules[index] = rule;
                    rules.Items[index] = rule;
                }
                showList();
                rules.SelectedIndex = index;
                rules.Invalidate();
            };
            ButtonAt(page, T("Add folder", "Pievienot mapi"), 24, 344, 186, delegate
            {
                using (var dialog = new FolderBrowserDialog { ShowNewFolderButton = false })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    if (dialog.SelectedPath.StartsWith(@"\\") || new DriveInfo(Path.GetPathRoot(dialog.SelectedPath)).DriveType == DriveType.Network)
                    {
                        AppNotice.Show(this, T("Choose a folder on a local drive.",
                            "Izvēlies mapi lokālajā diskā."), Text, MessageBoxIcon.Information);
                        return;
                    }
                    saveRule(dialog.SelectedPath);
                }
            });
            var update = ButtonAt(page, T("Update rule", "Atjaunināt"), 220, 344, 186, delegate
            {
                if (rules.SelectedIndex >= 0) saveRule(draft.Rules[rules.SelectedIndex].Path);
            });
            var remove = ButtonAt(page, T("Remove", "Noņemt"), 416, 344, 186, delegate
            {
                if (rules.SelectedIndex < 0) return;
                draft.Rules.RemoveAt(rules.SelectedIndex);
                rules.Items.RemoveAt(rules.SelectedIndex);
                showList();
            });
            rules.SelectedIndexChanged += delegate
            {
                var selected = rules.SelectedItem as FolderRule;
                update.Enabled = remove.Enabled = selected != null;
                if (selected == null) return;
                w.Value = selected.Width;
                d.Value = selected.Delay;
                v.Value = selected.Volume;
                key.SelectedIndex = Array.IndexOf(PreviewRuleChoices.Modifiers, selected.Key);
            };
            update.Name = "update-rule";
            remove.Name = "remove-rule";
            update.Enabled = remove.Enabled = false;
            rules.Items.AddRange(draft.Rules.ToArray());
            showList();
        }

        private void DrawRule(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= rules.Items.Count) return;
            var rule = (FolderRule)rules.Items[e.Index];
            bool selected = (e.State & DrawItemState.Selected) != 0;
            var mode = e.Graphics.CompositingMode;
            e.Graphics.CompositingMode = CompositingMode.SourceCopy;
            using (var brush = new SolidBrush(WindowBackdrop.IsActive(rules) ? Color.FromArgb(0,0,0,0) : Brand.Surface))
                e.Graphics.FillRectangle(brush, e.Bounds);
            e.Graphics.CompositingMode = mode;
            if (selected) SettingsWindow.FillRound(e.Graphics, e.Bounds, D(6), Brand.SelectedSurface);
            var bounds = Rectangle.Inflate(e.Bounds, -D(10), 0);
            bounds.Height /= 2;
            TextRenderer.DrawText(e.Graphics, rule.Path, Font, bounds, selected ? Brand.Accent : Brand.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix);
            bounds.Y += bounds.Height;
            string detail = rule.Width + " px    ·    " + rule.Delay + " ms    ·    " + rule.Volume + "%    ·    " +
                (rule.Key == Keys.None ? "Auto" : rule.Key == Keys.Control ? "Ctrl" : rule.Key.ToString());
            TextRenderer.DrawText(e.Graphics, detail, hintFont, bounds, Brand.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private void Transition(Control page, string text, int y, int ms, int style, Action<int> duration, Action<int> change)
        {
            LabelAt(page, text, 24, y, 190);
            Pick(page, 219, y, 206, T("Vertical|Horizontal|Off", "Vertikāla|Horizontāla|Izslēgta"), style, change);
            var field = Number(page, text + " (ms)", 450, y, 0, 800, ms);
            field.Width = D(152);
            field.ValueChanged += duration;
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
            tabs.Add(ButtonAt(this,name,20+127*index,58,120,()=>SelectSection(index)));
            var page = Place(this,new Panel { AutoScroll=true, Name="workspace-page-" + index },21,108,626,428);
            UiDrawing.BindNativeTheme(page);
            page.BackColor=Brand.Background;
            pages.Add(page); return page;
        }
        private C Place<C>(Control page, C c, int x, int y, int w, int h = 34) where C : Control
        {
            c.SetBounds(D(x),D(y),D(w),D(h)); c.BackColor = Brand.Surface; c.ForeColor = Brand.Text;
            page.Controls.Add(c); return c;
        }
        private HoverNumberBox Number(Control page, string label, int x, int y, int min, int max, int value)
        { return Place(page, new HoverNumberBox(scale, label, min, max, value), x, y, 132); }

        private Label LabelAt(Control page, string text, int x, int y, int width)
        {
            var label = Place(page, new Label { Text = text, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft }, x, y, width);
            label.BackColor = Brand.Background;
            return label;
        }

        private Label Hint(Control page, string text, int x, int y, int width)
        {
            var hint = LabelAt(page, text, x, y, width);
            hint.Height = D(24);
            hint.Font = hintFont;
            hint.ForeColor = Brand.Muted;
            return hint;
        }

        private HoverToggle Toggle(Control page, string text, string detail, int y, bool value, Action<bool> change)
        {
            var toggle = Place(page, new HoverToggle { Text = text, Checked = value, Detail = detail, UiScale = scale,
                Font = controlFont, AccessibleName = text, AccessibleDescription = detail }, 24, y, 578, 43);
            toggle.Click += delegate { toggle.Checked = !toggle.Checked; change(toggle.Checked); };
            return toggle;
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
            var b = Place(page, new HoverButton { Compact = true, UiScale = scale, Font = controlFont, Text = text, AccessibleName = text }, x,y,w,38);
            b.Click += delegate
            {
                try { click(); }
                catch (Exception ex) { AppNotice.Show(this, ex.Message, Text, MessageBoxIcon.Warning); }
            };
            return b;
        }
        protected override void OnPaintBackground(PaintEventArgs e) { WindowBackdrop.Clear(e.Graphics, this); }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
            if (disposing)
            {
                captionFont.Dispose();
                controlFont.Dispose();
                hintFont.Dispose();
                bodyFont.Dispose();
            }
        }
    }
}
