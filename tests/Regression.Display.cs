using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        internal static Screen TestDisplay;
        private static void SelectDisplay()
        {
            string target = Environment.GetEnvironmentVariable("DESKTOPHOVER_TEST_DISPLAY");
            TestDisplay = String.IsNullOrEmpty(target) ? Screen.PrimaryScreen :
                Screen.AllScreens.SingleOrDefault(s => DisplayNames.Name(s).IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    s.DeviceName.Equals(target, StringComparison.OrdinalIgnoreCase));
            if (TestDisplay == null) throw new InvalidOperationException("Display not connected: " + target);
            Console.WriteLine("Running on " + DisplayNames.Name(TestDisplay) + " " + TestDisplay.DeviceName + " " + TestDisplay.Bounds);
        }

        internal static Point AtDisplay(int x, int y)
        { return new Point(TestDisplay.Bounds.Left + x, TestDisplay.Bounds.Top + y); }
    }
}
