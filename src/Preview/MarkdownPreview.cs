using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace DesktopHover
{
    internal sealed partial class TextPreviewContent
    {
        internal bool IsMarkdown { get { return LanguageName == "Markdown"; } }
        private static readonly Regex listMarker = new Regex(@"^(\s*)([-+*]|\d{1,9}[.)])\s+", RegexOptions.CultureInvariant);

        private void FormatMarkdown()
        {
            var blocks = new List<TextPreviewLine>();
            char fence = '\0'; int fenceLength = 0;
            foreach (var source in Lines)
            {
                string value = source.Text.TrimStart();
                char first = value.Length == 0 ? '\0' : value[0];
                int n = 0; while (n < value.Length && value[n] == first) n++;
                if ((first == 96 || first == '~') && n >= 3 && source.Text.Length - value.Length <= 3)
                {
                    if (fence == '\0') { fence = first; fenceLength = n; continue; }
                    if (first == fence && n >= fenceLength && value.Substring(n).Trim().Length == 0) { fence = '\0'; continue; }
                }
                var line = new TextPreviewLine { Text = source.Text, CodeBlock = fence != '\0', SourceRow = blocks.Count };
                if (line.CodeBlock) line.Tabs = source.Tabs;
                if (!line.CodeBlock)
                {
                    if (first == '#' && n <= 6 && (n == value.Length || value[n] == ' '))
                    { line.Heading = n; line.Text = Regex.Replace(value.Substring(n).Trim(), @"\s+#+$", ""); }
                    else
                    {
                        var marker = listMarker.Match(source.Text);
                        if (marker.Success)
                        {
                            string prefix = marker.Groups[2].Value;
                            line.ListItem = true;
                            line.Text = marker.Groups[1].Value + (Char.IsDigit(prefix[0]) ? prefix : "•") + " " + source.Text.Substring(marker.Length);
                        }
                    }
                }
                blocks.Add(line);
            }
            Lines = blocks.ToArray();
        }
    }

    public sealed partial class PreviewWindow
    {
        private Font MarkdownFont(int heading)
        {
            return new Font("Segoe UI", Px(heading == 1 ? 21 : heading == 2 ? 18 : heading > 0 ? 16 : 14),
                heading > 0 ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }
        private const TextFormatFlags MarkdownFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
            TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping;

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern bool GetTextExtentExPointW(IntPtr dc, string text, int length, int maximum,
            out int fit, [Out] int[] extents, out Size size);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);

        // One GDI call per paragraph supplies cumulative widths. Keep them until
        // the font scale changes so resizing needs only a linear pass over text.
        private int[][] MeasureLines(TextPreviewLine[] source)
        {
            var widths = new int[source.Length][];
            var fonts = new IntPtr[8];
            using (var graphics = CreateGraphics())
            {
                IntPtr dc = graphics.GetHdc();
                try
                {
                    for (int i = 0; i < source.Length; i++)
                    {
                        var block = source[i];
                        if (block.Text.Length == 0 || (block.CodeBlock && !interactive)) continue;
                        int h = !textPreview.IsMarkdown || block.CodeBlock ? 7 : block.Heading;
                        if (fonts[h] == IntPtr.Zero)
                        {
                            if (h == 7) fonts[h] = codeFont.ToHfont();
                            else using (var font = MarkdownFont(h)) fonts[h] = font.ToHfont();
                        }
                        IntPtr previous = SelectObject(dc, fonts[h]);
                        try
                        {
                            int length = block.Text.Length, fit;
                            Size size;
                            var dx = new int[length];
                            if (GetTextExtentExPointW(dc, block.Text, length, Int32.MaxValue, out fit, dx, out size) &&
                                fit == length) widths[i] = dx;
                        }
                        finally { SelectObject(dc, previous); }
                    }
                }
                finally
                {
                    graphics.ReleaseHdc(dc);
                    foreach (IntPtr font in fonts) if (font != IntPtr.Zero) DeleteObject(font);
                }
            }
            return widths;
        }

        private bool LayoutLines(int width, bool wrap)
        {
            if (textPreview.LayoutWidth == width && textPreview.LayoutScale == scale && textPreview.Wrapped == wrap) return false;
            if (textPreview.LineExtents == null || textPreview.LayoutScale != scale)
                textPreview.LineExtents = MeasureLines(textPreview.SourceLines);
            textPreview.LayoutWidth = width; textPreview.LayoutScale = scale; textPreview.Wrapped = wrap;
            var rows = new List<TextPreviewLine>();
            textPreview.OverflowWidth = 0;
            foreach (var block in textPreview.SourceLines)
            {
                int inset = textPreview.IsMarkdown ? Px(block.ListItem ? 56 : 32) : textGutterWidth + Px(20);
                int available = Math.Max(Px(50), width - inset);
                int[] dx = textPreview.LineExtents[block.SourceRow];
                if (dx == null || dx[dx.Length - 1] <= available || !wrap)
                {
                    if (dx != null) textPreview.OverflowWidth = Math.Max(textPreview.OverflowWidth, dx[dx.Length - 1] - available);
                    rows.Add(block); continue;
                }
                string text = block.Text;
                for (int start = 0; start < text.Length; )
                {
                    int limit = available + (start == 0 ? 0 : dx[start - 1]);
                    int end = start + 1;
                    while (end < text.Length && dx[end] <= limit) end++;
                    if (end < text.Length)
                    {
                        int space = text.LastIndexOf(' ', end, end - start);
                        if (space > start && textPreview.IsMarkdown && !block.CodeBlock) end = space;
                        else if (space > start && space < end) end = space + 1;
                        else if (Char.IsSurrogatePair(text, end - 1)) end += end > start + 1 ? -1 : 1;
                    }
                    rows.Add(new TextPreviewLine { Text = text.Substring(start, end - start), Heading = block.Heading,
                        ListItem = block.ListItem, CodeBlock = block.CodeBlock, SourceRow = block.SourceRow, SourceOffset = start });
                    start = end;
                    if (textPreview.IsMarkdown && !block.CodeBlock)
                        while (start < text.Length && Char.IsWhiteSpace(text[start])) start++;
                }
            }
            textPreview.Lines = rows.ToArray(); return true;
        }
        private void PaintMarkdown(Graphics g)
        {
            using (var background = new SolidBrush(Brand.EditorGutter))
            {
                for (int i = 0; i < textVisibleLines && i + textOffset < textPreview.RowCount; i++)
                {
                    int row = i + textOffset; var line = textPreview.Lines[row];
                    int y = imageArea.Top + Px(8) + i * textLineHeight;
                    int x = imageArea.Left + Px(line.ListItem ? 32 : 16);
                    if (line.CodeBlock) g.FillRectangle(background, imageArea.Left + Px(6), y, imageArea.Width - Px(12), textLineHeight);
                    var bounds = new Rectangle(x,y,Math.Max(1,imageArea.Right - x - Px(8)),textLineHeight);
                    using (Font body = MarkdownFont(line.Heading))
                    {
                        Font font = line.CodeBlock ? codeFont : body;
                        if (!PaintFoundText(g,row,0,line.Text,font,bounds))
                            TextRenderer.DrawText(g,line.Text,font,bounds,line.Heading > 0 ? Brand.AccentHover : Brand.Text,MarkdownFlags);
                    }
                }
            }
        }
    }
}
