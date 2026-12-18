using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DesktopHover
{
    internal sealed class TrayMenu : ContextMenuStrip
    {
        private readonly Func<AppSettings> readSettings;
        private readonly Func<bool> readPaused;
        private readonly Func<bool> canPin;
        private readonly ToolStripMenuItem pin, autoPlay, loopVideo, fileTypes;
        private readonly ToolStripMenuItem rules, quiet, corners, hold, display;
        private readonly ToolStripMenuItem[] fileTypeItems = new ToolStripMenuItem[5];
        private readonly Action<AppSettings> applySettings;
        private readonly Font menuFont = new Font("Segoe UI", 12, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly ToolStripMenuItem open, enabled, size, delay, volume, theme, darkTheme, lightTheme, glassTheme, upscale, startup, animations, quit;
        private readonly ToolStripMenuItem[] sizes = new ToolStripMenuItem[4];
        private readonly ToolStripMenuItem windowsAccent;
        private readonly ToolStripMenuItem[] delays = new ToolStripMenuItem[5];
        private readonly ToolStripMenuItem[] volumes = new ToolStripMenuItem[5];
        private static readonly int[] Widths = { 480, 720, 1080, 1440 };
        private static readonly int[] Heights = { 360, 540, 810, 1080 };
        private static readonly int[] Delays = { 0, 250, 450, 750, 1000 };
        private static readonly int[] Volumes = { 0, 25, 50, 75, 100 };
        private static readonly string[] SizeKeys = { "small", "medium", "large", "extra_large" };
        private static readonly string[] DelayKeys = { "instant", "fast", "natural", "slow", "one_second" };

        internal TrayMenu(Func<AppSettings> readSettings, Func<bool> readPaused,
            Action<AppSettings> applySettings, Action<bool> setPaused, Action showSettings, Action exit, Action pinPreview = null, Func<bool> canPin = null)
        {
            this.readSettings = readSettings;
            this.readPaused = readPaused; this.canPin = canPin;
            this.applySettings = applySettings;
            Font = menuFont;
            Style(this);
            open = AddItem(Items, "settings", delegate { showSettings(); });
            pin = AddItem(Items, "pin", pinPreview);
            Items.Add(new ToolStripSeparator());
            enabled = AddItem(Items, "preview", delegate { setPaused(!readPaused()); RefreshState(); });
            size = AddItem(Items, "image-size", null);
            Style((ToolStripDropDownMenu)size.DropDown);
            for (int i = 0; i < sizes.Length; i++)
            {
                int index = i;
                sizes[i] = AddItem(size.DropDownItems, "size-" + Widths[i], delegate
                {
                    Change(delegate(AppSettings value) { value.MaxWidth = Widths[index]; value.MaxHeight = Heights[index]; });
                });
            }
            delay = AddItem(Items, "delay", null);
            Style((ToolStripDropDownMenu)delay.DropDown);
            for (int i = 0; i < delays.Length; i++)
            {
                int index = i;
                delays[i] = AddItem(delay.DropDownItems, "delay-" + Delays[i], delegate
                {
                    Change(delegate(AppSettings value) { value.DelayMs = Delays[index]; });
                });
            }
            volume = AddItem(Items, "volume", null);
            Style((ToolStripDropDownMenu)volume.DropDown);
            for (int i = 0; i < volumes.Length; i++)
            {
                int index = i;
                volumes[i] = AddItem(volume.DropDownItems, "volume-" + Volumes[i], delegate
                {
                    Change(delegate(AppSettings value) { value.VolumePercent = Volumes[index]; });
                });
            }
            autoPlay = AddItem(Items, "autoplay", delegate { Change(value => value.AutoPlayMedia = !value.AutoPlayMedia); });
            loopVideo = AddItem(Items, "loop_video", delegate { Change(value => value.LoopVideo = !value.LoopVideo); });
            fileTypes = AddItem(Items, "file-types", null);
            Style((ToolStripDropDownMenu)fileTypes.DropDown);
            string[] typeKeys = { "type_images", "type_documents", "type_text", "type_audio", "type_video" };
            for (int i = 0; i < fileTypeItems.Length; i++)
            {
                int index = i;
                fileTypeItems[i] = AddItem(fileTypes.DropDownItems, typeKeys[i], delegate
                {
                    Change(value =>
                    {
                        switch(index)
                        {
                            case 0: value.PreviewImages = !value.PreviewImages; break;
                            case 1: value.PreviewDocuments = !value.PreviewDocuments; break;
                            case 2: value.PreviewText = !value.PreviewText; break;
                            case 3: value.PreviewAudio = !value.PreviewAudio; break;
                            case 4: value.PreviewVideo = !value.PreviewVideo; break;
                        }
                    });
                });
            }
            rules = AddItem(Items, "preview-rules", null);
            Style((ToolStripDropDownMenu)rules.DropDown);
            quiet = AddItem(rules.DropDownItems, "quiet-hover", () => Change(s => s.QuietHover = !s.QuietHover));
            corners = AddItem(rules.DropDownItems, "rounded-corners", () => Change(s => s.RoundedCorners = !s.RoundedCorners));
            hold = AddItem(rules.DropDownItems, "hold-key", null);
            Style((ToolStripDropDownMenu)hold.DropDown);
            foreach (Keys key in PreviewRuleChoices.Modifiers)
            {
                Keys selected = key;
                AddItem(hold.DropDownItems, "hold-" + key, () => Change(s => s.HoldKey = selected));
            }
            display = AddItem(rules.DropDownItems, "pin-display", null);
            Style((ToolStripDropDownMenu)display.DropDown);
            theme = AddItem(Items, "theme", null);
            Style((ToolStripDropDownMenu)theme.DropDown);
            darkTheme = AddItem(theme.DropDownItems, "theme-dark", delegate
            {
                Change(delegate(AppSettings value) { value.Theme = "dark"; });
            });
            lightTheme = AddItem(theme.DropDownItems, "theme-light", delegate
            {
                Change(delegate(AppSettings value) { value.Theme = "light"; });
            });
            glassTheme = AddItem(theme.DropDownItems, "theme-glass", delegate
            {
                Change(delegate(AppSettings value) { value.Theme = "glass"; });
            });
            foreach (string mode in new[] { "system", "mica", "acrylic" })
                AddItem(theme.DropDownItems, "theme-" + mode, delegate { Change(s => s.Theme = mode); });
            theme.DropDownItems.Add(new ToolStripSeparator());
            windowsAccent = AddItem(theme.DropDownItems, "use-windows-accent", delegate
            {
                Change(delegate(AppSettings value) { value.UseWindowsAccent = !value.UseWindowsAccent; });
            });
            upscale = AddItem(Items, "upscale", delegate { Change(delegate(AppSettings value) { value.Upscale = !value.Upscale; }); });
            startup = AddItem(Items, "startup", delegate { Change(delegate(AppSettings value) { value.StartWithWindows = !value.StartWithWindows; }); });
            animations = AddItem(Items, "animations", delegate { Change(delegate(AppSettings value) { value.AnimationsEnabled = !value.AnimationsEnabled; }); });
            Items.Add(new ToolStripSeparator());
            quit = AddItem(Items, "quit", delegate { exit(); });
            Opening += delegate { RefreshState(); };
            RefreshState();
        }

        internal void SetHotkeyState(bool toggleRegistered, bool pinRegistered)
        {
            AppSettings settings = readSettings();
            enabled.ShortcutKeyDisplayString = toggleRegistered ? Shortcut.Format(settings.ToggleShortcut) : "";
            pin.ShortcutKeyDisplayString = pinRegistered ? Shortcut.Format(settings.PinShortcut) : "";
            enabled.ToolTipText = toggleRegistered ? "" : L10n.Text(settings.Language, "hotkey_unavailable");
            pin.ToolTipText = pinRegistered ? "" : L10n.Text(settings.Language, "hotkey_unavailable");
            ShowItemToolTips = true;
        }

        private static ToolStripMenuItem AddItem(ToolStripItemCollection items, string name, Action action)
        {
            var item = new ToolStripMenuItem { Name = name, Padding = new Padding(2, 3, 2, 3) };
            if (action != null) item.Click += delegate { action(); };
            items.Add(item);
            return item;
        }

        private void Style(ToolStripDropDownMenu menu)
        {
            menu.Font = menuFont;
            menu.BackColor = Brand.Surface;
            menu.ForeColor = Brand.Text;
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = true;
            menu.DropShadowEnabled = false;
            menu.Padding = new Padding(4);
            menu.Renderer = new HoverMenuRenderer();
            SystemCursors.UseHand(menu);
            menu.Opened += delegate
            {
                using (GraphicsPath path = Brand.RoundRect(new RectangleF(0, 0, menu.Width, menu.Height), 9))
                {
                    Region previous = menu.Region;
                    menu.Region = new Region(path);
                    if (previous != null) previous.Dispose();
                }
            };
            MenuMotion.Attach(menu, menu == this);
        }

        private void Change(Action<AppSettings> edit)
        {
            AppSettings updated = readSettings().Clone();
            edit(updated);
            try { applySettings(updated); }
            catch (Exception error)
            {
                AppNotice.Show(null, L10n.Text(readSettings().Language, "save_error") + "\r\n\r\n" + error.Message,
                    "Desktop Hover", MessageBoxIcon.Warning);
            }
            RefreshState();
        }

        internal void RefreshState()
        {
            AppSettings current = readSettings();
            UiMotion.Enabled = current.AnimationsEnabled;
            Brand.SetTheme(current);
            RefreshRules(current);
            RefreshColors(this);
            string language = current.Language;
            open.Text = L10n.Text(language, "settings");
            pin.Text = L10n.Text(language, "pin"); pin.Enabled = canPin != null && canPin();
            autoPlay.Text = L10n.Text(language, "autoplay"); autoPlay.Checked = current.AutoPlayMedia;
            loopVideo.Text = L10n.Text(language, "loop_video"); loopVideo.Checked = current.LoopVideo;
            fileTypes.Text = L10n.Text(language, "file_types");
            bool[] allowed = { current.PreviewImages, current.PreviewDocuments, current.PreviewText, current.PreviewAudio, current.PreviewVideo };
            for (int i = 0; i < fileTypeItems.Length; i++)
            { fileTypeItems[i].Text = L10n.Text(language, fileTypeItems[i].Name); fileTypeItems[i].Checked = allowed[i]; }
            enabled.Text = L10n.Text(language, readPaused() ? "preview_paused" : "preview_on");
            enabled.Checked = !readPaused();
            size.Text = L10n.Text(language, "image_size");
            delay.Text = L10n.Text(language, "delay");
            volume.Text = L10n.Text(language, "volume");
            theme.Text = L10n.Text(language, "theme");
            darkTheme.Text = L10n.Text(language, "theme_dark");
            darkTheme.Checked = current.Theme == "dark";
            lightTheme.Text = L10n.Text(language, "theme_light");
            lightTheme.Checked = current.Theme == "light";
            glassTheme.Text = L10n.Text(language, "theme_glass");
            glassTheme.Checked = current.Theme == "glass";
            foreach (string mode in new[] { "system", "mica", "acrylic" })
            {
                var choice=(ToolStripMenuItem)theme.DropDownItems["theme-" + mode];
                choice.Text=mode=="system" ? L10n.Text(language, "follow_windows") : mode=="mica" ? "Mica" : "Acrylic";
                choice.Checked=current.Theme==mode;
            }
            windowsAccent.Text = L10n.Text(language, "use_windows_accent");
            windowsAccent.Checked = current.UseWindowsAccent;
            upscale.Text = L10n.Text(language, "upscale");
            upscale.Checked = current.Upscale;
            startup.Text = L10n.Text(language, "startup");
            startup.Checked = current.StartWithWindows;
            animations.Text = L10n.Text(language, "animations");
            animations.Checked = current.AnimationsEnabled;
            quit.Text = L10n.Text(language, "exit");
            for (int i = 0; i < sizes.Length; i++)
            {
                sizes[i].Text = L10n.Text(language, SizeKeys[i]) + "  ·  " + Widths[i] + " × " + Heights[i] + " px";
                sizes[i].Checked = current.MaxWidth == Widths[i] && current.MaxHeight == Heights[i];
            }
            for (int i = 0; i < delays.Length; i++)
            {
                delays[i].Text = L10n.Text(language, DelayKeys[i]);
                delays[i].Checked = current.DelayMs == Delays[i];
            }
            for (int i = 0; i < volumes.Length; i++)
            {
                volumes[i].Text = Volumes[i].ToString(L10n.Culture(language)) + "%";
                volumes[i].AccessibleName = String.Format(L10n.Culture(language),
                    L10n.Text(language, "volume_accessible"), Volumes[i]);
                volumes[i].Checked = current.VolumePercent == Volumes[i];
            }
        }

        private void RefreshRules(AppSettings settings)
        {
            string language = settings.Language;
            rules.Text = L10n.Text(language, "preview_rules");
            quiet.Text = L10n.Text(language, "quiet_hover");
            quiet.Checked = settings.QuietHover;
            corners.Text = L10n.Text(language, "rounded_corners");
            corners.Checked = settings.RoundedCorners;
            hold.Text = L10n.Text(language, "hold_key");
            string[] labels = PreviewRuleChoices.ModifierLabels(language);
            for (int i = 0; i < labels.Length; i++)
            {
                var item = (ToolStripMenuItem)hold.DropDownItems[i];
                item.Text = labels[i];
                item.Checked = settings.HoldKey == PreviewRuleChoices.Modifiers[i];
            }

            display.Text = L10n.Text(language, "pin_display");
            Screen[] screens = Screen.AllScreens;
            string[] names = PreviewRuleChoices.DisplayLabels(language, screens);
            int current = PreviewRuleChoices.DisplayIndex(settings.PinnedDisplay, screens);
            // Reuse menu items across openings. A dock or monitor may have changed.
            while (display.DropDownItems.Count < names.Length)
            {
                var item = AddItem(display.DropDownItems, "display-" + display.DropDownItems.Count, null);
                item.Click += delegate { Change(s => s.PinnedDisplay = (string)item.Tag); };
            }
            for (int i = 0; i < display.DropDownItems.Count; i++)
            {
                var item = (ToolStripMenuItem)display.DropDownItems[i];
                item.Available = i < names.Length;
                if (!item.Available) continue;
                item.Text = names[i];
                item.Tag = i == 0 ? "" : screens[i - 1].DeviceName;
                item.Checked = i == current;
            }
        }

        private static void RefreshColors(ToolStripDropDown menu)
        {
            menu.BackColor = Brand.Surface;
            menu.ForeColor = Brand.Text;
            foreach (ToolStripItem item in menu.Items)
            {
                item.BackColor = Brand.Surface;
                item.ForeColor = Brand.Text;
                ToolStripMenuItem child = item as ToolStripMenuItem;
                if (child != null && child.HasDropDownItems) RefreshColors(child.DropDown);
            }
            menu.Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) menuFont.Dispose();
        }
    }
}
