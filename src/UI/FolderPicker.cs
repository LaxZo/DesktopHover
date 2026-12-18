using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DesktopHover
{
    // Only the names in the pinned viewer's existing, filtered folder snapshot
    // are searched. A result always refers to its original position in that snapshot.
    internal sealed class FolderPicker : ToolStripDropDown
    {
        private readonly string[] names;
        private readonly List<int> matches = new List<int>();
        private readonly int current;
        private readonly float scale;
        private readonly Action<int> choose;
        private readonly Action<string> refresh;
        private readonly HoverSearchBox search;
        private readonly Label heading, counter, empty, hint;
        private readonly ResultList list;
        private readonly Panel content;
        private readonly ToolStripControlHost host;
        private readonly Font body, caption, small;
        private readonly ImageList rowSize;
        private int pageRows, hover = -1;
        private readonly bool contrast = SystemInformation.HighContrast;
        private const TextFormatFlags Line = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
            TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

        private sealed class ResultList : ListView
        {
            internal ResultList() { DoubleBuffered = true; }
        }

        internal FolderPicker(string[] files, int current, string language, float scale, Action<int> choose, Action<string> refresh)
        {
            this.current = current; this.scale = scale; this.choose = choose; this.refresh = refresh;
            names = Array.ConvertAll(files, Path.GetFileName);
            AutoSize = false;
            Name = "folder-picker";
            AccessibleName = L10n.Text(language, "choose_file");
            ShortcutField.StyleMenu(this, scale, false);
            body = new Font("Segoe UI", 13 * scale, GraphicsUnit.Pixel);
            caption = new Font("Segoe UI", 15 * scale, FontStyle.Bold, GraphicsUnit.Pixel);
            small = new Font("Segoe UI", 12 * scale, GraphicsUnit.Pixel);
            content = new Panel { BackColor = BackColor, ForeColor = ForeColor, Font = body };
            host = new ToolStripControlHost(content) { AutoSize = false, Margin = Padding.Empty, Padding = Padding.Empty };
            Items.Add(host);
            heading = LabelFor(AccessibleName, caption, ContentAlignment.MiddleLeft);
            counter = LabelFor("", small, ContentAlignment.MiddleRight);
            empty = LabelFor(L10n.Text(language, "no_files_found"), body, ContentAlignment.MiddleCenter);
            hint = LabelFor(L10n.Text(language, "picker_keys"), small, ContentAlignment.MiddleCenter);
            counter.ForeColor = hint.ForeColor = empty.ForeColor = contrast ? ForeColor : Brand.Muted;

            search = new HoverSearchBox(scale) { Font = body };
            search.Editor.Name = "file-search";
            search.Editor.AccessibleName = L10n.Text(language, "file_query");
            search.Editor.HandleCreated += delegate
            { SendMessage(search.Editor.Handle, 0x1501, new IntPtr(1), search.Editor.AccessibleName); }; // EM_SETCUEBANNER
            search.ClearButton.Name = "clear-file-search";
            search.ClearButton.AccessibleName = L10n.Text(language, "clear_search");
            if (contrast)
            {
                search.Editor.BackColor = SystemColors.Window;
                search.Editor.ForeColor = SystemColors.WindowText;
            }

            // Virtual mode avoids inserting thousands of native rows on every keystroke.
            rowSize = new ImageList { ImageSize = new Size(1, Math.Min(256, Px(32))) };
            list = new ResultList { Name = "folder-files", AccessibleName = AccessibleName,
                View = View.Details, HeaderStyle = ColumnHeaderStyle.None, BorderStyle = BorderStyle.None,
                VirtualMode = true, OwnerDraw = true, FullRowSelect = true, MultiSelect = false,
                HideSelection = true, SmallImageList = rowSize, Font = body, BackColor = BackColor,
                ForeColor = ForeColor, ShowItemToolTips = true };
            list.Columns.Add(AccessibleName);
            list.RetrieveVirtualItem += delegate(object sender, RetrieveVirtualItemEventArgs e)
            {
                string name = names[matches[e.ItemIndex]];
                e.Item = new ListViewItem(name) { ToolTipText = name };
            };
            list.DrawSubItem += DrawRow;
            UiDrawing.BindNativeTheme(list);
            SystemCursors.UseHand(list);
            list.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                var item = list.GetItemAt(e.X, e.Y);
                int next = item == null ? -1 : item.Index;
                if (next != hover) { hover = next; list.Invalidate(); }
            };
            list.MouseLeave += delegate { hover = -1; list.Invalidate(); };
            list.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                var item = list.GetItemAt(e.X, e.Y);
                if (e.Button == MouseButtons.Left && item != null) Accept(item.Index);
            };
            content.Controls.AddRange(new Control[] { heading, counter, search, list, empty, hint });
            search.Editor.TextChanged += delegate { Filter(); };
            foreach (Control control in new Control[] { search.Editor, search.ClearButton, list })
            {
                control.PreviewKeyDown += delegate(object sender, PreviewKeyDownEventArgs e)
                {
                    if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape || e.KeyCode == Keys.F5 || e.KeyCode == Keys.Up ||
                        e.KeyCode == Keys.Down || e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown)
                        e.IsInputKey = true;
                };
                control.KeyDown += PickerKey;
            }
        }

        private int Px(int units) { return Math.Max(1, (int)Math.Round(units * scale)); }
        private Label LabelFor(string text, Font font, ContentAlignment alignment)
        { return new Label { Text = text, Font = font, TextAlign = alignment, AutoEllipsis = true, UseMnemonic = false }; }

        internal void ShowAt(Control anchor, Rectangle button, string query)
        {
            Rectangle work = Screen.FromControl(anchor).WorkingArea;
            Rectangle area = anchor.RectangleToScreen(button);
            int x = Math.Max(work.Left, area.Left - Px(6)), width = Math.Min(Px(442), work.Width);
            int below = work.Bottom - area.Bottom - Px(6), above = area.Top - work.Top - Px(6);
            int pad = Px(10);
            Padding = new Padding(pad);
            int inner = width - 2 * pad;
            list.Width = inner;
            Filter();
            int row = Math.Max(1, list.GetItemRect(0).Height);
            int fixedHeight = 2 * pad + Px(106);
            int maximum = Math.Min(9, names.Length);
            int space = below >= fixedHeight + Math.Min(5, maximum) * row ? below : Math.Max(above, below);
            pageRows = Math.Max(1, Math.Min(maximum, (space - fixedHeight) / row));
            int height = fixedHeight + pageRows * row;
            int y = below >= height ? area.Bottom + Px(6) : area.Top - height - Px(6);
            Size = new Size(width, height);
            host.Size = new Size(inner, height - 2 * pad);
            heading.SetBounds(Px(6), 0, inner - Px(124), Px(26));
            counter.SetBounds(inner - Px(118), 0, Px(112), Px(26));
            search.SetBounds(0, Px(32), inner, Px(36));
            list.SetBounds(0, Px(75), inner, pageRows * row);
            empty.Bounds = list.Bounds;
            hint.SetBounds(0, list.Bottom + Px(4), inner, Px(26));
            SizeColumn();
            Show(anchor, anchor.PointToClient(new Point(Math.Min(x, work.Right - width), Math.Max(work.Top, y))));
            if (query.Length == 0) SelectRow(current);
            else { search.Editor.Text = query; search.Editor.SelectionStart = query.Length; }
            search.Editor.Focus();
        }

        private void SizeColumn()
        {
            int scroll = matches.Count > pageRows ? SystemInformation.VerticalScrollBarWidth : 0;
            list.Columns[0].Width = Math.Max(1, list.Width - scroll);
        }

        private void Filter()
        {
            string query = search.Editor.Text.Trim();
            list.BeginUpdate();
            try
            {
                list.SelectedIndices.Clear();
                list.VirtualListSize = 0;
                matches.Clear(); hover = -1;
                int position;
                if (query.StartsWith("#", StringComparison.Ordinal) &&
                    Int32.TryParse(query.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out position))
                {
                    if (position > 0 && position <= names.Length) matches.Add(position - 1);
                }
                else
                {
                    string[] words = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < names.Length; i++)
                    {
                        bool found = true;
                        foreach (string word in words)
                            if (names[i].IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0) { found = false; break; }
                        if (found) matches.Add(i);
                    }
                }
                list.VirtualListSize = matches.Count;
                counter.Text = matches.Count + " / " + names.Length;
                empty.Visible = matches.Count == 0;
                list.Visible = matches.Count != 0;
                if (Visible)
                {
                    SizeColumn();
                    SelectRow(query.Length == 0 ? current : 0);
                }
            }
            finally { list.EndUpdate(); }
        }

        private void SelectRow(int index)
        {
            if (matches.Count == 0) return;
            index = Math.Max(0, Math.Min(index, matches.Count - 1));
            list.Items[index].Selected = true;
            list.EnsureVisible(index);
        }

        private void PickerKey(object sender, KeyEventArgs e)
        {
            int index = list.SelectedIndices.Count == 0 ? -1 : list.SelectedIndices[0];
            switch (e.KeyCode)
            {
                case Keys.Up: SelectRow(index - 1); break;
                case Keys.Down: SelectRow(index + 1); break;
                case Keys.PageUp: SelectRow(index - pageRows); break;
                case Keys.PageDown: SelectRow(index + pageRows); break;
                case Keys.Enter: Accept(index); break;
                case Keys.Escape: Close(); break;
                case Keys.F5:
                    string query = search.Editor.Text;
                    Close();
                    refresh(query);
                    break;
                default:
                    if (e.KeyData != (Keys.Control | Keys.K)) return;
                    Close();
                    break;
            }
            e.SuppressKeyPress = true;
        }

        private void Accept(int row)
        {
            if (row < 0 || row >= matches.Count) return;
            int index = matches[row];
            Close();
            choose(index);
        }

        private void DrawRow(object sender, DrawListViewSubItemEventArgs e)
        {
            if (e.ItemIndex < 0 || e.ItemIndex >= matches.Count) return;
            int index = matches[e.ItemIndex];
            bool active = index == current, selected = e.Item.Selected;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var fill = new SolidBrush(BackColor)) g.FillRectangle(fill, e.Bounds);
            if (selected || hover == e.ItemIndex)
                SettingsWindow.FillRound(g, Rectangle.Inflate(e.Bounds, 0, -Px(1)), Px(7),
                    contrast ? SystemColors.Highlight : selected ? Brand.SelectedSurface : Brand.HoverSurface);
            Color ink = contrast ? (selected || hover == e.ItemIndex ? SystemColors.HighlightText : ForeColor) : Brand.Text;
            Color muted = contrast ? ink : Brand.Muted, accent = contrast ? ink : Brand.AccentHover;
            int center = e.Bounds.Top + e.Bounds.Height / 2;
            int right = e.Bounds.Right - Px(8);
            string number = "#" + (index + 1);
            int numberWidth = TextRenderer.MeasureText(g, number, small, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
            TextRenderer.DrawText(g, number, small, new Rectangle(right - numberWidth, e.Bounds.Top, numberWidth, e.Bounds.Height),
                active ? accent : muted, Line | TextFormatFlags.Right);
            if (active)
            {
                using (var pen = new Pen(accent, 1.8f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLines(pen, new[] { new Point(Px(10), center), new Point(Px(14), center + Px(4)), new Point(Px(21), center - Px(4)) });
            }
            DrawKind(g, MediaFiles.Kind(names[index]), Px(40), center, selected || active ? accent : muted);
            TextRenderer.DrawText(g, names[index], body, new Rectangle(Px(59), e.Bounds.Top,
                Math.Max(1, right - numberWidth - Px(72)), e.Bounds.Height), active ? accent : ink, Line);
        }

        private void DrawKind(Graphics g, MediaKind kind, int x, int y, Color color)
        {
            var state = g.Save();
            g.TranslateTransform(x, y); g.ScaleTransform(scale, scale);
            using (var pen = new Pen(color, 1.45f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (kind == MediaKind.Audio)
                {
                    g.DrawLines(pen, new[] { new Point(-3, 4), new Point(-3, -5), new Point(6, -7), new Point(6, 2) });
                    g.DrawEllipse(pen, -8, 3, 5, 4); g.DrawEllipse(pen, 1, 1, 5, 4);
                }
                else if (kind == MediaKind.Image || kind == MediaKind.Video)
                {
                    g.DrawRectangle(pen, -8, -6, 16, 12);
                    if (kind == MediaKind.Video) g.DrawPolygon(pen, new[] { new Point(-2, -3), new Point(3, 0), new Point(-2, 3) });
                    else
                    {
                        g.DrawEllipse(pen, -5, -3, 2, 2);
                        g.DrawLines(pen, new[] { new Point(-5, 4), new Point(1, -1), new Point(6, 4) });
                    }
                }
                else
                {
                    g.DrawRectangle(pen, -6, -8, 12, 16);
                    g.DrawLine(pen, -3, -3, 3, -3); g.DrawLine(pen, -3, 0, 3, 0);
                    if (kind == MediaKind.Text) g.DrawLine(pen, -3, 3, 1, 3);
                }
            }
            g.Restore(state);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) { rowSize.Dispose(); body.Dispose(); caption.Dispose(); small.Dispose(); }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr value, string text);
    }
}
