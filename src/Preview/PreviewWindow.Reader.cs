using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private ToolStripButton wrapButton, copyButton;
        private HScrollBar textHorizontal;
        private VScrollBar textVertical;
        private bool? wrapOverride;
        private int textLeft;
        private bool HasReader { get { return interactive && textPreview != null && !HasTable && textPreview.SourceLines.Length > 0; } }
        private bool WrapLines { get { return wrapOverride ?? !textPreview.IsCode; } }

        private void InitializeReader()
        {
            wrapButton = AddAction("↵", "wrap_lines", ToggleWrap);
            copyButton = AddAction("⧉", "copy_selection", CopySelection);
            textHorizontal = new HScrollBar { Visible = false, TabStop = false };
            textVertical = new VScrollBar { Visible = false, TabStop = false };
            Controls.Add(textHorizontal); Controls.Add(textVertical);
            UiDrawing.BindNativeTheme(textHorizontal); UiDrawing.BindNativeTheme(textVertical);
            textHorizontal.ValueChanged += delegate
            {
                if (!arrangingInteractive && HasReader) ScrollReader(textOffset, textHorizontal.Value);
            };
            textVertical.ValueChanged += delegate
            {
                if (!arrangingInteractive && HasReader) ScrollReader(textVertical.Value, textLeft);
            };
        }

        private void UpdateReaderButtons()
        {
            wrapButton.Visible = copyButton.Visible = HasReader;
            if (!HasReader) return;
            wrapButton.Checked = WrapLines;
            wrapButton.AccessibleName = wrapButton.ToolTipText = L10n.Text(language, "wrap_lines") + " (Alt+Z)";
            copyButton.AccessibleName = copyButton.ToolTipText = L10n.Text(language, "copy_selection") + " (Ctrl+C)";
            copyButton.Enabled = HasSelection;
        }

        private void ToggleWrap()
        {
            if (!HasReader) return;
            wrapOverride = !WrapLines;
            textLeft = 0;
            LayoutInteractive();
        }

        private void ClearReader()
        {
            if (!interactive || textVertical == null) return;
            EndSelection();
            selectionAnchor = selectionEnd = Point.Empty;
            textLeft = 0;
            if (!refreshing) wrapOverride = null;
            textVertical.Visible = textHorizontal.Visible = false;
        }

        private void LayoutReader()
        {
            var doc = textPreview;
            textLineHeight = Px(doc.IsMarkdown ? 30 : 21);
            textGutterWidth = doc.IsMarkdown ? 0 : Math.Max(Px(38),
                TextRenderer.MeasureText(Math.Max(1, doc.SourceLines.Length).ToString(CultureInfo.InvariantCulture), codeFont).Width + Px(20));

            int barWidth = SystemInformation.VerticalScrollBarWidth, barHeight = SystemInformation.HorizontalScrollBarHeight;
            int height = imageArea.Height - Px(16);
            int fullRows = Math.Max(1, height / textLineHeight);
            bool vertical = doc.SourceLines.Length > fullRows;
            // Keep the first visible source position stable even when a scrollbar
            // changes the number of characters that fit on a line.
            var anchor = textOffset > 0 && textOffset < doc.Lines.Length ? doc.Lines[textOffset] : null;
            bool reflow = LayoutLines(imageArea.Width - (vertical ? barWidth : 0), WrapLines);
            if (!vertical && doc.RowCount > Math.Max(1, (height - (doc.OverflowWidth > 0 ? barHeight : 0)) / textLineHeight))
            {
                vertical = true;
                reflow |= LayoutLines(imageArea.Width - barWidth, WrapLines);
            }
            if (anchor != null && reflow) textOffset = VisualRow(anchor.SourceRow, anchor.SourceOffset);
            bool horizontal = doc.OverflowWidth > 0;
            if (vertical) imageArea.Width = Math.Max(1, imageArea.Width - barWidth);
            if (horizontal) imageArea.Height = Math.Max(1, imageArea.Height - barHeight);
            textVisibleLines = Math.Max(1, (imageArea.Height - Px(16)) / textLineHeight);
            textVertical.SetBounds(imageArea.Right, imageArea.Top, barWidth, imageArea.Height);
            textHorizontal.SetBounds(imageArea.Left + textGutterWidth, imageArea.Bottom,
                Math.Max(1, imageArea.Width - textGutterWidth), barHeight);
            textVertical.SmallChange = 1;
            textVertical.LargeChange = textVisibleLines;
            textVertical.Maximum = Math.Max(0, doc.RowCount - 1);
            int pageWidth = Math.Max(1, imageArea.Width - textGutterWidth - Px(20));
            textHorizontal.LargeChange = pageWidth;
            textHorizontal.SmallChange = Px(40);
            textHorizontal.Maximum = doc.OverflowWidth + pageWidth - 1;
            textHorizontal.Visible = horizontal; textVertical.Visible = vertical;
            ScrollReader(textOffset, textLeft);
            if (reflow && findOpen && matchIndex >= 0) StepMatch(0);
        }

        private int VisualRow(int sourceRow, int column)
        {
            return Math.Max(0, Array.FindLastIndex(textPreview.Lines, line =>
                line.SourceRow < sourceRow || (line.SourceRow == sourceRow && line.SourceOffset <= column)));
        }

        private void ScrollReader(int top, int left)
        {
            textOffset = Math.Max(0, Math.Min(textPreview.RowCount - textVisibleLines, top));
            textLeft = Math.Max(0, Math.Min(textPreview.OverflowWidth, left));
            if (textVertical.Value != textOffset) textVertical.Value = textOffset;
            if (textHorizontal.Value != textLeft) textHorizontal.Value = textLeft;
            Invalidate(imageArea);
        }

        private int LineInset(TextPreviewLine line)
        {
            return textPreview.IsMarkdown ? Px(line.ListItem ? 32 : 16) : textGutterWidth + Px(10);
        }

        private int LineX(TextPreviewLine line, int column)
        {
            int[] dx = textPreview.LineExtents[line.SourceRow];
            if (dx == null || column <= line.SourceOffset) return 0;
            return dx[Math.Min(column, dx.Length) - 1] - (line.SourceOffset == 0 ? 0 : dx[line.SourceOffset - 1]);
        }

        private void RevealText(int row, int column, int length)
        {
            int top = textOffset, left = textLeft;
            if (row < top || row >= top + textVisibleLines) top = row - textVisibleLines / 2;
            if (textPreview.OverflowWidth > 0)
            {
                var line = textPreview.Lines[row];
                int x = LineX(line, column), end = LineX(line, column + length);
                int page = imageArea.Width - LineInset(line) - Px(10);
                if (x < left || end > left + page)
                    left = Math.Max(0, x - Math.Max(0, (page - (end - x)) / 2));
            }
            ScrollReader(top, left);
        }

        private void PaintReader(Graphics g)
        {
            if (!textPreview.IsMarkdown)
                using (var gutter = new SolidBrush(Brand.EditorGutter))
                    g.FillRectangle(gutter, imageArea.Left, imageArea.Top, textGutterWidth, imageArea.Height);
            for (int i = 0; i < textVisibleLines && i + textOffset < textPreview.RowCount; i++)
            {
                int row = i + textOffset;
                var line = textPreview.Lines[row];
                int y = imageArea.Top + Px(8) + i * textLineHeight;
                if (!textPreview.IsMarkdown && line.SourceOffset == 0)
                    TextRenderer.DrawText(g, (line.SourceRow + 1).ToString(CultureInfo.InvariantCulture), codeFont,
                        new Rectangle(imageArea.Left, y, textGutterWidth - Px(9), textLineHeight),
                        Brand.EditorLineNumber, MarkdownFlags | TextFormatFlags.Right);
                if (line.CodeBlock)
                    using (var background = new SolidBrush(Brand.EditorGutter))
                        g.FillRectangle(background, imageArea.Left + Px(6), y, imageArea.Width - Px(12), textLineHeight);
                int left = imageArea.Left + LineInset(line);
                var state = g.Save();
                try
                {
                    g.IntersectClip(new Rectangle(left, y, Math.Max(1, imageArea.Right - left - Px(5)), textLineHeight));
                    var bounds = new Rectangle(left - textLeft, y, Math.Max(1, imageArea.Right - left + textLeft), textLineHeight);
                    using (Font body = textPreview.IsMarkdown && !line.CodeBlock ? MarkdownFont(line.Heading) : null)
                    {
                        Font font = body ?? codeFont;
                        if (textPreview.IsCode) PaintSyntax(g, line, bounds);
                        else TextRenderer.DrawText(g, line.Text, font, bounds, line.Heading > 0 ? Brand.AccentHover : Brand.Text, MarkdownFlags);
                        PaintSelection(g, line, font, bounds);
                        PaintFoundText(g, row, 0, line.Text, font, bounds);
                    }
                }
                finally { g.Restore(state); }
            }
        }

        private void PaintSyntax(Graphics g, TextPreviewLine line, Rectangle bounds)
        {
            var source = textPreview.SourceLines[line.SourceRow];
            int start = line.SourceOffset, end = start + line.Text.Length;
            foreach (var span in source.Spans)
            {
                if (span.Start + span.Length <= start) continue;
                if (span.Start >= end) break;
                if (span.Start > start) PaintRun(g, line, bounds, start, span.Start, TextTokenKind.Plain);
                start = Math.Max(start, span.Start);
                int next = Math.Min(end, span.Start + span.Length);
                PaintRun(g, line, bounds, start, next, span.Kind);
                start = next;
            }
            if (start < end) PaintRun(g, line, bounds, start, end, TextTokenKind.Plain);
        }

        private void PaintRun(Graphics g, TextPreviewLine line, Rectangle bounds, int start, int end, TextTokenKind kind)
        {
            int x = bounds.Left + LineX(line, start);
            if (x >= bounds.Right || bounds.Left + LineX(line, end) <= imageArea.Left + textGutterWidth) return;
            TextRenderer.DrawText(g, line.Text.Substring(start - line.SourceOffset, end - start), codeFont,
                new Rectangle(x, bounds.Top, bounds.Right - x, bounds.Height), Brand.SyntaxColor(kind), MarkdownFlags);
        }
    }
}
