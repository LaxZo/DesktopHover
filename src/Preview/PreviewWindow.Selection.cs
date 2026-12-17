using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        // X is the column in the unwrapped line, Y is the logical row. Neither
        // changes when the window is resized or a long line is wrapped.
        private Point selectionAnchor, selectionEnd, dragPoint;
        private bool selecting;
        private Timer selectionTimer;
        private Action<string> writeClipboard = Clipboard.SetText;
        private bool HasSelection { get { return selectionAnchor != selectionEnd; } }
        private bool ForwardSelection
        {
            get { return selectionAnchor.Y < selectionEnd.Y ||
                (selectionAnchor.Y == selectionEnd.Y && selectionAnchor.X <= selectionEnd.X); }
        }

        private void SetSelection(Point from, Point to)
        {
            selectionAnchor = from; selectionEnd = to;
            copyButton.Enabled = HasSelection;
            Invalidate(imageArea);
        }

        private Point HitText(Point location)
        {
            int index = textOffset + (int)Math.Floor((location.Y - imageArea.Top - Px(8)) / (double)textLineHeight);
            if (index < 0) return Point.Empty;
            if (index >= textPreview.RowCount)
            {
                int lastRow = textPreview.SourceLines.Length - 1;
                return new Point(textPreview.SourceLines[lastRow].Text.Length, lastRow);
            }
            var line = textPreview.Lines[index];
            int x = location.X - imageArea.Left - LineInset(line) + textLeft;
            int first = line.SourceOffset, last = first + line.Text.Length;
            while (first < last)
            {
                int mid = (first + last) / 2;
                if (x * 2 < LineX(line, mid) + LineX(line, mid + 1)) last = mid;
                else first = mid + 1;
            }
            if (first > line.SourceOffset && Char.IsSurrogatePair(textPreview.SourceLines[line.SourceRow].Text, first - 1)) first++;
            return new Point(first, line.SourceRow);
        }

        private void BeginSelection(Point location, bool word)
        {
            ActiveControl = null; Focus();
            Point hit = HitText(location);
            if (word)
            {
                string text = textPreview.SourceLines[hit.Y].Text;
                int start = hit.X, end = start;
                if (start < text.Length)
                {
                    if (WordCharacter(text[start]))
                    {
                        while (start > 0 && WordCharacter(text[start - 1])) start--;
                        while (end < text.Length && WordCharacter(text[end])) end++;
                    }
                    else end += Char.IsSurrogatePair(text, start) ? 2 : 1;
                }
                SetSelection(new Point(start, hit.Y), new Point(end, hit.Y));
                return;
            }
            SetSelection((ModifierKeys & Keys.Shift) != 0 ? selectionAnchor : hit, hit);
            selecting = true; Capture = true;
        }

        private static bool WordCharacter(char c) { return Char.IsLetterOrDigit(c) || c == '_'; }

        private void DragSelection(Point location)
        {
            dragPoint = location;
            SetSelection(selectionAnchor, HitText(location));
            if (imageArea.Contains(location))
            {
                if (selectionTimer != null) selectionTimer.Stop();
                return;
            }
            if (selectionTimer == null)
            {
                selectionTimer = new Timer { Interval = 65 };
                selectionTimer.Tick += delegate
                {
                    if (!selecting || !HasReader) { EndSelection(); return; }
                    int rows = dragPoint.Y < imageArea.Top ? -1 : dragPoint.Y >= imageArea.Bottom ? 1 : 0;
                    int columns = dragPoint.X < imageArea.Left ? -1 : dragPoint.X >= imageArea.Right ? 1 : 0;
                    ScrollReader(textOffset + rows, textLeft + columns * Px(26));
                    SetSelection(selectionAnchor, HitText(dragPoint));
                };
            }
            selectionTimer.Start();
        }

        private void EndSelection()
        {
            if (!selecting) return;
            selecting = false;
            if (selectionTimer != null) selectionTimer.Stop();
            Capture = false;
        }

        private string SelectedText()
        {
            if (!HasReader || !HasSelection) return "";
            Point first = ForwardSelection ? selectionAnchor : selectionEnd;
            Point last = ForwardSelection ? selectionEnd : selectionAnchor;
            var result = new StringBuilder();
            for (int i = first.Y; i <= last.Y; i++)
            {
                var line = textPreview.SourceLines[i];
                int start = i == first.Y ? first.X : 0;
                int end = i == last.Y ? last.X : line.Text.Length;
                if (i > first.Y) result.AppendLine();
                // Only restore complete selected tab stops. Keep partial tabs as spaces.
                if (line.Tabs != null)
                    foreach (int tab in line.Tabs)
                    {
                        if (tab < start) continue;
                        int next = tab + 4 - tab % 4;
                        if (next > end) break;
                        result.Append(line.Text, start, tab - start).Append('\t');
                        start = next;
                    }
                result.Append(line.Text, start, end - start);
            }
            return result.ToString();
        }

        private void CopySelection()
        {
            string value = SelectedText();
            if (value.Length == 0) return;
            try { writeClipboard(value); }
            catch (ExternalException)
            { contentTip.Show(L10n.Text(language, "copy_busy"), this, imageArea.Left, imageArea.Top, 2500); }
        }

        private bool HandleReaderKey(Keys key)
        {
            switch (key)
            {
                case Keys.Control | Keys.A:
                    var lines = textPreview.SourceLines;
                    if (lines.Length > 0) SetSelection(Point.Empty, new Point(lines[lines.Length - 1].Text.Length, lines.Length - 1));
                    return true;
                case Keys.Control | Keys.C: case Keys.Control | Keys.Insert: CopySelection(); return true;
                case Keys.Left: ScrollReader(textOffset, textLeft - Px(40)); return true;
                case Keys.Right: ScrollReader(textOffset, textLeft + Px(40)); return true;
                case Keys.Home: ScrollReader(textOffset, 0); return true;
                case Keys.End: ScrollReader(textOffset, textPreview.OverflowWidth); return true;
                case Keys.Control | Keys.Home: ScrollReader(0, 0); return true;
                case Keys.Control | Keys.End: ScrollReader(textPreview.RowCount, textLeft); return true;
            }
            if ((key & Keys.Shift) == 0 || textPreview.SourceLines.Length == 0) return false;
            Point target = selectionEnd;
            string source = textPreview.SourceLines[target.Y].Text;
            int row = VisualRow(target.Y, target.X);
            var visual = textPreview.Lines[row];
            switch (key)
            {
                case Keys.Shift | Keys.Left:
                    if (target.X > 0)
                    {
                        target.X--;
                        if (target.X > 0 && Char.IsSurrogatePair(source, target.X - 1)) target.X--;
                    }
                    else if (target.Y > 0) target.X = textPreview.SourceLines[--target.Y].Text.Length;
                    break;
                case Keys.Shift | Keys.Right:
                    if (target.X < source.Length) target.X += Char.IsSurrogatePair(source, target.X) ? 2 : 1;
                    else if (target.Y + 1 < textPreview.SourceLines.Length) target = new Point(0, target.Y + 1);
                    break;
                case Keys.Shift | Keys.Up: case Keys.Shift | Keys.Down:
                    int next = row + ((key & Keys.KeyCode) == Keys.Up ? -1 : 1);
                    if (next < 0 || next >= textPreview.RowCount) return true;
                    target = HitText(new Point(imageArea.Left + LineInset(visual) + LineX(visual, target.X) - textLeft,
                        imageArea.Top + Px(8) + (next - textOffset) * textLineHeight));
                    break;
                case Keys.Shift | Keys.Home: target.X = visual.SourceOffset; break;
                case Keys.Shift | Keys.End: target.X = visual.SourceOffset + visual.Text.Length; break;
                default: return false;
            }
            SetSelection(selectionAnchor, target);
            RevealText(VisualRow(target.Y, target.X), target.X, 0);
            return true;
        }

        private void PaintSelection(Graphics g, TextPreviewLine line, Font font, Rectangle bounds)
        {
            if (!HasSelection) return;
            Point first = ForwardSelection ? selectionAnchor : selectionEnd;
            Point last = ForwardSelection ? selectionEnd : selectionAnchor;
            if (line.SourceRow < first.Y || line.SourceRow > last.Y) return;
            int start = line.SourceRow == first.Y ? first.X : 0;
            int end = line.SourceRow == last.Y ? last.X : line.SourceOffset + line.Text.Length;
            PaintRange(g, line, font, bounds, start, end, SystemColors.Highlight, SystemColors.HighlightText);
        }

        private bool PaintRange(Graphics g, TextPreviewLine line, Font font, Rectangle bounds, int start, int end,
            Color background, Color foreground)
        {
            start = Math.Max(start, line.SourceOffset);
            end = Math.Min(end, line.SourceOffset + line.Text.Length);
            if (end <= start) return false;
            int left = LineX(line, start), width = Math.Max(1, LineX(line, end) - left);
            var area = new Rectangle(bounds.Left + left, bounds.Top, width, bounds.Height);
            using (var brush = new SolidBrush(background)) g.FillRectangle(brush, area);
            TextRenderer.DrawText(g, line.Text.Substring(start - line.SourceOffset, end - start), font, area, foreground, MarkdownFlags);
            return true;
        }
    }
}
