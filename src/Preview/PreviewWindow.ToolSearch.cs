using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private sealed class ToolDialog : Form
        {
            internal TextBox Search;
            internal Action<int> Step;

            protected override bool ProcessCmdKey(ref Message msg, Keys keys)
            {
                if (keys == Keys.Escape)
                {
                    if (Search != null && Search.TextLength > 0) { Search.Clear(); Search.Focus(); }
                    else Close();
                    return true;
                }
                if (Search != null && keys == (Keys.Control | Keys.F))
                {
                    Search.Focus();
                    Search.SelectAll();
                    return true;
                }
                if (Step != null && (keys == Keys.F3 || keys == (Keys.Shift | Keys.F3) ||
                    (Search.Focused && (keys == Keys.Enter || keys == (Keys.Shift | Keys.Enter)))))
                {
                    Step((keys & Keys.Shift) == 0 ? 1 : -1);
                    return true;
                }
                return base.ProcessCmdKey(ref msg, keys);
            }
        }

        private FlowLayoutPanel SearchStrip()
        {
            return new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(Px(7)), BackColor = Brand.Background };
        }

        private HoverSearchBox ToolSearch(ToolDialog dialog, int width, string name)
        {
            var search = new HoverSearchBox(scale) { Width = Px(width), Height = Px(34) };
            dialog.Search = search.Editor;
            search.Editor.Name = "tool-search";
            search.Editor.MaxLength = 256;
            search.Editor.AccessibleName = name + " (Ctrl+F)";
            search.ClearButton.AccessibleName = L10n.Text(language, "clear_search");
            return search;
        }

        // The text box can contain a loading or error message. Index only
        // actual document text, using the same character offsets as Select.
        private Action<string, bool> ReaderSearch(ToolDialog dialog, FlowLayoutPanel strip, TextBox reader)
        {
            var search = ToolSearch(dialog, 260, L10n.Text(language, "find_preview"));
            var find = search.Editor;
            var count = new Label { Name = "match-count", Width = Px(132), Height = Px(34),
                ForeColor = Brand.Muted, TextAlign = ContentAlignment.MiddleCenter };
            var previous = new HoverButton { Name = "match-previous", Compact = true, UiScale = scale,
                Width = Px(42), Height = Px(34), Text = "↑", AccessibleName = L10n.Text(language, "find_previous") };
            var next = new HoverButton { Name = "match-next", Compact = true, UiScale = scale,
                Width = Px(42), Height = Px(34), Text = "↓", AccessibleName = L10n.Text(language, "find_next") };
            strip.Controls.AddRange(new Control[] { search, count, previous, next });
            reader.HideSelection = false;
            var hits = new List<int>();
            int current = 0;
            string content = null;
            dialog.Step = direction =>
            {
                if (hits.Count == 0) return;
                current = (current + direction + hits.Count) % hits.Count;
                reader.Select(hits[current], find.TextLength);
                reader.ScrollToCaret();
                count.Text = (current + 1) + " / " + hits.Count;
            };
            Action rebuild = delegate
            {
                current = 0;
                hits.Clear();
                string term = find.Text;
                if (term.Length != 0 && content != null)
                {
                    int at = 0;
                    while ((at = content.IndexOf(term, at, StringComparison.OrdinalIgnoreCase)) >= 0)
                    {
                        hits.Add(at);
                        at += term.Length;
                    }
                }
                previous.Enabled = next.Enabled = hits.Count > 1;
                if (hits.Count > 0) dialog.Step(0);
                else
                {
                    reader.SelectionLength = 0;
                    count.Text = term.Length == 0 || content == null ? "" : LabelFor("No matches", "Nav atbilstību");
                }
            };
            find.TextChanged += delegate { rebuild(); };
            previous.Click += delegate { dialog.Step(-1); };
            next.Click += delegate { dialog.Step(1); };
            rebuild();
            return (value, searchable) =>
            {
                reader.Text = value;
                content = searchable ? reader.Text : null;
                rebuild();
            };
        }
    }
}
