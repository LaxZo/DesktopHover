using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private struct FindMatch
        {
            internal int Row, Column, Offset;
        }
        private readonly List<FindMatch> matches = new List<FindMatch>();
        private ToolStrip findBar;
        private HoverSearchBox findField;
        private ToolStripControlHost findHost;
        private TextBox findText;
        private ToolStripLabel findLabel, findCount;
        private ToolStripButton findPrevious, findNext, findClose;
        private ToolStripButton findButton;
        private bool findOpen;
        private int matchIndex = -1;
        private FindMatch? savedMatch;

        private void InitializeFindBar()
        {
            findBar = new ToolStrip { Visible = false, AutoSize = false, CanOverflow = false, Dock = DockStyle.None,
                GripStyle = ToolStripGripStyle.Hidden, Renderer = new PinnedToolbarRenderer(), TabStop = false };
            findLabel = new ToolStripLabel();
            findField = new HoverSearchBox(scale) { Name = "preview-search-field" };
            findText = findField.Editor;
            findText.Name = "preview-search"; findText.MaxLength = 500;
            findField.ClearButton.Name = "clear-preview-search";
            findHost = new ToolStripControlHost(findField) { AutoSize = false, Margin = Padding.Empty };
            findCount = new ToolStripLabel();
            findPrevious = new ToolStripButton("‹") { Tag = "previous" };
            findNext = new ToolStripButton("›") { Tag = "next" };
            findClose = new ToolStripButton("×") { Tag = "close_advanced" };
            findPrevious.Click += delegate { StepMatch(-1); };
            findNext.Click += delegate { StepMatch(1); };
            findClose.Click += delegate { CloseFind(); };
            findText.TextChanged += delegate { RebuildMatches(); };
            findText.KeyDown += delegate(object sender, KeyEventArgs e)
            { if (HandleFindKey(e.KeyData)) e.SuppressKeyPress = true; };
            findBar.Items.AddRange(new ToolStripItem[] { findLabel, findHost, findCount, findPrevious, findNext, findClose });
            Controls.Add(findBar);
        }
        private int LayoutFindBar(int top)
        {
            bool show = findOpen && textPreview != null;
            findBar.Visible = show;
            if (!show) return 0;
            findBar.Font = toolbarFont; findBar.BackColor = Brand.Surface; findBar.ForeColor = Brand.Text;
            foreach (var button in new[] { findPrevious, findNext, findClose })
            { button.AutoSize = false; button.Size = new Size(Px(30), Px(28)); }
            findField.SetScale(scale); findField.RefreshTheme();
            findField.ClearButton.AccessibleName = L10n.Text(language, "clear_search");
            findLabel.Text = findText.AccessibleName = L10n.Text(language, "find_preview");
            findPrevious.AccessibleName = findPrevious.ToolTipText = L10n.Text(language,"find_previous");
            findNext.AccessibleName = findNext.ToolTipText = L10n.Text(language,"find_next");
            findClose.AccessibleName = findClose.ToolTipText = L10n.Text(language,"close_advanced");
            findBar.SetBounds(1,top,Math.Max(1,ClientSize.Width-2),Px(34));
            findBar.Padding = new Padding(Px(8),0,Px(8),0);
            SizeFindField();
            return findBar.Height;
        }
        private void SizeFindField()
        {
            int space = findBar.ClientSize.Width - findBar.Padding.Horizontal - Px(6)
                - findCount.GetPreferredSize(Size.Empty).Width - findCount.Margin.Horizontal
                - findPrevious.Width - findPrevious.Margin.Horizontal
                - findNext.Width - findNext.Margin.Horizontal - findClose.Width - findClose.Margin.Horizontal;
            int labelWidth = findLabel.GetPreferredSize(Size.Empty).Width + findLabel.Margin.Horizontal;
            findLabel.Available = space - labelWidth >= Px(115);
            if (findLabel.Available) space -= labelWidth;
            findHost.Size = new Size(Math.Max(1, Math.Min(Px(260), space)), Px(32));
        }
        private void OpenFind()
        {
            if (!findOpen)
            {
                findOpen = true;
                LayoutInteractive();
                if (HasReader && HasSelection && selectionAnchor.Y == selectionEnd.Y &&
                    Math.Abs(selectionAnchor.X - selectionEnd.X) <= findText.MaxLength)
                {
                    // Search uses displayed spaces, even if a copied tab is restored.
                    findText.Text = textPreview.SourceLines[selectionAnchor.Y].Text.Substring(
                        Math.Min(selectionAnchor.X, selectionEnd.X), Math.Abs(selectionAnchor.X - selectionEnd.X));
                }
                else RebuildMatches();
            }
            findText.Focus(); findText.SelectAll();
        }
        private void SuspendFind()
        {
            if (matchIndex >= 0) savedMatch = matches[matchIndex];
            matches.Clear(); matchIndex = -1;
        }
        private void ResetFind()
        {
            findOpen = false; savedMatch = null; matchIndex = -1; matches.Clear();
            if (findBar != null && !findBar.IsDisposed) { findBar.Visible = false; findText.Clear(); }
        }
        private void CloseFind() { ResetFind(); Focus(); LayoutInteractive(); }
        private bool HandleFindKey(Keys keys)
        {
            if (!findOpen) return false;
            if (keys == Keys.Escape) { CloseFind(); return true; }
            if (keys == Keys.Enter || keys == Keys.F3) { StepMatch(1); return true; }
            if (keys == (Keys.Shift | Keys.Enter) || keys == (Keys.Shift | Keys.F3)) { StepMatch(-1); return true; }
            return false;
        }
        private void RebuildMatches()
        {
            if (!findOpen || textPreview == null) return;
            matches.Clear(); matchIndex = -1;
            string term = findText.Text;
            if (term.Length != 0)
            {
                var lines = textPreview.SourceLines;
                int rows = HasTable ? textPreview.TableRows.Length : lines.Length;
                for (int row = 0; row < rows; row++)
                {
                    if (HasTable)
                    {
                        string[] cells = textPreview.TableRows[row];
                        for (int col = 0; col < cells.Length; col++) FindIn(cells[col],term,row,col);
                    }
                    else FindIn(lines[row].Text,term,row,0);
                }
            }
            if (savedMatch.HasValue && matches.Count > 0)
            {
                // Use logical rows, including unwrapped Markdown blocks. Prefer
                // the same cell and offset even when earlier hits disappeared.
                var previous = savedMatch.Value;
                int bestRow = Int32.MaxValue, bestColumn = Int32.MaxValue, bestOffset = Int32.MaxValue;
                for (int i = 0; i < matches.Count; i++)
                {
                    int row = Math.Abs(matches[i].Row - previous.Row);
                    int column = Math.Abs(matches[i].Column - previous.Column);
                    int offset = Math.Abs(matches[i].Offset - previous.Offset);
                    if (row > bestRow || (row == bestRow && column > bestColumn) ||
                        (row == bestRow && column == bestColumn && offset >= bestOffset)) continue;
                    bestRow = row; bestColumn = column; bestOffset = offset; matchIndex = i;
                    if (row == 0 && column == 0 && offset == 0) break;
                }
            }
            savedMatch = null;
            StepMatch(matchIndex < 0 ? 1 : 0);
        }
        private void FindIn(string value,string term,int row,int col)
        {
            int at = 0;
            while ((at = value.IndexOf(term,at,StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                matches.Add(new FindMatch { Row = row, Column = col, Offset = at });
                at += term.Length;
            }
        }
        private void StepMatch(int step)
        {
            if (!findOpen || textPreview == null) return;
            if (matches.Count > 0)
            {
                matchIndex = (matchIndex + step + matches.Count) % matches.Count;
                var hit = matches[matchIndex];
                if (HasReader)
                    RevealText(VisualRow(hit.Row, hit.Offset), hit.Offset, findText.TextLength);
                else if (hit.Row < textOffset || hit.Row >= textOffset + textVisibleLines)
                    textOffset = Math.Max(0, Math.Min(hit.Row - textVisibleLines / 2,textPreview.RowCount - textVisibleLines));
                if (HasTable && (hit.Column < tableColumn || hit.Column >= tableColumn + tableVisibleColumns))
                { tableColumn = hit.Column; LayoutTable(); UpdateToolbar(); }
            }
            findCount.Text = findText.TextLength == 0 ? "" : (matchIndex + 1) + " / " + matches.Count;
            SizeFindField();
            findPrevious.Enabled = findNext.Enabled = matches.Count > 0;
            Invalidate(imageArea);
        }

        private bool PaintFoundText(Graphics g,int row,int col,string value,Font font,Rectangle bounds)
        {
            if (!findOpen || matchIndex < 0 || matchIndex >= matches.Count) return false;
            var hit = matches[matchIndex];
            int offset = hit.Offset;
            if (HasReader)
            {
                var visualLine = textPreview.Lines[row];
                if (hit.Row != visualLine.SourceRow) return false;
                Color background = SystemInformation.HighContrast ? SystemColors.Highlight : Brand.AccentFill;
                Color foreground = SystemInformation.HighContrast ? SystemColors.HighlightText : Brand.AccentMark(Color.White);
                return PaintRange(g, visualLine, font, bounds, offset, offset + findText.TextLength, background, foreground);
            }
            if (hit.Row != row || hit.Column != col) return false;
            int prefix = Math.Max(0, offset);
            int length = Math.Min(value.Length, offset + findText.TextLength) - prefix;
            if (length <= 0) return false;
            var state = g.Save();
            try
            {
                g.SetClip(bounds,System.Drawing.Drawing2D.CombineMode.Intersect);
                string left = value.Substring(0,prefix), term = value.Substring(prefix,length);
                int before = TextRenderer.MeasureText(g,left,font,Size.Empty,MarkdownFlags).Width;
                int mark = Math.Max(1,TextRenderer.MeasureText(g,term,font,Size.Empty,MarkdownFlags).Width);
                int shift = Math.Max(0,before + Math.Min(mark,bounds.Width) - bounds.Width + Px(4));
                int x = bounds.Left - Math.Min(before,shift);
                var line = new Rectangle(x,bounds.Top,Math.Max(1,bounds.Right-x),bounds.Height);
                TextRenderer.DrawText(g,value,font,line,Brand.Text,MarkdownFlags);
                var highlight = new Rectangle(x+before,bounds.Top,mark,bounds.Height);
                Color bg = SystemInformation.HighContrast ? SystemColors.Highlight : Brand.AccentFill;
                Color fg = SystemInformation.HighContrast ? SystemColors.HighlightText : Brand.AccentMark(Color.White);
                using (var brush = new SolidBrush(bg)) g.FillRectangle(brush, highlight);
                TextRenderer.DrawText(g,term,font,highlight,fg,MarkdownFlags);
                return true;
            }
            finally { g.Restore(state); }
        }
    }
}
