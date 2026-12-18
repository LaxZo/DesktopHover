using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static Rectangle ViewBounds(PreviewWindow window)
        {
            return (Rectangle)Call(window, "ZoomedImageArea");
        }

        private static void ImageView()
        {
            string path = Path.Combine(output, "quarters.png");
            using (var bitmap = new Bitmap(641, 359))
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Red);
                g.FillRectangle(Brushes.Blue, 320, 0, 321, 180);
                g.FillRectangle(Brushes.Lime, 0, 180, 320, 179);
                g.FillRectangle(Brushes.Gold, 320, 180, 321, 179);
                bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            string original = Convert.ToBase64String(File.ReadAllBytes(path));
            var at = AtDisplay(300, 300);
            var settings = new AppSettings { Language = "en", AnimationsEnabled = false };
            using (var window = new PreviewWindow(true))
            {
                window.Configure(settings);
                window.ShowFile(path, at, Rectangle.Empty);
                Until(() => window.HasImage, 5000);
                var button = Field<ToolStripButton>(window, "rotateRightButton");
                var left = Field<ToolStripButton>(window, "rotateLeftButton");
                var label = Field<ToolStripLabel>(window, "zoomLabel");
                var pixels = Field<Bitmap>(window, "preview");
                var bounds = window.Bounds;
                Check(button.Visible && left.Visible && label.IsLink && button.AccessibleName.Contains("Ctrl+R") &&
                    left.ToolTipText.Contains("Ctrl+Shift+R"), "image view exposes both directions and the scale link");
                var corners = new[] { Color.Lime, Color.Gold, Color.Blue, Color.Red };
                for (int i = 0; i < 4; ++i)
                {
                    if (i == 0) button.PerformClick(); else PreviewKey(window, Keys.Control | Keys.R);
                    Rectangle area = ViewBounds(window);
                    Check(window.Bounds == bounds && Field<Rectangle>(window, "viewport").Contains(area) &&
                        (area.Height > area.Width) == (i % 2 == 0), "turn " + (i + 1) + " fits inside the original window");
                    using (var frame = new Bitmap(window.Width, window.Height))
                    {
                        window.DrawToBitmap(frame, new Rectangle(Point.Empty, frame.Size));
                        Check(frame.GetPixel(area.Left + 20, area.Top + 20).ToArgb() == corners[i].ToArgb(),
                            "turn " + (i + 1) + " paints the correct source corner");
                    }
                    Check(pixels == Field<Bitmap>(window, "preview") && pixels.Size == new Size(641, 359),
                        "turns leave decoded pixels untouched");
                }
                PreviewKey(window, Keys.Control | Keys.Shift | Keys.R);
                label.PerformClick();
                Check(label.Text == "100%" && ViewBounds(window).Size == new Size(359, 641),
                    "the scale link shows exact rotated dimensions including odd pixels");
                bool copied = false;
                Set(window, "writeImage", (Action<Image>)delegate(Image image)
                {
                    copied = image.Size == new Size(359, 641) && ((Bitmap)image).GetPixel(20, 20).B == 255;
                });
                Call(window, "RunFileAction", "copy_preview", path);
                Check(copied && pixels.GetPixel(20, 20).R == 255, "copy rotates a separate bitmap and keeps the full frame");
                settings.Language = "lv"; window.Configure(settings);
                window.ClientSize = new Size(630, 405); Pump(30);
                Check(button.AccessibleName.Contains("Pagriezt pa labi") && ViewBounds(window).Size == new Size(359, 641),
                    "language and size changes preserve actual size");
                RefreshAndWait(window);
                Check(label.Text == "100%" && ViewBounds(window).Size == new Size(359, 641) &&
                    Field<int>(window, "quarterTurns") == 3, "F5 restores orientation and actual size");
                label.PerformClick();
                Check(Field<bool>(window, "fitMode") && Field<Rectangle>(window, "viewport").Contains(ViewBounds(window)),
                    "second scale click fits the rotated image");
                left.PerformClick(); PreviewKey(window, Keys.NumPad1);
                Check(ViewBounds(window).Size == new Size(641, 359) && Field<int>(window, "quarterTurns") == 2,
                    "left button and numpad 1 work together");
                PreviewKey(window, Keys.D0);
                Call(window, "ChangeZoom", 4f);
                Set(window, "pan", new Point(60, -35));
                int before = ViewBounds(window).Width;
                button.PerformClick();
                Check(Math.Abs(before - ViewBounds(window).Height) <= 1 && Field<Point>(window, "pan") == new Point(35, 60),
                    "manual scale and the point at the center rotate together");
                Check(original == Convert.ToBase64String(File.ReadAllBytes(path)), "rotate, refresh and copy never write to the source file");

                string small = Path.Combine(output, "icon.png");
                using (var icon = new Bitmap(16, 11)) icon.Save(small, System.Drawing.Imaging.ImageFormat.Png);
                window.ShowFile(small, at, Rectangle.Empty);
                Until(() => window.HasImage, 5000);
                PreviewKey(window, Keys.D1);
                Check(ViewBounds(window).Size == new Size(16, 11) && label.Text == "100%",
                    "small icons reach actual size below the ordinary zoom minimum");
                PreviewKey(window, Keys.Add);
                Check(ViewBounds(window).Size == new Size(20, 14), "manual zoom from native size keeps the original aspect ratio");

                string near = Path.Combine(output, "near-native.png");
                using (var photo = new Bitmap(1601, 900)) photo.Save(near, System.Drawing.Imaging.ImageFormat.Png);
                window.ShowFile(near, at, Rectangle.Empty);
                Until(() => window.HasImage, 5000);
                PreviewKey(window, Keys.D1);
                Until(() => Field<Bitmap>(window, "preview").Width == 1601, 8000);
                Check(ViewBounds(window).Size == new Size(1601, 900), "native view decodes even the last pixel beyond the initial 1600");

                string tiff = Path.Combine(output, "rotate.tiff");
                WriteTiffPages(tiff, 2);
                window.ShowFile(tiff, at, Rectangle.Empty);
                Until(() => window.HasImage, 5000);
                Check(Field<int>(window, "quarterTurns") == 0 && Field<bool>(window, "fitMode"),
                    "a new file starts upright and fitted");
                button.PerformClick(); PreviewKey(window, Keys.D1);
                Until(() => Field<Bitmap>(window, "preview").Width == 2400, 8000);
                Check(ViewBounds(window).Size == new Size(600, 2400) && label.Text == "100%",
                    "a rotated TIFF requests full detail in source coordinates");
                PreviewKey(window, Keys.Right);
                Until(() => window.HasImage && !window.IsImageLoading, 5000);
                Check(ViewBounds(window).Size == new Size(600, 2420) && label.Text == "100%",
                    "the next TIFF page uses its own pixel dimensions and keeps the rotation");

                string pdf = Path.Combine(output, "rotate.pdf"); WritePdf(pdf);
                window.ShowFile(pdf, at, Rectangle.Empty);
                Until(() => !Field<bool>(window, "documentLoading") && window.HasImage, 16000);
                Check(button.Available && !label.IsLink, "PDFs can turn without advertising a native pixel size");
                button.PerformClick();
                PreviewKey(window, Keys.Control | Keys.G);
                PreviewKey(window, Keys.D1); PreviewKey(window, Keys.Control | Keys.R);
                Check(Field<int>(window, "quarterTurns") == 1 && Field<bool>(window, "fitMode"),
                    "image shortcuts stay out of the page input");
                PreviewKey(window, Keys.Escape); PreviewKey(window, Keys.Right);
                Until(() => !Field<bool>(window, "documentLoading") && window.HasImage, 16000);
                Check(Field<int>(window, "pageIndex") == 1 && ViewBounds(window).Height > ViewBounds(window).Width,
                    "the next PDF page keeps the chosen orientation");
                string text = Path.Combine(output, "rotate.txt"); File.WriteAllText(text, "Readable");
                window.ShowFile(text, at, Rectangle.Empty);
                Until(() => Field<object>(window, "textPreview") != null, 5000);
                Check(!button.Available && !left.Available && !label.Available, "text does not expose image controls");
            }
        }
    }
}
