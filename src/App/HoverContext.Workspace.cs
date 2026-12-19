using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace DesktopHover
{
    internal sealed partial class HoverContext
    {
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out BoundsRect rect);
        [StructLayout(LayoutKind.Sequential)] private struct BoundsRect { internal int Left, Top, Right, Bottom; }
        private bool spaceDown, resolvingSelection, suspended;
        private DateTime nextPauseCheck;
        private string sessionFile;
        private bool Lv { get { return L10n.Culture(settings.Language).TwoLetterISOLanguageName == "lv"; } }
        private bool RuleKey(string path)
        {
            FolderRule rule = settings.RuleFor(path);
            return AppSettings.KeyHeld(rule == null ? settings.HoldKey : rule.Key, Native.GetAsyncKeyState);
        }

        private bool AutomaticPause()
        {
            if (!settings.PauseFullscreen && String.IsNullOrEmpty(settings.PauseApps)) return false;
            if (nextPauseCheck > DateTime.UtcNow) return suspended;
            nextPauseCheck = DateTime.UtcNow.AddMilliseconds(450);
            suspended = false;
            var foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || Native.IsShellRoot(foreground)) return false;
            BoundsRect rect;
            if (settings.PauseFullscreen && GetWindowRect(foreground, out rect))
            {
                Rectangle bounds = Screen.FromHandle(foreground).Bounds;
                suspended = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom).Contains(bounds);
            }
            if (!suspended && settings.PauseApps.Length != 0)
            {
                uint pid; Native.GetWindowThreadProcessId(foreground, out pid);
                try
                {
                    using (var app = Process.GetProcessById((int)pid))
                        suspended = settings.PauseApps.Split(',', ';').Any(s =>
                            String.Equals(s.Trim(), app.ProcessName, StringComparison.OrdinalIgnoreCase) ||
                            String.Equals(s.Trim(), app.ProcessName + ".exe", StringComparison.OrdinalIgnoreCase));
                }
                catch (Exception) { }
            }
            return suspended;
        }

        private void PollQuickLook()
        {
            bool pressed = (Native.GetAsyncKeyState((int)Keys.Space) & 0x8000) != 0;
            bool first = pressed && !spaceDown;
            spaceDown = pressed;
            if (!first || resolvingSelection || Control.ModifierKeys != Keys.None) return;
            IntPtr root = GetForegroundWindow();
            if (!Native.IsShellRoot(root)) return;
            Reset(); resolvingSelection = true;
            var worker = new Thread(delegate()
            {
                HoverItem selected = null;
                try { using (var resolver = new ShellResolver()) selected = resolver.Selected(root); }
                catch (Exception) { }
                if (stopping) return;
                try
                {
                    preview.BeginInvoke((MethodInvoker)delegate
                    {
                        resolvingSelection = false;
                        if (selected == null || paused || !settings.QuickLook || root != GetForegroundWindow() ||
                            !settings.AllowsPreview(selected.Path)) return;
                        var previous = pins.Find(p => p.QuickLook);
                        if (previous != null) previous.Close();
                        lastPreview = selected; lastPlayback = null;
                        int count = pins.Count;
                        PinPreview();
                        if (pins.Count > count) pins[pins.Count - 1].QuickLook = true;
                    });
                }
                catch (InvalidOperationException) { }
            }) { IsBackground = true };
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }

        private void InitializeWorkspace()
        {
            var menu = new ToolStripMenuItem { Name = "pinned-manager" };
            trayMenu.Items.Insert(1, menu);
            trayMenu.Opening += delegate
            {
                menu.Text = (Lv ? "Piespraustie logi" : "Pinned windows") + "  ·  " + pins.Count;
                menu.Enabled = pins.Count != 0;
                var items = menu.DropDownItems;
                while (items.Count > 0) { var old = items[0]; items.RemoveAt(0); old.Dispose(); }
                menu.DropDown.BackColor = Brand.Surface; menu.DropDown.ForeColor = Brand.Text;
                items.Add(Lv ? "Režģis" : "Tile windows", null, delegate { Tile(false); });
                items.Add(Lv ? "Blakus" : "Side by side", null, delegate { Tile(true); });
                items.Add(Lv ? "Aizvērt visus" : "Close all", null, delegate { foreach (var window in pins.ToArray()) window.Close(); });
                items.Add(new ToolStripSeparator());
                foreach (var pin in pins)
                {
                    var item = new ToolStripMenuItem((Path.GetFileName(pin.CurrentPath) ?? "…").Replace("&","&&"));
                    item.DropDown.BackColor = Brand.Surface; item.DropDown.ForeColor = Brand.Text;
                    item.DropDownItems.Add(Lv ? "Parādīt" : "Show", null, delegate { pin.ActivatePinned(); });
                    foreach (var display in Screen.AllScreens)
                        item.DropDownItems.Add("→  " + DisplayNames.Name(display), null, delegate
                        { if (!pin.IsDisposed) { pin.ActivatePinned(); pin.MoveToScreen(display); } });
                    item.DropDownItems.Add(Lv ? "Aizvērt" : "Close", null, delegate { pin.Close(); });
                    items.Add(item);
                }
            };
        }

        private void Tile(bool horizontal)
        {
            if (pins.Count == 0) return;
            var area = (settings.PreferredScreen() ?? Screen.FromPoint(Cursor.Position)).WorkingArea;
            int columns = horizontal ? pins.Count : (int)Math.Ceiling(Math.Sqrt(pins.Count));
            int rows = (pins.Count + columns - 1) / columns;
            for (int i = 0; i < pins.Count; i++)
            {
                var window = pins[i];
                window.WindowState = FormWindowState.Normal;
                window.RestorePlacement(new Rectangle(area.Left + area.Width * (i % columns) / columns,
                    area.Top + area.Height * (i / columns) / rows, area.Width / columns, area.Height / rows));
                window.ActivatePinned();
            }
        }

        private void SaveSession()
        {
            if (sessionFile == null) return;
            try
            {
                if (!settings.RestorePins) { if (File.Exists(sessionFile)) File.Delete(sessionFile); return; }
                File.WriteAllLines(sessionFile, pins.Where(p => !p.QuickLook && p.CurrentPath != null).Take(24).Select(p =>
                {
                    Rectangle b = p.WindowState == FormWindowState.Normal ? p.Bounds : p.RestoreBounds;
                    return String.Join("|", b.Left, b.Top, b.Width, b.Height, p.CurrentPath);
                }));
            }
            catch (Exception error) { AppLog.Write("Saving workspace", error); }
        }

        private void InitializeSession(string ini)
        {
            string root = Path.GetDirectoryName(ini);
            sessionFile = Path.Combine(root, "session.txt");
            try
            {
                string seen = Path.Combine(root, "version.txt");
                bool changed = !File.Exists(seen) || File.ReadAllText(seen) != AppInfo.Version;
                File.WriteAllText(seen, AppInfo.Version);
                if (changed && welcomePath == null) preview.BeginInvoke((MethodInvoker)delegate
                {
                    if (stopping) return;
                    Screen display = settings.PreferredScreen() ?? Screen.FromPoint(Cursor.Position);
#if REGRESSION
                    display = Regression.TestDisplay;
#endif
                    new WhatsNewWindow(settings,display).Show();
                });
                if (!settings.RestorePins || !File.Exists(sessionFile) || new FileInfo(sessionFile).Length > 65536) return;
                foreach (string line in File.ReadLines(sessionFile).Take(24))
                {
                    string[] a = line.Split('|');
                    int x,y,w,h;
                    if (a.Length != 5 || !Int32.TryParse(a[0], out x) || !Int32.TryParse(a[1], out y) ||
                        !Int32.TryParse(a[2], out w) || !Int32.TryParse(a[3], out h) || w < 1 || h < 1 ||
                        !settings.AllowsPreview(a[4]) || !ShellResolver.Previewable(a[4])) continue;
                    var kind = MediaFiles.Kind(a[4]);
                    lastPlayback = new PreviewWindow.PlaybackBookmark { Path=a[4], Paused=true, Slide = kind==MediaKind.Document ? 0 : -1 };
                    var area = Screen.FromPoint(new Point(x,y)).WorkingArea;
                    w = Math.Min(w, area.Width); h = Math.Min(h, area.Height);
                    lastPreview = new HoverItem { Path = a[4] };
                    int count = pins.Count; PinPreview();
                    if (pins.Count > count) pins[count].RestorePlacement(new Rectangle(
                        Math.Max(area.Left, Math.Min(area.Right - w, x)), Math.Max(area.Top, Math.Min(area.Bottom - h, y)), w,h));
                }
                lastPreview = null; lastPlayback = null;
            }
            catch (Exception error) { AppLog.Write("Restoring workspace", error); }
        }
    }
}
