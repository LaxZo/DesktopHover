using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;

namespace DesktopHover
{
    internal sealed class HoverItem
    {
        public string Path;
        public Rectangle Bounds;
        public IntPtr Root;
        public IntPtr Surface;
        public IntPtr Tab;
    }

    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)] internal struct POINT { public int X, Y; }
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr h, StringBuilder text, int length);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        internal static string Class(IntPtr h) { var b = new StringBuilder(256); GetClassName(h,b,256); return b.ToString(); }
        internal static IntPtr ListViewToolTip(IntPtr list)
        {
            if (Class(list) != "SysListView32") return IntPtr.Zero;
            IntPtr tip;
            return SendMessageTimeout(list, 0x104E, IntPtr.Zero, IntPtr.Zero, 0x22, 50, out tip) == IntPtr.Zero
                ? IntPtr.Zero : tip; // LVM_GETTOOLTIPS
        }
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern IntPtr SendMessageTimeout(
            IntPtr window, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);
        internal static bool IsShellRoot(IntPtr root)
        {
            string c = Class(root);
            if(c!="CabinetWClass" && c!="ExploreWClass" && c!="ExplorerWClass" && c!="Progman" && c!="WorkerW") return false;
            uint pid; GetWindowThreadProcessId(root,out pid);
            try { using(var p=Process.GetProcessById((int)pid)) return p.ProcessName.Equals("explorer",StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }
        internal static bool ButtonsDown()
        {
            return (GetAsyncKeyState(1)&0x8000)!=0 || (GetAsyncKeyState(2)&0x8000)!=0 || (GetAsyncKeyState(4)&0x8000)!=0;
        }
    }

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellServiceProvider
    {
        [PreserveSig] int QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object result);
    }

    // Unused vtable slots are only placeholders up to QueryActiveShellView.
    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellBrowserWindow
    {
        [PreserveSig] int GetWindow(out IntPtr window);
        void ContextSensitiveHelp();
        void InsertMenusSB();
        void SetMenuSB();
        void RemoveMenusSB();
        void SetStatusTextSB();
        void EnableModelessSB();
        void TranslateAcceleratorSB();
        void BrowseObject();
        void GetViewStateStream();
        void GetControlWindow();
        void SendControlMsg();
        [PreserveSig] int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object view);
    }

    internal sealed partial class ShellResolver : IDisposable
    {
        private object shell;
        [DllImport("shell32.dll")] private static extern void SHGetSettings(out uint settings, uint mask);
        private readonly FolderLookupCache folderCache = new FolderLookupCache();
        private readonly FolderLookupCache desktopCache = new FolderLookupCache();
        internal string Diagnostic="";
        internal bool Trace = true;
        internal Func<bool> Cancelled;
        internal static bool Supported(string path)
        {
            return MediaFiles.Kind(path)!=MediaKind.None;
        }
        private object Shell { get { if(shell==null) shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); return shell; } }
        internal HoverItem Resolve(Point point)
        {
            var p=new Native.POINT {X=point.X,Y=point.Y};
            IntPtr sourceSurface=Native.WindowFromPoint(p);
            IntPtr root=Native.GetAncestor(sourceSurface,2);
            if (Trace) Diagnostic="root="+root+" "+Native.Class(root)+"\r\n";
            if(!Native.IsShellRoot(root)) return null;
            AutomationElement item=AutomationElement.FromPoint(new System.Windows.Point(point.X,point.Y));
            bool inView=false;
            AutomationElement candidate=null;
            IntPtr hoveredTab=IntPtr.Zero;
            for(int i=0;i<20 && item!=null;i++)
            {
                var info=item.Current;
                if(info.ClassName=="ShellTabWindowClass") hoveredTab=new IntPtr(info.NativeWindowHandle);
                if (Trace) Diagnostic+="element "+info.Name+" "+info.ClassName+" "+info.ControlType.ProgrammaticName+"\r\n";
                if(candidate==null && (info.ControlType==ControlType.ListItem || info.ControlType==ControlType.DataItem)) candidate=item;
                if(info.ClassName=="SHELLDLL_DefView" || info.ClassName=="DirectUIHWND" || info.ClassName=="SysListView32" ||
                   info.ClassName=="UIItemsView" || info.ClassName=="DUIListView") inView=true;
                if(info.NativeWindowHandle==root.ToInt64()) break;
                item=TreeWalker.ControlViewWalker.GetParent(item);
            }
            if(candidate==null || !inView) return null;
            var c=candidate.Current;
            var r=c.BoundingRectangle;
            if(c.IsOffscreen || r.IsEmpty || !r.Contains(point.X,point.Y)) return null;
            string name=c.Name;
            if(string.IsNullOrWhiteSpace(name)) return null;
            string rootClass=Native.Class(root);
            string path=(rootClass=="Progman" || rootClass=="WorkerW") ? ResolveDesktop(name) : ResolveExplorer(root,name,hoveredTab);
            if (Trace) Diagnostic+="path="+path+"\r\n";
            if(path==null) return null;
            return new HoverItem {Path=path,Root=root,Tab=hoveredTab,Surface=sourceSurface,Bounds=Rectangle.FromLTRB((int)r.Left,(int)r.Top,(int)r.Right,(int)r.Bottom)};
        }
        private string ResolveDesktop(string name)
        {
            object folder=null;
            try { folder=((dynamic)Shell).NameSpace(0); return FindInFolder(folder,name,true); }
            finally { Release(folder); }
        }
        private string ResolveExplorer(IntPtr root,string name,IntPtr hoveredTab)
        {
            return WithExplorer(root, hoveredTab, delegate(object window, IShellBrowserWindow browser)
            {
                object document = null, folder = null;
                try
                {
                    document=((dynamic)window).Document;
                    folder=((dynamic)document).Folder;
                    return FindUnique(folder,name);
                }
                finally { Release(folder); Release(document); }
            });
        }
        private T WithExplorer<T>(IntPtr root, IntPtr hoveredTab, Func<object,IShellBrowserWindow,T> read) where T : class
        {
            object windows=null;
            IntPtr activeTab=hoveredTab!=IntPtr.Zero ? hoveredTab : Native.FindWindowEx(root,IntPtr.Zero,"ShellTabWindowClass",null);
            if (Trace) Diagnostic+="activeTab="+activeTab+"\r\n";
            try
            {
                windows=((dynamic)Shell).Windows();
                int count=((dynamic)windows).Count;
                for(int i=0;i<count;i++)
                {
                    object window=null, browser=null;
                    try
                    {
                        window=((dynamic)windows).Item(i);
                        if(window==null) continue;
                        Guid id=new Guid("000214E2-0000-0000-C000-000000000046");
                        var service=window as IShellServiceProvider;
                        if(service==null || service.QueryService(ref id,ref id,out browser)<0) { if (Trace) Diagnostic+="no browser service\r\n"; continue; }
                        IntPtr hwnd;
                        if(((IShellBrowserWindow)browser).GetWindow(out hwnd)<0) continue;
                        if (Trace) Diagnostic+="browser hwnd="+hwnd+"\r\n";
                        // Windows 11 exposes one browser per tab. Match the visible tab, not the first folder with this HWND.
                        if(activeTab!=IntPtr.Zero ? hwnd!=activeTab : hwnd!=root) continue;
                        return read(window, (IShellBrowserWindow)browser);
                    }
                    catch(COMException e) { if (Trace) Diagnostic+=e.Message+"\r\n"; }
                    finally { Release(browser); Release(window); }
                }
            }
            finally { Release(windows); }
            return null;
        }
        private string FindUnique(object folder, string name)
        { return FindInFolder(folder, name, false); }

        private string FindInFolder(object folder, string name, bool desktop)
        {
            if (folder == null) return null;
            object self = null;
            string directory = null;
            try { self = ((dynamic)folder).Self; directory = (string)((dynamic)self).Path; }
            catch (COMException) { }
            finally { Release(self); }
            const uint showExtensions = 2; // SSF_SHOWEXTENSIONS and SHELLFLAGSTATE.fShowExtensions
            uint flags;
            SHGetSettings(out flags, showExtensions);
            string resolved = (desktop ? desktopCache : folderCache).Resolve(directory, name, delegate
            {
                var index = new FolderNameIndex();
                if (!desktop && !String.IsNullOrEmpty(directory) && Directory.Exists(directory) &&
                    !File.Exists(Path.Combine(directory, "desktop.ini")))
                {
                    try
                    {
                        foreach (string path in Directory.EnumerateFileSystemEntries(directory))
                        {
                            if (Cancelled != null && Cancelled()) throw new OperationCanceledException();
                            index.AddLocal(path);
                        }
                        if (index.Contains(name)) return index;
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    index = new FolderNameIndex();
                }
                object items = null;
                try
                {
                    items = ((dynamic)folder).Items();
                    int count = ((dynamic)items).Count;
                    for (int i = 0; i < count; i++)
                    {
                        if ((i & 15) == 0 && Cancelled != null && Cancelled()) throw new OperationCanceledException();
                        object item = null;
                        try
                        {
                            item = ((dynamic)items).Item(i);
                            string display = ((dynamic)item).Name, path = ((dynamic)item).Path;
                            bool valid = (bool)((dynamic)item).IsFileSystem && (Supported(path) || (bool)((dynamic)item).IsFolder);
                            index.AddItem(display, path, valid);
                        }
                        finally { Release(item); }
                    }
                }
                finally { Release(items); }
                return index;
            }, (flags & showExtensions) != 0, delegate(string candidate)
            {
                object match = null;
                try
                {
                    if (Cancelled != null && Cancelled()) throw new OperationCanceledException();
                    match = ((dynamic)folder).ParseName(Path.GetFileName(candidate));
                    return match == null ? null : (string)((dynamic)match).Name;
                }
                finally { Release(match); }
            });
            return Previewable(resolved) ? resolved : null;
        }
        internal static bool Previewable(string path)
        {
            return (Supported(path) && IsLocalFile(path)) || LocalDirectory(path);
        }

        // Skip hidden/system entries, links, offline files and placeholders
        // marked for recall on open or on data access when scanning folders.
        internal const FileAttributes SkipInFolder = FileAttributes.Offline | FileAttributes.ReparsePoint |
            FileAttributes.Hidden | FileAttributes.System | (FileAttributes)(0x40000 | 0x400000);

        internal static bool LocalDirectory(string path)
        {
            if (String.IsNullOrEmpty(path) || path.Length < 3 || path[1] != ':' || path[2] != '\\') return false;
            try
            {
                if (new DriveInfo(path.Substring(0, 3)).DriveType == DriveType.Network) return false;
                const FileAttributes flags = FileAttributes.Directory | SkipInFolder;
                return (File.GetAttributes(path) & flags) == FileAttributes.Directory;
            }
            catch (Exception) { return false; }
        }

        internal HoverItem Selected(IntPtr root)
        {
            var item = AutomationElement.FocusedElement;
            if (item == null || !Native.IsShellRoot(root)) return null;
            var info = item.Current;
            object selected;
            if ((info.ControlType != ControlType.ListItem && info.ControlType != ControlType.DataItem) ||
                !item.TryGetCurrentPattern(SelectionItemPattern.Pattern, out selected) ||
                !((SelectionItemPattern)selected).Current.IsSelected || info.IsOffscreen) return null;
            var rect = info.BoundingRectangle;
            if (rect.IsEmpty) return null;
            var result = Resolve(new Point((int)(rect.Left + rect.Width / 2), (int)(rect.Top + rect.Height / 2)));
            return result != null && result.Root == root ? result : null;
        }

        internal static bool IsLocalFile(string resolved, bool skipHidden = false)
        {
            if (String.IsNullOrEmpty(resolved) || resolved.StartsWith(@"\\", StringComparison.Ordinal)) return false;
            try
            {
                if (new DriveInfo(Path.GetPathRoot(resolved)).DriveType == DriveType.Network) return false;
                // Check only the matched path. A real directory named e.g. photos.zip
                // and online-only files must never be opened by a hover.
                const FileAttributes excluded = FileAttributes.Directory | FileAttributes.Offline |
                    (FileAttributes)(0x40000 | 0x400000);
                var file = new FileInfo(resolved);
                var attributes = file.Attributes;
                if ((attributes & excluded) != 0 || (skipHidden && (attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0)) return false;
                var kind = MediaFiles.Kind(resolved);
                return (kind != MediaKind.Audio && kind != MediaKind.Video) || file.Length > 0;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
        }
        private static void Release(object o) { if(o!=null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }
        public void Dispose() { desktopCache.Dispose(); folderCache.Dispose(); Release(shell); shell=null; }
    }
}
