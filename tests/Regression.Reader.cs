using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static void ReaderPreview()
        {
            string dir = Directory.CreateDirectory(Path.Combine(output, "reader")).FullName;
            string code = Path.Combine(dir, "gallery.js"), plain = Path.Combine(dir, "notes.txt");
            string markdown = Path.Combine(dir, "guide.md");
            string longRow = "\tconst photo = \"" + new string('a', 920) + "Fjord.png\";";
            string js = "function showGallery() {\r\n" + longRow + "\r\n\treturn photo;\r\n}";
            File.WriteAllText(code, js);
            File.WriteAllText(plain, String.Join("\r\n", Enumerable.Repeat(
                "Daugava pie Rīgas. " + new string('x', 135) + " blue river near the sea.", 330)));
            File.WriteAllText(markdown, "# Gallery\r\n\r\nA **small** gallery of photographs.\r\n~~~\r\n\tshowGallery();\r\n~~~");
            var hover = TextPreviewContent.Load(code);
            var pin = TextPreviewContent.Load(code, pinned: true);
            Check(hover.Truncated && hover.Lines[1].Text.Length == 500 && !pin.Truncated &&
                pin.Lines[1].Text.Contains("Fjord.png") && pin.LoadedBytes == pin.FileBytes,
                "pinned source retains long lines without increasing the hover limit");
            string bounded = Path.Combine(output, "limited.txt");
            File.WriteAllText(bounded, "\t" + new string('z',4091) + "\U0001F331more\r\nā", Encoding.Unicode);
            var limit = TextPreviewContent.Load(bounded, pinned: true);
            Check(limit.Truncated && limit.Lines[0].Text.Length == 4095 && limit.LoadedBytes == limit.FileBytes - 12,
                "bounded UTF-16 counts original tab and BOM bytes and does not split a surrogate pair");
            using (var window = new PreviewWindow(true))
            {
                var settings = new AppSettings { Language = "en", AnimationsEnabled = false };
                window.Configure(settings);
                string copied = null;
                // Exercise both commands without reading or replacing the system clipboard.
                Set(window, "writeClipboard", (Action<string>)(text => copied = text));
                window.PinFile(new HoverItem { Path = code }, null);
                Func<TextPreviewContent> doc = () => Field<TextPreviewContent>(window, "textPreview");
                Until(() => doc() != null && Field<object>(window, "folderTask") == null, 5000);
                window.ClientSize = new Size(620, 420); Pump(80);
                var wrap = Field<ToolStripButton>(window, "wrapButton");
                var copy = Field<ToolStripButton>(window, "copyButton");
                var horizontal = Field<HScrollBar>(window, "textHorizontal");
                var vertical = Field<VScrollBar>(window, "textVertical");
                Check(horizontal.Visible && !wrap.Checked && !copy.Enabled && doc().RowCount == 4,
                    "code opens unwrapped with a horizontal scrollbar");
                PreviewKey(window, Keys.Right);
                Check(horizontal.Value > 0, "arrow keys scroll code horizontally");
                PreviewKey(window, Keys.Control | Keys.F);
                Field<TextBox>(window,"findText").Text = "Fjord";
                Check(horizontal.Value > 1000 && Field<ToolStripLabel>(window, "findCount").Text == "1 / 1",
                    "search reveals the match beyond the original 500 columns");
                Snapshot(window, "reader-search.png");
                PreviewKey(window, Keys.Escape);
                int left = horizontal.Value;
                RefreshAndWait(window);
                Check(horizontal.Value == left, "F5 restores horizontal position");
                PreviewKey(window, Keys.Alt | Keys.Z);
                Check(wrap.Checked && !horizontal.Visible && doc().RowCount > 4, "Alt+Z reflows source lines");
                PreviewKey(window, Keys.Control | Keys.A);
                PreviewKey(window, Keys.Control | Keys.C);
                Check(copy.Enabled && copied == js, "Ctrl+A and Ctrl+C preserve tabs, indentation and original line breaks");
                copied = null;
                window.ClientSize = new Size(540, 385); Pump(50);
                copy.PerformClick();
                Check(copied == js, "copy button uses source positions after reflow");
                RefreshAndWait(window);
                Check(wrap.Checked && !copy.Enabled && !horizontal.Visible, "refresh preserves wrapping and clears stale selection");
                PreviewKey(window, Keys.Control | Keys.Home);
                var area = Field<Rectangle>(window, "imageArea");
                int x = area.Left + Field<int>(window, "textGutterWidth") + (int)Call(window, "Px", 10);
                int y = area.Top + (int)Call(window, "Px", 8) + Field<int>(window, "textLineHeight") / 2;
                int width = (int)Call(window, "LineX", doc().Lines[0], 8);
                Call(window, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, x + width, y, 0));
                Call(window, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, x, y, 0));
                Call(window, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
                copy.PerformClick(); Check(copied == "function", "reverse drag selects the intended characters");
                Call(window, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 2, x + width / 2, y, 0));
                Check((string)Call(window, "SelectedText") == "function", "double-click selects an identifier");
                PreviewKey(window, Keys.Control | Keys.F);
                Check(Field<TextBox>(window,"findText").Text == "function" &&
                    Field<ToolStripLabel>(window, "findCount").Text == "1 / 1", "Ctrl+F searches a selected identifier");
                PreviewKey(window, Keys.Escape);
                PreviewKey(window, Keys.Shift | Keys.Right);
                Check((string)Call(window, "SelectedText") == "function ", "Shift+Right extends the selection");
                Snapshot(window, "reader-wrap.png");
                var second = doc().Lines[1];
                var third = doc().Lines[2];
                Check(second.SourceRow == third.SourceRow && third.SourceOffset > 0, "wrapped code rows share the original line");
                int rowHeight = Field<int>(window, "textLineHeight");
                int to = third.SourceOffset + 5;
                int nextX = x + (int)Call(window, "LineX", third, to);
                Call(window, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, x, y + rowHeight, 0));
                Call(window, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, nextX, y + 2 * rowHeight, 0));
                Check((string)Call(window, "SelectedText") == longRow.Substring(0, to - 3),
                    "selection across visual rows copies no artificial line break");
                wrap.PerformClick();
                Check(horizontal.Visible && !wrap.Checked, "wrap button restores horizontal scrolling");
                window.ShowFile(plain, AtDisplay(300, 300), Rectangle.Empty);
                Until(() => doc() != null, 5000);
                Check(wrap.Checked && vertical.Visible && !copy.Enabled && doc().LoadedLines == 300 &&
                    doc().LoadedBytes < doc().FileBytes && Field<string>(window,"description").Contains(" / "),
                    "plain text wraps by default and reports the loaded portion");
                int visualRows = doc().RowCount;
                vertical.Value = 20;
                Check(Field<int>(window, "textOffset") == 20, "dragging the vertical scrollbar changes the first visible row");
                PreviewKey(window, Keys.Control | Keys.End);
                Check(Field<int>(window, "textOffset") == visualRows - Field<int>(window, "textVisibleLines"),
                    "Ctrl+End shows the last loaded line");
                PreviewKey(window, Keys.Control | Keys.F);
                Field<TextBox>(window, "findText").Text = "blue river";
                PreviewKey(window, Keys.F3);
                window.ClientSize = new Size(880, 500);
                Check(Field<ToolStripLabel>(window,"findCount").Text == "2 / 300" && doc().RowCount < visualRows,
                    "resizing preserves logical matches and shortens the visible line list");
                PreviewKey(window, Keys.Escape);
                settings.Language = "lv"; settings.Theme = "light"; window.Configure(settings);
                Check(wrap.AccessibleName.Contains("Aplauzt") && copy.AccessibleName.Contains("Kopēt"),
                    "reader toolbar switches language with the open preview");
                Snapshot(window, "reader-light-lv.png");
                window.ShowFile(markdown, AtDisplay(300, 300), Rectangle.Empty);
                Until(() => doc() != null, 5000);
                PreviewKey(window, Keys.Control | Keys.A); PreviewKey(window, Keys.Control | Keys.C);
                Check(copied == "Gallery\r\n\r\nA **small** gallery of photographs.\r\n\tshowGallery();",
                    "Markdown copies displayed blocks and preserves code tabs");
                File.WriteAllText(bounded, new string('a', 4090) + "needle" + "tail");
                window.ShowFile(bounded, AtDisplay(300, 300), Rectangle.Empty);
                Until(() => doc() != null, 5000);
                PreviewKey(window, Keys.Alt | Keys.Z);
                PreviewKey(window, Keys.Control | Keys.F);
                Field<TextBox>(window, "findText").Text = "needle";
                Check(horizontal.Value > 10000 && Field<ToolStripLabel>(window, "findCount").Text == "1 / 1" &&
                    Field<string>(window, "description").Contains(" / "), "a match at the 4096-column cap remains reachable");
                PreviewKey(window, Keys.Escape);
                File.WriteAllText(markdown, "~~~");
                window.ShowFile(markdown, AtDisplay(300, 300), Rectangle.Empty);
                Until(() => doc() != null, 5000);
                PreviewKey(window, Keys.Control | Keys.A);
                Check(!copy.Visible && !horizontal.Visible, "a Markdown file with no visible blocks has no stale selection");
                window.ClearPreview();
                Check(!horizontal.Visible && !vertical.Visible && (string)Call(window, "SelectedText") == "",
                    "closing the preview clears the selectable text");
            }
        }
    }
}
