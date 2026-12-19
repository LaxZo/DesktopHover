using System;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static void PostPickerKey(Control target, Keys key, Func<bool> processed)
        {
            // Posted WM_KEYDOWN messages share the live WinForms modifier state.
            // Dispatch one unmodified key at a time and wait for its UI effect.
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            while (Control.ModifierKeys != Keys.None && elapsed.ElapsedMilliseconds < 3000) Pump(15);
            if (Control.ModifierKeys != Keys.None || !InfoTipRestoreGuard.PostMessage(target.Handle, 0x0100, (IntPtr)key, IntPtr.Zero))
                throw new InvalidOperationException("Could not post " + key + " with modifiers " + Control.ModifierKeys);
            elapsed.Restart();
            do { Pump(10); } while (!processed() && elapsed.ElapsedMilliseconds < 1500);
            if (!processed()) throw new InvalidOperationException("Picker did not process " + key +
                " (focused=" + target.Focused + ", visible=" + target.Visible + ", modifiers=" + Control.ModifierKeys + ")");
        }

        private static void PickerMotion()
        {
            var at = AtDisplay(300, 300);
            var work = Screen.FromPoint(at).WorkingArea;
            var settings = new AppSettings { Language = "lv", AnimationsEnabled = true, HoldKey = Keys.Shift };
            int saves = 0;
            using (var owner = new SettingsWindow(settings, false, value => { settings = value.Clone(); saves++; }, null))
            {
                owner.ShowCentered(at); Pump(300);
                Field<HoverButton>(owner, "rulesButton").PerformClick(); Pump(100);
                var rules = Field<PreviewRulesWindow>(owner, "rulesWindow");
                var hold = Field<WorksheetPicker>(rules, "hold");
                var display = Field<WorksheetPicker>(rules, "display");
                foreach (var picker in new[] { hold, display })
                {
                    var popup = Field<ToolStripDropDown>(picker, "popup");
                    var list = Field<ListBox>(picker, "list");
                    picker.Focus(); picker.PerformClick();
                    Check(picker.DroppedDown && popup.Opacity < 1 && list.Visible &&
                        list.TopLevelControl == popup && list.Parent == popup && list.SelectedIndex == picker.SelectedIndex,
                        picker.Name + " shows rows and border on one fading popup from the first frame");
                    var start = popup.Bounds;
                    Check(picker.AccessibilityObject.Role == AccessibleRole.ComboBox &&
                        picker.AccessibilityObject.Value == picker.Text &&
                        (picker.AccessibilityObject.State & AccessibleStates.Expanded) != 0,
                        "expanded picker exposes its value and state to accessibility clients");
                    Check(work.Contains(start) && popup.ClientRectangle.Contains(list.Bounds) &&
                        list.ClientSize.Height == list.Items.Count * list.ItemHeight &&
                        start.Top >= picker.RectangleToScreen(picker.ClientRectangle).Bottom,
                        picker.Name + " fits all rows with no overlap");
                    Pump(220);
                    Check(popup.Opacity == 1 && popup.Bounds == start && picker.DroppedDown,
                        picker.Name + " finishes at the original bounds");
                    CaptureScreen(rules, picker.Name + "-popup.png");
                    picker.DroppedDown = false; picker.DroppedDown = true;
                    UiMotion.Enabled = false;
                    Check(popup.Opacity == 1 && popup.Bounds == start, "disabling animations finishes the whole popup");
                    picker.DroppedDown = false; picker.DroppedDown = true;
                    Check(popup.Opacity == 1 && list.Visible, "disabled animations display the complete list immediately");
                    picker.DroppedDown = false; UiMotion.Enabled = true;
                }

                hold.Focus(); hold.DroppedDown = true;
                var choices = Field<ListBox>(hold, "list");
                PostPickerKey(choices, Keys.Down, () => choices.SelectedIndex == 2);
                Check(choices.SelectedIndex == 2 && hold.SelectedIndex == 1 && saves == 0,
                    "keyboard movement previews a new choice without saving");
                PostPickerKey(choices, Keys.Escape, () => !hold.DroppedDown);
                Check(!hold.DroppedDown && rules.Visible && hold.SelectedIndex == 1 && saves == 0,
                    "Escape cancels the tentative choice without closing the rules window");
                hold.Focus(); hold.DroppedDown = true;
                PostPickerKey(choices, Keys.End, () => choices.SelectedIndex == choices.Items.Count - 1);
                PostPickerKey(choices, Keys.Enter, () => !hold.DroppedDown);
                Check(!hold.DroppedDown && settings.HoldKey == Keys.Alt && saves == 1,
                    "Enter commits the selected rule exactly once (open=" + hold.DroppedDown +
                    ", index=" + choices.SelectedIndex + ", key=" + settings.HoldKey + ", saves=" + saves + ")");
                hold.DroppedDown = true; Pump(30);
                Call(choices, "OnMouseClick", new MouseEventArgs(MouseButtons.Left, 1, 15, choices.ItemHeight / 2, 0));
                Pump(80);
                Check(!hold.DroppedDown && settings.HoldKey == Keys.None && saves == 2, "clicking a row commits its value once");
                hold.Focus();
                InfoTipRestoreGuard.PostMessage(hold.Handle, 0x0102, (IntPtr)'s', IntPtr.Zero);
                Pump(50);
                Check(settings.HoldKey == Keys.Shift && !hold.DroppedDown, "typing the first letter selects a matching closed choice");
                PostPickerKey(hold, Keys.F4, () => hold.DroppedDown);
                Check(hold.DroppedDown && choices.SelectedIndex == 1, "F4 opens on the committed value");
                Call(hold, "HandleChoiceKey", Keys.Shift | Keys.Down);
                Call(hold, "HandleChoiceKey", Keys.Shift | Keys.Escape);
                Check(!hold.DroppedDown && settings.HoldKey == Keys.Shift && saves == 3,
                    "holding Shift allows navigation and cancellation without saving");
                hold.DroppedDown = true;
                Call(hold, "HandleChoiceKey", Keys.Shift | Keys.Home);
                Call(hold, "HandleChoiceKey", Keys.Shift | Keys.Enter);
                Check(!hold.DroppedDown && settings.HoldKey == Keys.None && saves == 4,
                    "holding Shift allows the selected choice to be confirmed");
                hold.DroppedDown = true; rules.Close(); Pump(220);
                Check(choices.IsDisposed && Field<ToolStripDropDown>(hold, "popup").IsDisposed,
                    "closing a picker during the fade releases the list and popup");
            }

            using (var owner = new Form { StartPosition = FormStartPosition.Manual, FormBorderStyle = FormBorderStyle.None })
            using (var picker = new WorksheetPicker())
            using (var font = new Font("Segoe UI", 19, GraphicsUnit.Pixel))
            {
                owner.Bounds = new Rectangle(work.Right - 440, work.Bottom - 128, 420, 108);
                owner.Controls.Add(picker);
                picker.SetMetrics(1.5f, font); picker.SetBounds(160, 36, 240, picker.PreferredHeight);
                string[] sheets = new string[60];
                for (int i = 0; i < sheets.Length; i++) sheets[i] = "Quarterly sales & estimates " + (i + 1);
                picker.SetChoices(sheets, 45);
                owner.Show(); owner.Activate(); picker.Focus(); Pump(80);
                picker.DroppedDown = true; Pump(230);
                var popup = Field<ToolStripDropDown>(picker, "popup");
                var list = Field<ListBox>(picker, "list");
                Check(popup.Visible && popup.Bottom <= picker.PointToScreen(Point.Empty).Y && work.Contains(popup.Bounds) &&
                    popup.Width > picker.Width, "wide worksheet list opens above the picker at the display edge at 150% " +
                    popup.Bounds + " picker " + picker.RectangleToScreen(picker.ClientRectangle) + " visible " + popup.Visible);
                Check(list.ClientSize.Height == list.ItemHeight * 8 && list.TopIndex > 0 && list.TopIndex <= 45 &&
                    list.TopIndex + 8 > 45, "long worksheet list scrolls to the current choice");
                PostPickerKey(list, Keys.PageDown, () => list.SelectedIndex == 53);
                PostPickerKey(list, Keys.Enter, () => !picker.DroppedDown);
                Check(picker.SelectedIndex == 53 && !picker.DroppedDown,
                    "Page Down advances one visible page and Enter accepts " + picker.SelectedIndex + " / " + list.SelectedIndex +
                    ", open=" + picker.DroppedDown + ", rows=" + list.ClientSize.Height / list.ItemHeight);
                picker.DroppedDown = true;
                picker.SetChoices(new[] { "Summary", "Details" }, 0); Pump(180);
                Check(!picker.DroppedDown && picker.Text == "Summary", "refreshing sheets closes a stale popup");
            }
        }

        private static void TrayRules()
        {
            var at = AtDisplay(300, 300);
            var screen = Screen.FromPoint(at);
            var settings = new AppSettings { Language = "en", VolumePercent = 43, AnimationsEnabled = false };
            settings.SetFolderExcluded(@"C:\Projects\Private", true);
            int saves = 0;
            using (var owner = new Form { StartPosition = FormStartPosition.Manual, Location = at })
            using (var tray = new TrayMenu(() => settings, () => false, value => { settings = value.Clone(); saves++; },
                delegate { }, delegate { }, delegate { }))
            {
                owner.Show(); owner.Activate(); Pump(50);
                tray.Show(owner, new Point(15, 15));
                var rules = (ToolStripMenuItem)tray.Items["preview-rules"];
                rules.ShowDropDown(); Pump(30);
                var quiet = (ToolStripMenuItem)rules.DropDownItems["quiet-hover"];
                var corners = (ToolStripMenuItem)rules.DropDownItems["rounded-corners"];
                Check(corners.Checked && corners.Text == "Rounded corners", "tray reflects the rounded preview default");
                var hold = (ToolStripMenuItem)rules.DropDownItems["hold-key"];
                var display = (ToolStripMenuItem)rules.DropDownItems["pin-display"];
                Check(rules.DropDown.Visible && screen.WorkingArea.Contains(rules.DropDown.Bounds) &&
                    rules.Text == "Preview rules" && !quiet.Checked && hold.DropDownItems.Count == 4 &&
                    display.DropDownItems.Count == Screen.AllScreens.Length + 1, "tray shows sound, modifier and monitor choices");
                Snapshot(rules.DropDown, "tray-rules.png");
                hold.ShowDropDown(); Pump(40);
                Check(hold.DropDown.Visible && screen.WorkingArea.Contains(hold.DropDown.Bounds), "modifier submenu stays on the active display");
                hold.HideDropDown(); display.ShowDropDown(); Pump(40);
                Check(display.DropDown.Visible && screen.WorkingArea.Contains(display.DropDown.Bounds), "display submenu stays on the active display");
                tray.Close();
                quiet.PerformClick(); hold.DropDownItems[2].PerformClick();
                int index = PreviewRuleChoices.DisplayIndex(screen.DeviceName, Screen.AllScreens);
                display.DropDownItems[index].PerformClick();
                Check(saves == 3 && settings.QuietHover && settings.HoldKey == Keys.Control &&
                    settings.PinnedDisplay == screen.DeviceName && settings.VolumePercent == 43 && settings.ExcludedFolders.Length == 1,
                    "three quick changes preserve the volume and folder exclusions");
                settings.Language = "lv"; tray.RefreshState();
                Check(rules.Text == "Priekšskatījuma noteikumi" && quiet.Checked &&
                    ((ToolStripMenuItem)hold.DropDownItems[2]).Checked && ((ToolStripMenuItem)display.DropDownItems[index]).Checked,
                    "tray checks stay selected after a language change");
                settings.PinnedDisplay = @"\\.\DISPLAY99999"; tray.RefreshState();
                Check(((ToolStripMenuItem)display.DropDownItems[0]).Checked, "the pointer option reflects the unplugged monitor fallback");
                display.DropDownItems[0].PerformClick(); hold.DropDownItems[0].PerformClick(); quiet.PerformClick();
                Check(settings.PinnedDisplay == "" && settings.HoldKey == Keys.None && !settings.QuietHover, "tray restores default rules");
                corners.PerformClick(); tray.RefreshState();
                Check(!settings.RoundedCorners && !corners.Checked && corners.Text == "Noapaļoti stūri",
                    "tray changes both sets of corners in the selected language");
            }
            UiMotion.Enabled = true;
        }
    }
}
