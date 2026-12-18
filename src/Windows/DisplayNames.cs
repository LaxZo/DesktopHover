using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DesktopHover
{
    internal static class DisplayNames
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Device
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Label;
            public int Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplayDevices(string name, int device, ref Device result, int flags);

        internal static string Name(Screen screen)
        {
            var device = new Device { Size = Marshal.SizeOf(typeof(Device)) };
            try
            {
                if (EnumDisplayDevices(screen.DeviceName, 0, ref device, 1))
                {
                    string[] id = device.Id.Split('#');
                    if (id.Length > 2)
                    using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\DISPLAY\" +
                        id[1] + "\\" + id[2] + @"\Device Parameters"))
                    {
                        byte[] data = key == null ? null : key.GetValue("EDID") as byte[];
                        for (int i = 54; data != null && i < 126 && i + 18 <= data.Length; i += 18)
                            if (data[i] == 0 && data[i + 1] == 0 && data[i + 3] == 252)
                            {
                                string label = Encoding.ASCII.GetString(data, i + 5, 13).Trim('\0', ' ', '\r', '\n');
                                if (label.Length > 0) return label;
                            }
                    }
                }
            }
            catch (Exception) { /* Remote and virtual displays may not expose EDID. */ }
            return screen.DeviceName.Replace(@"\\.\", "");
        }

        internal static void Identify()
        {
            foreach (var screen in Screen.AllScreens)
            {
                var area = screen.WorkingArea;
                var panel = new Form { StartPosition = FormStartPosition.Manual, FormBorderStyle = FormBorderStyle.None,
                    ShowInTaskbar = false, TopMost = true, Bounds = new Rectangle(area.Left + 32, area.Top + 32, 400, 100),
                    BackColor = Brand.Surface, ForeColor = Brand.Text };
                panel.Controls.Add(new Label { Text = Name(screen) + "\n" + screen.DeviceName.Replace(@"\\.\", ""),
                    Font = new Font("Segoe UI", 17), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
                var timer = new Timer { Interval = 2400 };
                timer.Tick += delegate { panel.Close(); };
                panel.Disposed += delegate { timer.Dispose(); };
                panel.Show(); timer.Start();
            }
        }
    }
}
