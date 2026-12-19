using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DesktopHover
{
    internal sealed class PersonalizationWindow : Form
    {
        private readonly float scale;
        private readonly Font body, heading, controlFont;
        private readonly Label title;
        private readonly WindowCaptionButton close;
        private readonly HoverButton[] tabs = new HoverButton[4];
        private readonly Panel[] pages = new Panel[4];
        private readonly Func<AppSettings, bool> apply;
        private readonly ReleaseChecker releases;
        private AppSettings settings;
        private bool syncing;
        private const int WidthUnits = 580;
        private readonly string[] tabKeys = { "appearance", "tab_formats", "app_options", "guide" };

        internal PersonalizationWindow(AppSettings initial, float scale, ReleaseChecker releases, Func<AppSettings, bool> apply)
        {
            this.scale = scale;
            this.apply = apply;
            this.releases = releases;
            settings = initial.Clone();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false; KeyPreview = true; DoubleBuffered = true;
            controlFont = new Font("Segoe UI", 14, GraphicsUnit.Pixel);
            body = new Font("Segoe UI", 14 * scale, GraphicsUnit.Pixel);
            heading = new Font("Segoe UI", 18 * scale, FontStyle.Bold, GraphicsUnit.Pixel);
            Font = body;
            title = Caption(this, 24, 10, 348, 36, true);
            title.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                { ReleaseCapture(); SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); }
            };
            close = new WindowCaptionButton(2) { UiScale = scale };
            Place(this, close, 568, 10, 38, 32);
            close.Click += delegate { Close(); };
            for (int i = 0; i < tabs.Length; i++)
            {
                int page = i;
                tabs[i] = ButtonFor(this, tabKeys[i], 24 + i * 147, 56, 139, () => SelectPage(page));
                pages[i] = new Panel { AutoScroll = true, Visible = false, Name = tabKeys[i] + "-page" };
                UiDrawing.BindNativeTheme(pages[i]);
                Controls.Add(pages[i]);
            }
            BuildAppearance(pages[0]);
            BuildFormats(pages[1]);
            BuildApp(pages[2]);
            BuildGuide(pages[3]);
            workspace = ButtonFor(this, "workspace", 24, 496, WidthUnits, delegate
            {
                var area = Screen.FromControl(this).WorkingArea;
                using (var window = new WorkspaceWindow(settings, Math.Min(scale, area.Width / 684f), apply, () => settings))
                    window.ShowDialog(this);
            });
            workspace.Navigation = true;
            if (releases != null) releases.Changed += SyncRelease;
            UpdateSettings(initial);
        }

        private string T(string key) { return L10n.Text(settings.Language, key); }
        private int Px(int units) { return (int)Math.Round(units * scale); }
        private void Place(Control parent, Control child, int x, int y, int width, int height)
        {
            child.SetBounds(Px(x), Px(y), Px(width), Px(height));
            parent.Controls.Add(child);
        }

        private Label Caption(Control parent, int x, int y, int width, int height, bool bold = false)
        {
            var label = new Label { AutoEllipsis = true, Font = bold ? heading : body,
                UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
            Place(parent, label, x, y, width, height);
            return label;
        }

        private HoverButton ButtonFor(Control parent, string name, int x, int y, int width, Action action)
        {
            var button = new HoverButton { Name = name, Compact = true, UiScale = scale, Font = controlFont };
            Place(parent, button, x, y, width, 36);
            button.Click += delegate { action(); };
            return button;
        }

        private HoverToggle Toggle(Panel page, string key, int top, Action<AppSettings> edit)
        {
            var toggle = new HoverToggle { Name = key, UiScale = scale, Font = controlFont };
            Place(page, toggle, 0, top, WidthUnits, 44);
            toggle.Click += delegate { Change(edit); };
            return toggle;
        }

        private void Change(Action<AppSettings> edit)
        {
            if (syncing) return;
            AppSettings next = settings.Clone();
            edit(next);
            apply(next);
        }

        private HoverButton accent, reset, workspace, formatSwitch, remind, skip;
        private Panel live;
        private bool Latvian { get { return L10n.Culture(settings.Language).TwoLetterISOLanguageName == "lv"; } }
        private HoverToggle windows, rounded;
        private Label accentTitle, transparencyLabel, radiusLabel, mediaHint;
        private HoverSlider transparency, radius;
        private readonly Panel swatch = new Panel();

        private void BuildAppearance(Panel page)
        {
            live = new Panel();
            Place(page, live, 0, 366, 570, 144);
            live.Paint += delegate(object sender, PaintEventArgs e)
            {
                WorkspaceWindow.PaintSample(e.Graphics, new Rectangle(Px(95), Px(6), Px(380), Px(128)),
                    settings.RoundedCorners ? Px(radius.Value) : 0, transparency.Value);
            };
            accentTitle = Caption(page, 0, 4, 192, 36);
            Place(page, swatch, 196, 10, 24, 24);
            accent = ButtonFor(page, "accent", 230, 4, 170, ChooseAccent);
            reset = ButtonFor(page, "reset-accent", 410, 4, 170, delegate
            {
                Change(s => { s.UseWindowsAccent = false; s.AccentHex = ""; });
            });
            windows = Toggle(page, "use_windows_accent", 54, s => s.UseWindowsAccent = !s.UseWindowsAccent);
            rounded = Toggle(page, "rounded_corners", 114, s => s.RoundedCorners = !s.RoundedCorners);
            radiusLabel = Caption(page, 0, 172, WidthUnits, 24);
            radius = new HoverSlider { Name = "radius", Minimum = 4, Maximum = 32, Step = 1, UiScale = scale };
            Place(page, radius, 0, 198, WidthUnits, 30);
            transparencyLabel = Caption(page, 0, 244, WidthUnits, 24);
            transparency = new HoverSlider { Name = "transparency", Minimum = 0, Maximum = 60, Step = 1, UiScale = scale };
            Place(page, transparency, 0, 270, WidthUnits, 30);
            mediaHint = Caption(page, 0, 310, WidthUnits, 48);
            foreach (HoverSlider slider in new[] { radius, transparency })
            {
                slider.ValueChanged += delegate { if (!syncing) { SliderLabels(); if (!slider.Capture) CommitSliders(); } };
                slider.MouseCaptureChanged += delegate { if (!slider.Capture && !Disposing && !IsDisposed) CommitSliders(); };
            }
        }

        private void CommitSliders()
        {
            if (radius.Value == settings.CornerRadius && transparency.Value == settings.Transparency) return;
            Change(s => { s.CornerRadius = radius.Value; s.Transparency = transparency.Value; });
        }

        private void ChooseAccent()
        {
            using (var dialog = new ColorDialog { Color = Brand.AccentFill, FullOpen = true, AnyColor = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                Change(s => { s.AccentHex = (dialog.Color.ToArgb() & 0xFFFFFF).ToString("X6"); s.UseWindowsAccent = false; });
            }
        }

        private void SliderLabels()
        {
            live.Invalidate();
            radiusLabel.Text = radius.AccessibleName = T("radius") + "   ·   " + radius.Value + " px";
            transparencyLabel.Text = transparency.AccessibleName = T("transparency") + "   ·   " + transparency.Value + "%";
        }

        private void SetToggle(HoverToggle toggle, bool value, string detail)
        {
            toggle.Text = toggle.AccessibleName = T(toggle.Name);
            toggle.Detail = toggle.AccessibleDescription = detail;
            toggle.DefaultActionText = T("toggle"); toggle.Checked = value;
        }

        private void SyncAppearance()
        {
            accentTitle.Text = T("accent");
            swatch.BackColor = Brand.AccentFill;
            accent.Text = accent.AccessibleName = "#" + (Brand.AccentFill.ToArgb() & 0xFFFFFF).ToString("X6") + "   …";
            reset.Text = reset.AccessibleName = T("reset");
            SetToggle(windows, settings.UseWindowsAccent, T("accent") + "   ·   Windows");
            SetToggle(rounded, settings.RoundedCorners, T("corners_detail"));
            radius.Enabled = settings.RoundedCorners;
            radius.Value = settings.CornerRadius;
            transparency.Value = settings.Transparency;
            SliderLabels();
            radiusLabel.ForeColor = radius.Enabled ? Brand.Text : Brand.Muted;
            mediaHint.ForeColor = Brand.Muted;
            mediaHint.Text = T("transparency_hint");
        }

        private HoverSearchBox search;
        private ListBox formats;
        private Label searchTitle, chosen;
        private HoverButton resetFormat;
        private readonly WorksheetPicker[] fields = new WorksheetPicker[4];
        private readonly Label[] labels = new Label[4];
        private readonly string[] fieldKeys = { "image_size", "delay", "volume", "autoplay" };
        private static readonly int[] Widths = { 320, 480, 720, 900, 1080, 1440, 1600 };
        private static readonly int[] Delays = { 0, 150, 250, 450, 750, 1000, 1500, 2000 };
        private static readonly int[] Volumes = { 0, 10, 20, 25, 30, 40, 50, 60, 70, 75, 80, 90, 100 };

        private void BuildFormats(Panel page)
        {
            searchTitle = Caption(page, 0, 0, 196, 32);
            search = new HoverSearchBox(scale);
            Place(page, search, 0, 36, 193, 38);
            formats = new ListBox { Name = "formats", IntegralHeight = false, BorderStyle = BorderStyle.None,
                Font = body, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = Px(30) };
            Place(page, formats, 0, 84, 193, 270);
            UiDrawing.BindNativeTheme(formats);
            formats.DrawItem += DrawFormat;
            chosen = Caption(page, 220, 0, 140, 32, true);
            formatSwitch = ButtonFor(page, "format-enabled", 380, 0, 200, delegate
            {
                string ext = formats.SelectedItem as string;
                if (ext != null) Change(s => { bool disabled = s.IsExtensionDisabled(ext) || !s.Allows(MediaFiles.Kind(ext));
                    s.SetExtensionDisabled(ext, !disabled); if (disabled) s.SetAllowed(MediaFiles.Kind(ext), true); });
            });
            for (int i = 0; i < fields.Length; i++)
            {
                labels[i] = Caption(page, 220, 36 + i * 66, 360, 24);
                var field = fields[i] = new WorksheetPicker { Name = "format-" + fieldKeys[i] };
                field.SetMetrics(scale, body);
                Place(page, field, 220, 62 + i * 66, 360, 32);
                field.SelectedIndexChanged += delegate { SaveFormat(); };
            }
            resetFormat = ButtonFor(page, "reset-format", 220, 318, 360,
                () => Change(s => s.SetFormat((string)formats.SelectedItem, new FormatOptions())));
            search.Editor.TextChanged += delegate { FilterFormats(); };
            formats.SelectedIndexChanged += delegate { if (!syncing) SyncFormat(); };
            FilterFormats();
        }

        private void FilterFormats()
        {
            string query = search.Editor.Text.Trim();
            string selected = formats.SelectedItem as string;
            formats.BeginUpdate();
            formats.Items.Clear();
            foreach (var ext in PreviewFormats.Extensions)
                if (ext.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) formats.Items.Add(ext);
            if (selected != null && formats.Items.Contains(selected)) formats.SelectedItem = selected;
            else if (formats.Items.Count != 0) formats.SelectedIndex = 0;
            formats.EndUpdate();
            SyncFormat();
        }

        private void DrawFormat(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= formats.Items.Count) return;
            string ext = (string)formats.Items[e.Index];
            bool current = (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(current ? Brand.SelectedSurface : Brand.Surface))
                e.Graphics.FillRectangle(brush, e.Bounds);
            var rect = Rectangle.Inflate(e.Bounds, -Px(10), 0);
            TextRenderer.DrawText(e.Graphics, ext, body, rect, current ? Brand.Accent : Brand.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            if (!settings.OptionsFor(ext).Inherits)
                using (var mark = new SolidBrush(Brand.AccentFill))
                    e.Graphics.FillEllipse(mark, rect.Right - Px(10), rect.Top + Px(12), Px(6), Px(6));
        }

        private readonly int?[] customValues = new int?[3];

        private void FillChoices(int index, int[] choices, string suffix, int? value)
        {
            int selected = value.HasValue ? Array.IndexOf(choices, value.Value) + 1 : 0;
            bool custom = value.HasValue && selected == 0;
            customValues[index] = custom ? value : null;
            string[] items = new string[choices.Length + (custom ? 2 : 1)];
            if (custom) { selected = items.Length - 1; items[selected] = value.Value + suffix; }
            items[0] = T("inherit");
            for (int i = 0; i < choices.Length; i++) items[i + 1] = choices[i] + suffix;
            fields[index].SetChoices(items, selected);
        }

        private void SyncFormat()
        {
            string ext = formats.SelectedItem as string;
            var options = settings.OptionsFor(ext);
            chosen.Text = ext ?? T("no_files_found");
            chosen.ForeColor = Brand.Accent;
            formatSwitch.Enabled = ext != null;
            formatSwitch.Selected = ext != null && !settings.IsExtensionDisabled(ext) && settings.Allows(MediaFiles.Kind(ext));
            formatSwitch.Text = (Latvian ? "Priekšskatījums   " : "Preview   ") +
                (formatSwitch.Selected ? (Latvian ? "Ieslēgts" : "On") : (Latvian ? "Izslēgts" : "Off"));
            MediaKind kind = MediaFiles.Kind(ext);
            for (int i = 0; i < fields.Length; i++)
            {
                fields[i].Enabled = ext != null && (i < 2 || kind == MediaKind.Audio || kind == MediaKind.Video);
                labels[i].ForeColor = fields[i].Enabled ? Brand.Text : Brand.Muted;
                labels[i].Text = fields[i].AccessibleName = T(fieldKeys[i]);
                fields[i].RefreshTheme();
            }
            FillChoices(0, Widths, " px", options.Width);
            FillChoices(1, Delays, " ms", options.Delay);
            FillChoices(2, Volumes, "%", options.Volume);
            fields[3].SetChoices(new[] { T("inherit"), T("play"), T("paused") },
                options.Autoplay.HasValue ? (options.Autoplay.Value ? 1 : 2) : 0);
            resetFormat.Enabled = !options.Inherits;
            resetFormat.Text = resetFormat.AccessibleName = T("reset");
            formats.Invalidate();
        }

        private int? Choice(WorksheetPicker field, int[] values)
        { return field.SelectedIndex <= 0 ? (int?)null : field.SelectedIndex > values.Length ? customValues[Array.IndexOf(fields, field)] : values[field.SelectedIndex - 1]; }

        private void SaveFormat()
        {
            string ext = formats.SelectedItem as string;
            if (ext == null || syncing) return;
            var options = new FormatOptions { Width = Choice(fields[0], Widths), Delay = Choice(fields[1], Delays),
                Volume = Choice(fields[2], Volumes), Autoplay = fields[3].SelectedIndex == 0 ? (bool?)null : fields[3].SelectedIndex == 1 };
            Change(s => s.SetFormat(ext, options));
        }

        private HoverToggle updates;
        private HoverButton check, releasePage, export, import, updateButton;
        private Label status, backupTitle, backupHint;

        private void BuildApp(Panel page)
        {
            updates = Toggle(page, "auto_updates", 6, s => s.CheckUpdates = !s.CheckUpdates);
            status = Caption(page, 0, 60, WidthUnits, 32);
            updateButton = ButtonFor(page, "update-app", 400, 58, 180, () => releases.UpdateNow());
            updateButton.UpdateAction = true;
            updateButton.Selected = true;
            check = ButtonFor(page, "check-now", 0, 104, 285, () => releases.CheckNow());
            releasePage = ButtonFor(page, "release-page", 295, 104, 285, () => SettingsWindow.OpenReleases(settings.Language));
            remind = ButtonFor(page, "remind", 0, 146, 285, () => releases.Dismiss(false));
            skip = ButtonFor(page, "skip", 295, 146, 285, () => releases.Dismiss(true));
            backupTitle = Caption(page, 0, 182, WidthUnits, 32, true);
            backupHint = Caption(page, 0, 218, WidthUnits, 58);
            export = ButtonFor(page, "export-settings", 0, 290, 285, () => Transfer(false));
            import = ButtonFor(page, "import-settings", 295, 290, 285, () => Transfer(true));
        }

        private void SyncRelease()
        {
            check.Enabled = releases != null && !releases.Busy;
            bool show = releases != null && releases.Available != null;
            remind.Visible = skip.Visible = show;
            remind.Enabled = skip.Enabled = check.Enabled;
            remind.Text = Latvian ? "Atgādināt pēc 4 h" : "Remind me in 4 hours";
            skip.Text = Latvian ? "Izlaist šo versiju" : "Skip this version";
            updateButton.Visible = show;
            status.Width = Px(show ? 390 : WidthUnits);
            if (show)
            {
                updateButton.Enabled = !releases.Busy;
                updateButton.Text = releases.ButtonText(settings.Language);
                updateButton.AccessibleName = T("update_now") + " " + releases.Available;
                updateButton.AccessibleDescription = T("update_restart");
            }
            updates.Detail = updates.AccessibleDescription = T(show ? "update_restart" : "update_hint");
            string state = releases == null || releases.Status == null ? "" : T(releases.Status);
            status.ForeColor = Brand.Accent;
            status.Text = "v" + AppInfo.Version + (state == "" ? "" : "    ·    " + state);
            if (releases != null && releases.Status == "update_ready") status.Text += "   " + releases.Available;
        }

        private void Transfer(bool restore)
        {
            using (FileDialog dialog = restore ? (FileDialog)new OpenFileDialog() : new SaveFileDialog { FileName = "DesktopHover.ini" })
            {
                dialog.Title = restore ? import.Text : export.Text;
                dialog.Filter = "Desktop Hover (*.ini)|*.ini"; dialog.DefaultExt = "ini";
                dialog.RestoreDirectory = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (restore)
                    {
                        var next = AppSettings.Import(dialog.FileName, settings.StartWithWindows);
                        if (MessageBox.Show(this, T("confirm_import"), dialog.Title, MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                        apply(next);
                    }
                    else
                    {
                        if (!String.Equals(Path.GetExtension(dialog.FileName), ".ini", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException();
                        settings.Clone().Save(dialog.FileName);
                    }
                }
                catch (Exception error)
                {
                    AppLog.Write("Transferring preferences", error);
                    AppNotice.Show(this, restore ? T("import_error") : T("save_error"), dialog.Title, MessageBoxIcon.Warning);
                }
            }
        }

        private readonly Label[] guideTitles = new Label[3], guideSteps = new Label[3];
        private HoverButton done;
        private void BuildGuide(Panel page)
        {
            for (int i = 0; i < guideSteps.Length; i++)
            {
                guideTitles[i] = Caption(page, 0, i * 98, WidthUnits, 32, true);
                guideSteps[i] = Caption(page, 0, i * 98 + 32, WidthUnits, 57);
            }
            done = ButtonFor(page, "finish-guide", 0, 314, WidthUnits, Close);
            done.Selected = true;
        }

        internal void UpdateSettings(AppSettings value)
        {
            settings = value.Clone();
            syncing = true;
            try
            {
                WindowBackdrop.Apply(this, settings.Theme);
                Text = AccessibleName = title.Text = "Desktop Hover " + AppInfo.Version + "   ·   " + T("personalize");
                close.AccessibleName = T("close_advanced");
                BackColor = Brand.Background; ForeColor = Brand.Text;
                title.ForeColor = Brand.Text;
                for (int i = 0; i < tabs.Length; i++)
                {
                    tabs[i].Text = tabs[i].AccessibleName = T(tabKeys[i]);
                    pages[i].BackColor = Brand.Background;
                    pages[i].ForeColor = Brand.Text;
                }
                SyncAppearance();
                searchTitle.Text = search.Editor.AccessibleName = T("formats_search");
                search.ClearButton.AccessibleName = T("clear_search");
                search.RefreshTheme();
                formats.AccessibleName = T("tab_formats"); formats.BackColor = Brand.Surface; formats.ForeColor = Brand.Text;
                UiDrawing.RefreshNativeTheme(formats);
                SyncFormat();
                SetToggle(updates, settings.CheckUpdates, T("update_hint"));
                check.Text = check.AccessibleName = T("check_now");
                workspace.Text = workspace.AccessibleName = T("workspace");
                workspace.Detail = workspace.AccessibleDescription = T("workspace_hint");
                releasePage.Text = releasePage.AccessibleName = Latvian ? "Skatīt izmaiņas  ↗" : "View changelog  ↗";
                SyncRelease();
                backupTitle.Text = T("settings") + "   ·   INI";
                backupHint.Text = T("backup_hint");
                backupHint.ForeColor = Brand.Muted;
                export.Text = export.AccessibleName = T("export_settings");
                import.Text = import.AccessibleName = T("import_settings");
                guideTitles[0].Text = "01    " + T("surfaces");
                guideTitles[1].Text = "02    " + Shortcut.Format(settings.PinShortcut) + "     ·     Esc";
                guideTitles[2].Text = "03    " + T("settings") + "     ·     " + Shortcut.Format(settings.ToggleShortcut);
                for (int i = 0; i < guideSteps.Length; i++)
                {
                    guideTitles[i].ForeColor = Brand.Accent;
                    guideSteps[i].Text = T("guide_" + (i + 1));
                }
                done.Text = done.AccessibleName = T("settings");
                Invalidate(true);
            }
            finally { syncing = false; }
        }

        internal void ShowFor(Form owner, int page)
        {
            Rectangle work = Screen.FromControl(owner).WorkingArea;
            ClientSize = new Size(Math.Min(Px(628) + SystemInformation.VerticalScrollBarWidth, work.Width - Px(16)),
                Math.Min(Px(568), work.Height - Px(16)));
            Location = new Point(Math.Max(work.Left, Math.Min(work.Right - Width, owner.Left + (owner.Width - Width) / 2)),
                Math.Max(work.Top, Math.Min(work.Bottom - Height, owner.Top + (owner.Height - Height) / 2)));
            close.Left = ClientSize.Width - Px(54);
            title.Width = close.Left - Px(32);
            workspace.SetBounds(Px(24), ClientSize.Height - Px(72), ClientSize.Width - Px(48), Px(54));
            int segment = (ClientSize.Width - Px(40)) / 4;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].SetBounds(Px(24) + segment * i, Px(56), segment - Px(8), Px(36));
                pages[i].SetBounds(Px(24), Px(112), ClientSize.Width - Px(48), workspace.Top - Px(124));
            }
            using (var path = Brand.RoundRect(new RectangleF(0, 0, Width, Height), Px(12))) Region = new Region(path);
            SelectPage(page);
            Show(owner);
            Activate();
        }

        internal void SelectPage(int selected)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                tabs[i].Selected = selected == i;
                pages[i].Visible = selected == i;
            }
            ActiveControl = selected == 3 ? (Control)done : tabs[selected];
            if (selected == 1) search.Editor.Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && !Array.Exists(fields, field => field.DroppedDown)) { Close(); return true; }
            if (keyData == (Keys.Control | Keys.F)) { SelectPage(1); search.Editor.SelectAll(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && releases != null) releases.Changed -= SyncRelease;
            base.Dispose(disposing);
            if (disposing) { body.Dispose(); heading.Dispose(); controlFont.Dispose(); }
        }

        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    }
}
