using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.UI.ViewManagement;

namespace DesktopHover
{
    internal static class Program
    {
        internal static string StatusFile;
#if REGRESSION
        internal static readonly string SignalPrefix = @"Local\DesktopHover_Test_" + System.Diagnostics.Process.GetCurrentProcess().Id + "_";
#else
        internal const string SignalPrefix = @"Local\DesktopHover_";
#endif
        internal static readonly EventWaitHandle OpenSettingsEvent=new EventWaitHandle(false,EventResetMode.AutoReset,SignalPrefix + "OpenSettings");
        internal static readonly EventWaitHandle ExitEvent=new EventWaitHandle(false,EventResetMode.AutoReset,SignalPrefix + "Exit");
        private static void WaitForTestImage(PreviewWindow window)
        {
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            while (window.IsImageLoading && elapsed.ElapsedMilliseconds < 30000)
            { Application.DoEvents(); Thread.Sleep(10); }
            if (!window.HasImage) throw new InvalidOperationException("Image load failed or timed out.");
        }
        [STAThread] static void Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--quit") { ExitEvent.Set(); return; }
            if (InfoTipRestoreGuard.TryRunWorker(args)) return;
            if (DocumentPreviewWorker.TryRunWorker(args)) return;
            AppLog.Initialize();
            try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); }
            catch { Native.SetProcessDPIAware(); }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if(args.Length==2 && args[0]=="--status-file") StatusFile=args[1];
            if(args.Length==1 && (args[0]=="--enable-startup" || args[0]=="--disable-startup"))
            { Startup.SetEnabled(args[0]=="--enable-startup"); return; }
            if(args.Length==3 && args[0]=="--render-test")
            {
                using(var f=new PreviewWindow())
                {
                    if(!f.ShowImage(args[1],new Point(300,300),new Rectangle(280,280,80,80)))
                        throw new InvalidOperationException("Image render failed.");
                    WaitForTestImage(f);
                    using(var b=new Bitmap(f.Width,f.Height))
                    { f.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size)); b.Save(args[2],System.Drawing.Imaging.ImageFormat.Png); }
                    // A preview must not retain a file handle that blocks normal file operations.
                    using(var check=new FileStream(args[1],FileMode.Open,FileAccess.ReadWrite,FileShare.None)) { }
                    f.ClearPreview();
                }
                return;
            }
            if(args.Length==4 && args[0]=="--probe")
            {
                try
                {
                    using(var resolver=new ShellResolver())
                    {
                        var item=resolver.Resolve(new Point(int.Parse(args[1]),int.Parse(args[2])));
                        File.WriteAllText(args[3],(item==null ? "NO_IMAGE" : item.Path+"\r\n"+item.Bounds)+"\r\n"+resolver.Diagnostic);
                    }
                }
                catch(Exception e) { File.WriteAllText(args[3],e.ToString()); }
                return;
            }
            if(args.Length==2 && args[0]=="--preview-test")
            {
                using(var f=new PreviewWindow())
                {
                    bool ok=f.ShowImage(args[1],new Point(300,300),new Rectangle(280,280,80,80));
                    if(ok) { WaitForTestImage(f); ok=f.HasImage; }
                    File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview-test.txt"),ok?"PASS":"FAIL");
                    var t=new System.Windows.Forms.Timer {Interval=5000};
                    t.Tick+=delegate { t.Stop(); f.Close(); Application.ExitThread(); };
                    t.Start(); Application.Run();
                }
                return;
            }
            AppUpdate update;
            bool created;
            using(var mutex=new Mutex(true,SignalPrefix + "Nauri",out created))
            {
                if(!created) { OpenSettingsEvent.Set(); return; }
                using(var context=new HoverContext())
                {
                    context.StartServices(AppSettings.DefaultPath);
                    if(args.Length==1 && args[0]=="--settings") OpenSettingsEvent.Set();
                    Application.Run(context);
                    update = context.PendingRestart;
                }
            }
            if (update != null)
            {
                try { update.Restart(AppUpdate.Launch); }
                catch (Exception error)
                {
                    AppLog.Write("Restarting Desktop Hover", error);
                    try
                    {
                        if (System.Diagnostics.FileVersionInfo.GetVersionInfo(Application.ExecutablePath).ProductVersion == AppInfo.Version)
                            AppUpdate.Launch(Application.ExecutablePath);
                    }
                    catch (Exception recovery) { AppLog.Write("Opening restored version", recovery); }
                    AppNotice.Show(null, L10n.Text(AppSettings.Load().Language, "update_failed"),
                        "Desktop Hover", MessageBoxIcon.Warning);
                }
            }
        }
    }

    internal sealed partial class HoverContext : ApplicationContext
    {
        private readonly PreviewWindow preview=new PreviewWindow();
        private readonly NotifyIcon tray;
        private readonly Icon trayIcon;
        private readonly TrayMenu trayMenu;
        private readonly ShellInfoTipSuppressor infoTips;
        private AppSettings settings;
        private SettingsWindow settingsWindow;
        private readonly List<PreviewWindow> pins = new List<PreviewWindow>();
        private HoverItem lastPreview;
        private PreviewWindow.PlaybackBookmark lastPlayback;
        private readonly AppHotkeys hotkeys;
        private UISettings accentSource;
        private readonly System.Windows.Forms.Timer timer;
        private readonly AutoResetEvent request=new AutoResetEvent(false);
        private readonly object gate=new object();
        private readonly Thread worker;
        private volatile bool stopping;
        private bool paused, busy, hoverSuspended;
        private Point last, requestedPoint;
        private IntPtr lastSurface;
        private volatile int generation;
        private int requestGeneration, resultGeneration;
        private HoverItem result, shown;
        private bool resultReady;
        private DateTime moved=DateTime.UtcNow, lastCheck=DateTime.MinValue;
        private int delay=450;
        private ReleaseChecker releases;
        internal AppUpdate PendingRestart { get; private set; }
        private string welcomePath;
        internal HoverContext()
        {
            // Create the handle on the UI thread before the worker starts.
            IntPtr ignored=preview.Handle;
            settings=AppSettings.Load();
            settings.StartWithWindows=Startup.IsEnabled();
            delay=settings.EarliestDelay;
            preview.Configure(settings);
            trayIcon=Brand.CreateIcon();
            tray=new NotifyIcon {Icon=trayIcon,Visible=true};
            hotkeys=new AppHotkeys(delegate { SetPaused(!paused); }, PinPreview, settings);
            trayMenu=new TrayMenu(
                delegate { settings.StartWithWindows=Startup.IsEnabled(); return settings.Clone(); },
                delegate { return paused; }, ApplySettings, SetPaused, ShowSettings, delegate { ExitThread(); }, PinPreview, delegate { return lastPreview != null && settings.Allows(lastPreview.Path); });
            trayMenu.SetHotkeyState(hotkeys.ToggleRegistered, hotkeys.PinRegistered);
            trayMenu.Opening+=delegate { Reset(); };
            InitializeWorkspace();
            trayMenu.Closed+=delegate { if(!stopping) Reset(); };
            tray.ContextMenuStrip=trayMenu;
            infoTips=new ShellInfoTipSuppressor(delegate
            {
                return !stopping && !settings.ShowWindowsInfoTips;
            });
            UpdateTrayText();
            tray.MouseClick+=delegate(object sender,MouseEventArgs e)
            { if(e.Button==MouseButtons.Left) ShowSettings(); };
            worker=new Thread(Work){IsBackground=true,Name="Desktop Hover shell resolver"};
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
            timer=new System.Windows.Forms.Timer {Interval=75};
            timer.Tick+=Tick;
            timer.Start();
            WatchWindowsAccent(settings.UseWindowsAccent || settings.Theme == "system");
        }
        internal void StartServices(string path)
        {
            if (!File.Exists(path)) welcomePath = path;
            InitializeSession(path);
            releases = new ReleaseChecker(Path.Combine(Path.GetDirectoryName(path), "release-cache.txt"));
            releases.Install += delegate(AppUpdate update)
            {
                if (settingsWindow != null && !settingsWindow.IsDisposed && !settingsWindow.SaveBeforeUpdate())
                    throw new IOException("Unable to save settings before updating.");
                update.Install(Application.ExecutablePath);
                PendingRestart = update;
            };
            releases.UpdateFailed += delegate
            {
                string message = L10n.Text(settings.Language, "update_failed");
                if (settingsWindow != null && settingsWindow.Visible)
                    AppNotice.Show(Form.ActiveForm ?? settingsWindow, message, "Desktop Hover", MessageBoxIcon.Warning);
                else tray.ShowBalloonTip(8000, "Desktop Hover", message, ToolTipIcon.Warning);
            };
            releases.Notification += delegate(string tag)
            {
                tray.ShowBalloonTip(8000, "Desktop Hover " + tag, L10n.Text(settings.Language, "update_ready"), ToolTipIcon.Info);
            };
            tray.BalloonTipClicked += delegate { ShowSettings(); settingsWindow.ShowPersonalization(2); };
        }

        private void ShowSettings()
        {
            ShowSettingsAt(Cursor.Position);
        }

        private void ShowSettingsAt(Point location)
        {
            Reset();
            if(settingsWindow==null || settingsWindow.IsDisposed)
            {
                settings.StartWithWindows=Startup.IsEnabled();
                settingsWindow=new SettingsWindow(settings.Clone(),paused,ApplySettings,
                    SetPaused);
                settingsWindow.Releases = releases;
            }
            settingsWindow.SetHotkeyState(hotkeys.ToggleRegistered, hotkeys.PinRegistered);
            settingsWindow.UpdatePaused(paused);
            settingsWindow.ShowCentered(location);
            if (welcomePath != null)
            {
                string path = welcomePath;
                welcomePath = null;
                settingsWindow.ShowPersonalization(3);
                try { if (!File.Exists(path)) settings.Save(path); }
                catch (Exception error) { AppLog.Write("Saving initial preferences", error); }
            }
        }
        private void PinPreview()
        {
            if (lastPreview == null || !settings.Allows(lastPreview.Path) || !ShellResolver.Previewable(lastPreview.Path)) return;
            Reset();
            var existing = pins.Find(p => String.Equals(p.CurrentPath, lastPreview.Path, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                existing.PinFile(lastPreview, lastPlayback);
                return;
            }
            var window = new PreviewWindow(true);
            int slot = 0;
            while (pins.Exists(p => p.CascadeSlot == slot)) slot++;
            window.CascadeSlot = slot;
            window.Disposed += delegate { pins.Remove(window); };
            window.Configure(settings);
            pins.Add(window);
            window.PinFile(lastPreview, lastPlayback);
            if (!window.Visible) window.Dispose();
        }

        private void ConfigurePins()
        {
            foreach (PreviewWindow window in pins.ToArray())
            {
                if (!settings.Allows(window.CurrentPath) || (!settings.FolderPreview && ShellResolver.LocalDirectory(window.CurrentPath))) window.Close();
                else window.Configure(settings);
            }
        }

        private void SetPaused(bool value)
        {
            paused=value;
            Reset();
            UpdateTrayText();
            if(settingsWindow!=null && !settingsWindow.IsDisposed) settingsWindow.UpdatePaused(paused);
        }
        private void ApplySettings(AppSettings updated)
        {
            updated.Validate();
            bool previousStartup=settings.StartWithWindows;
            try
            {
                if(previousStartup!=updated.StartWithWindows) Startup.SetEnabled(updated.StartWithWindows);
                hotkeys.Apply(updated, updated.Save);
            }
            catch
            {
                try { if(previousStartup!=Startup.IsEnabled()) Startup.SetEnabled(previousStartup); } catch { }
                throw;
            }
            settings=updated.Clone();
            if (lastPreview != null && (!settings.Allows(lastPreview.Path) ||
                (!settings.FolderPreview && ShellResolver.LocalDirectory(lastPreview.Path))))
            { lastPreview = null; lastPlayback = null; }
            WatchWindowsAccent(settings.UseWindowsAccent || settings.Theme == "system");
            trayMenu.SetHotkeyState(hotkeys.ToggleRegistered, hotkeys.PinRegistered);
            if(settings.ShowWindowsInfoTips) infoTips.Clear();
            delay=settings.EarliestDelay;
            preview.Configure(settings);
            ConfigurePins();
            UpdateTrayText();
            if(preview.CurrentPath==null || (!settings.FolderPreview && ShellResolver.LocalDirectory(preview.CurrentPath))) Reset();
            if(settingsWindow!=null && !settingsWindow.IsDisposed)
            {
                settingsWindow.SetHotkeyState(hotkeys.ToggleRegistered, hotkeys.PinRegistered);
                settingsWindow.UpdateSettings(settings);
            }
        }
        private void WatchWindowsAccent(bool enabled)
        {
            UISettings next = enabled ? WindowsAccent.Source : null;
            if (next == accentSource) return;
            if (accentSource != null) accentSource.ColorValuesChanged -= WindowsColorsChanged;
            accentSource = null;
            if (next != null)
            {
                next.ColorValuesChanged += WindowsColorsChanged;
                accentSource = next;
            }
        }

        private void WindowsColorsChanged(UISettings sender, object args)
        {
            // WinRT can raise this event on a worker thread while the app is closing.
            if (stopping) return;
            try { preview.BeginInvoke((Action)RefreshWindowsAccent); }
            catch (InvalidOperationException) { if (!stopping && !preview.IsDisposed) throw; }
        }

        private void RefreshWindowsAccent()
        {
            if (stopping || (!settings.UseWindowsAccent && settings.Theme != "system")) return;
            preview.Configure(settings);
            ConfigurePins();
            if (settingsWindow != null && !settingsWindow.IsDisposed) settingsWindow.RefreshColors();
            trayMenu.RefreshState();
        }

        private void UpdateTrayText()
        {
            tray.Text="Desktop Hover "+AppInfo.Version+" — "+L10n.Text(settings.Language,paused?"tray_paused":"tray_active");
        }
        private void Reset()
        {
            // Moving between files resets our preview, not the folder's tooltip policy.
            if (lastPreview != null && String.Equals(preview.CurrentPath, lastPreview.Path, StringComparison.OrdinalIgnoreCase))
                lastPlayback = preview.CapturePlayback();
            generation++; shown=null;
            if(preview.CurrentPath!=null || preview.Visible) preview.ClearPreview();
            moved=DateTime.UtcNow;
            lastCheck=DateTime.MinValue;
        }
        private void Tick(object sender,EventArgs e)
        {
            if (Program.ExitEvent.WaitOne(0)) { ExitThread(); return; }
            bool open = Program.OpenSettingsEvent.WaitOne(0);
            if (open || welcomePath != null) ShowSettings();
            if (releases != null) releases.Tick(settings.CheckUpdates, DateTime.UtcNow);
            if (PendingRestart != null) { ExitThread(); return; }
            bool automaticPause = AutomaticPause();
            if (settings.QuickLook && !paused && !automaticPause) PollQuickLook();
            Native.POINT p; if(!Native.GetCursorPos(out p)) return;
            Point now=new Point(p.X,p.Y);
            IntPtr surface=Native.WindowFromPoint(p);
            IntPtr root=Native.GetAncestor(surface,2);
            bool isShell=Native.IsShellRoot(root);
            // The Windows tooltip switch is independent of preview playback/pause.
            // Track hidden controls before waiting for our own preview delay.
            if(isShell) infoTips.Track(surface,root,now);
            else if(infoTips.DismissAtCursor(surface,now)) return;
            else infoTips.Clear();
            if(!isShell || paused || automaticPause || trayMenu.Visible || (settings.Rules.Count == 0 && settings.HoldKey != Keys.None && !settings.HoverEnabled(Native.GetAsyncKeyState)) ||
                Native.ButtonsDown() || (Native.GetAsyncKeyState(27)&0x8000)!=0)
            {
                if(!hoverSuspended) Reset();
                hoverSuspended=true; last=now; return;
            }
            if(hoverSuspended) { hoverSuspended=false; moved=DateTime.UtcNow; }
            if (shown != null && !RuleKey(shown.Path)) Reset();
            bool motion=Math.Abs(now.X-last.X)>3 || Math.Abs(now.Y-last.Y)>3;
            if(motion)
            {
                // Small moves within the same file must not restart audio, video or animated GIFs.
                if(!preview.IsMediaPreview || shown==null || !shown.Bounds.Contains(now)) Reset();
                last=now;
            }
            if(surface!=lastSurface) { Reset(); lastSurface=surface; }
            if(shown!=null)
            {
                if(!shown.Bounds.Contains(now)) { Reset(); return; }
            }
            lock(gate)
            {
                if(resultReady)
                {
                    // Resolve early enough for the fastest format, but only display
                    // this result once its own delay has elapsed. Motion invalidates it.
                    if (resultGeneration == generation && result != null && shown == null &&
                        (DateTime.UtcNow - moved).TotalMilliseconds < (settings.EffectiveOptions(result.Path).Delay ?? settings.DelayMs))
                        return;
                    resultReady=false;
                    if(resultGeneration==generation)
                    {
                        if(result!=null && RuleKey(result.Path) && settings.Allows(result.Path) && result.Bounds.Contains(now) && Native.IsShellRoot(result.Root))
                        {
                            if(root!=result.Root || surface!=result.Surface) { preview.ClearPreview(); shown=null; return; }
                            if(shown==null || !string.Equals(shown.Path,result.Path,StringComparison.OrdinalIgnoreCase))
                            {
                                if(preview.ShowFile(result.Path,now,result.Bounds)) { shown=lastPreview=result; lastPlayback=null; }
                                else shown=null;
                                if(Program.StatusFile!=null)
                                    try { File.WriteAllText(Program.StatusFile,shown==null?"RENDER_FAILED":"SHOWN "+shown.Path+"\r\n"+preview.Bounds); } catch { }
                            }
                            else shown=result;
                        }
                        else if(shown!=null) { preview.ClearPreview(); shown=null; }
                    }
                }
                if(!busy && (DateTime.UtcNow-moved).TotalMilliseconds>=delay &&
                   (DateTime.UtcNow-lastCheck).TotalMilliseconds>=(shown==null?600:1500))
                {
                    busy=true; requestedPoint=now; requestGeneration=generation; lastCheck=DateTime.UtcNow; request.Set();
                }
            }
        }
        private void Work()
        {
            using(var resolver=new ShellResolver())
            while(!stopping)
            {
                request.WaitOne();
                if(stopping) break;
                Point point; int g;
                lock(gate) { point=requestedPoint; g=requestGeneration; }
                HoverItem item=null;
                resolver.Trace = Program.StatusFile != null;
                resolver.Cancelled = () => stopping || generation != g;
                try { item=resolver.Resolve(point); }
                catch(OperationCanceledException) { }
                catch(Exception error)
                {
                    AppLog.Write("Shell file lookup", error);
                    if(Program.StatusFile!=null) try { File.AppendAllText(Program.StatusFile,error.ToString()+"\r\n"); } catch { }
                }
                if(Program.StatusFile!=null) try { File.AppendAllText(Program.StatusFile,"Resolved "+(item==null?"NONE":item.Path)+"\r\n"+resolver.Diagnostic); } catch { }
                lock(gate) { result=item; resultGeneration=g; resultReady=true; busy=false; }
            }
        }
        protected override void ExitThreadCore()
        {
            SaveSession();
            stopping=true; WatchWindowsAccent(false); timer.Stop();
            if(settingsWindow!=null) settingsWindow.Close();
            foreach (PreviewWindow window in pins.ToArray()) window.Dispose();
            preview.Close(); infoTips.Dispose(); request.Set(); tray.Visible=false;
            PowerPointPreviewReader.FinishPendingOnExit();
            base.ExitThreadCore();
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)
            {
                stopping=true; WatchWindowsAccent(false); infoTips.Dispose(); request.Set(); timer.Dispose(); tray.Dispose(); trayMenu.Dispose(); trayIcon.Dispose(); preview.Dispose();
                if(settingsWindow!=null) settingsWindow.Dispose();
                foreach (PreviewWindow window in pins.ToArray()) window.Dispose();
                hotkeys.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal static class Startup
    {
        private const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static bool IsEnabled()
        {
            using(var key=Registry.CurrentUser.OpenSubKey(Key))
                return key!=null && string.Equals(key.GetValue("DesktopHover") as string,Command(),StringComparison.OrdinalIgnoreCase);
        }
        private static string Command() { return "\""+Application.ExecutablePath+"\""; }
        internal static void SetEnabled(bool value)
        {
            using(var key=Registry.CurrentUser.CreateSubKey(Key))
            { if(value) key.SetValue("DesktopHover",Command()); else key.DeleteValue("DesktopHover",false); }
        }
    }
}
