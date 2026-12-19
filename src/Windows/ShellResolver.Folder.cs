using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace DesktopHover
{
    internal sealed partial class ShellResolver
    {
        // Only the methods used below have callable signatures. Earlier slots
        // follow the order of the native IUnknown interfaces in ShObjIdl_core.h.
        [ComImport, Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFolderView
        {
            void GetCurrentViewMode();
            void SetCurrentViewMode();
            void GetFolder();
            void Item();
            void ItemCount();
            [PreserveSig] int Items(uint flags, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemArray items);
        }

        [ComImport, Guid("B63EA76D-1F85-456F-A19C-48159EFA858B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemArray
        {
            void BindToHandler();
            void GetPropertyStore();
            void GetPropertyDescriptionList();
            void GetAttributes();
            [PreserveSig] int GetCount(out uint count);
            [PreserveSig] int GetItemAt(uint index, out IShellItem item);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler();
            void GetParent();
            [PreserveSig] int GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        }

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int StrCmpLogicalW(string first, string second);
        internal static readonly IComparer<string> NameOrder = Comparer<string>.Create(StrCmpLogicalW);

        private static List<string> ViewOrder(IShellBrowserWindow browser, CancellationToken token)
        {
            const uint allInViewOrder = 0x80000002; // SVGIO_ALLVIEW | SVGIO_FLAG_VIEWORDER
            const uint fileSystemPath = 0x80058000; // SIGDN_FILESYSPATH
            object view = null;
            IShellItemArray items = null;
            try
            {
                if (browser.QueryActiveShellView(out view) < 0) return null;
                var folder = view as IFolderView;
                Guid iid = typeof(IShellItemArray).GUID;
                if (folder == null || folder.Items(allInViewOrder, ref iid, out items) < 0 || items == null) return null;
                uint count;
                if (items.GetCount(out count) < 0) return null;
                var paths = new List<string>();
                for (uint i = 0; i < count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    IShellItem item = null;
                    try
                    {
                        string path;
                        if (items.GetItemAt(i, out item) >= 0 && item != null &&
                            item.GetDisplayName(fileSystemPath, out path) >= 0 && !String.IsNullOrEmpty(path))
                            paths.Add(path);
                    }
                    finally { Release(item); }
                }
                return paths;
            }
            finally { Release(items); Release(view); }
        }

        internal string[] FolderFiles(HoverItem origin, AppSettings settings, CancellationToken token)
        {
            if (!settings.Allows(origin.Path)) return new string[0];
            string directory = Path.GetDirectoryName(origin.Path);
            if (String.IsNullOrEmpty(directory) || directory.StartsWith(@"\\", StringComparison.Ordinal) ||
                new DriveInfo(Path.GetPathRoot(directory)).DriveType == DriveType.Network) return new string[0];

            List<string> view = null;
            if (origin.Root != IntPtr.Zero && Native.IsShellRoot(origin.Root) &&
                Native.Class(origin.Root) != "Progman" && Native.Class(origin.Root) != "WorkerW")
            {
                try { view = WithExplorer(origin.Root, origin.Tab, (window, browser) => ViewOrder(browser, token)); }
                catch (COMException) { }
            }
            // The tab may have moved on. Never borrow another folder's order or
            // browse outside the pinned file's directory in a merged/search view.
            bool ordered = view != null && view.Exists(path => String.Equals(path, origin.Path, StringComparison.OrdinalIgnoreCase));
            IEnumerable<string> paths = ordered ? (IEnumerable<string>)view : Directory.EnumerateFiles(directory);
            var files = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in paths)
            {
                token.ThrowIfCancellationRequested();
                if (ordered && !String.Equals(Path.GetDirectoryName(path), directory, StringComparison.OrdinalIgnoreCase)) continue;
                if (!seen.Add(path) || !Supported(path) || !settings.Allows(path)) continue;
                if (!IsLocalFile(path, !ordered && !String.Equals(origin.Path, path, StringComparison.OrdinalIgnoreCase))) continue;
                files.Add(path);
            }
            if (!ordered) files.Sort((a,b) => StrCmpLogicalW(Path.GetFileName(a), Path.GetFileName(b)));
            return files.ToArray();
        }
    }
}
