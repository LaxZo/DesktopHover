using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DesktopHover
{
    // Windows animates a ComboBox's rows independently of its non-client border.
    // Host a scrolling list inside the same fading surface as the menu frame.
    internal sealed class WorksheetPicker : Button
    {
        private float uiScale = 1;
        private bool hovered;
        private readonly ToolStripDropDown popup;
        private readonly ToolStripControlHost host;
        private readonly ListBox list;
        private Point lastPointer;
        private int selectedIndex = -1;
        private const int MaxRows = 8;
        internal event EventHandler SelectedIndexChanged;
        internal ListBox.ObjectCollection Items { get { return list.Items; } }
        internal int PreferredHeight { get { return Px(30); } }
        internal object SelectedItem { get { return selectedIndex >= 0 && selectedIndex < Items.Count ? Items[selectedIndex] : null; } }
        internal int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (value < -1 || value >= Items.Count) throw new ArgumentOutOfRangeException("value");
                if (value == selectedIndex) return;
                selectedIndex = value;
                Text = list.GetItemText(SelectedItem);
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }
        internal bool DroppedDown
        {
            get { return popup != null && popup.Visible; }
            set
            {
                if (value == DroppedDown) return;
                if (value) ShowChoices();
                else popup.Close();
            }
        }
        private const TextFormatFlags LabelFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;

        internal WorksheetPicker()
        {
            AccessibleRole = AccessibleRole.ComboBox;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseMnemonic = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            SystemCursors.UseHand(this);
            list = new ListBox { BorderStyle = BorderStyle.None, IntegralHeight = false,
                DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = Px(25) };
            SystemCursors.UseHand(list);
            UiDrawing.BindNativeTheme(list);
            list.DrawItem += DrawChoice;
            list.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                // A window appearing or scrolling under a stationary mouse can
                // generate WM_MOUSEMOVE. Preserve the active keyboard choice.
                Point point = list.PointToScreen(e.Location);
                if (lastPointer == point) return;
                lastPointer = point;
                int index = list.IndexFromPoint(e.Location);
                if (index >= 0 && list.SelectedIndex != index) list.SelectedIndex = index;
            };
            list.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                int index = list.IndexFromPoint(e.Location);
                if (e.Button == MouseButtons.Left && index >= 0) Commit(index);
            };
            popup = new ToolStripDropDown { AutoSize = false, Margin = Padding.Empty };
            host = new ToolStripControlHost(list) { AutoSize = false, Margin = Padding.Empty, Padding = Padding.Empty };
            popup.Items.Add(host);
            ShortcutField.StyleMenu(popup, uiScale, false);
            popup.Opened += PopupStateChanged;
            popup.Closed += PopupStateChanged;
            popup.KeyDown += ChoiceKeyDown;
            list.PreviewKeyDown += delegate(object sender, PreviewKeyDownEventArgs e)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape) e.IsInputKey = true;
            };
            list.KeyDown += ChoiceKeyDown;
            RefreshTheme();
        }

        private int Px(int value) { return Math.Max(1, (int)Math.Round(value * uiScale)); }

        private void PopupStateChanged(object sender, EventArgs e)
        {
            Invalidate();
            if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        { return new PickerAccessibleObject(this); }

        private sealed class PickerAccessibleObject : ControlAccessibleObject
        {
            private readonly WorksheetPicker picker;
            internal PickerAccessibleObject(WorksheetPicker picker) : base(picker) { this.picker = picker; }
            public override string Value { get { return picker.Text; } }
            public override AccessibleStates State
            { get { return base.State | (picker.DroppedDown ? AccessibleStates.Expanded : AccessibleStates.Collapsed); } }
            public override void DoDefaultAction() { picker.PerformClick(); }
        }

        internal void SetMetrics(float scale, Font font)
        {
            uiScale = scale;
            Font = popup.Font = list.Font = font;
            int height = Px(25);
            if (list.ItemHeight != height) list.ItemHeight = height;
        }

        internal void SetChoices(string[] choices, int index)
        {
            DroppedDown = false;
            list.BeginUpdate();
            try
            {
                Items.Clear(); Items.AddRange(choices);
                selectedIndex = index;
                Text = list.GetItemText(SelectedItem);
            }
            finally { list.EndUpdate(); }
        }

        internal void RefreshTheme()
        {
            BackColor = popup.BackColor = list.BackColor = SystemInformation.HighContrast ? SystemColors.Window : Brand.Surface;
            ForeColor = popup.ForeColor = list.ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : Brand.Text;
            UiDrawing.RefreshNativeTheme(list);
            Invalidate();
        }

        private void Commit(int index)
        {
            DroppedDown = false;
            if (index >= 0 && index < Items.Count) SelectedIndex = index;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnClick(EventArgs e) { base.OnClick(e); DroppedDown = !DroppedDown; }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (e.Handled || Char.IsControl(e.KeyChar) || e.KeyChar == ' ' || Items.Count == 0) return;
            int match = list.FindString(e.KeyChar.ToString(), SelectedIndex);
            if (match >= 0) { SelectedIndex = match; e.Handled = true; }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (!DroppedDown && Focused && e.Delta != 0 && Items.Count > 0)
            {
                SelectedIndex = Math.Max(0, Math.Min(Items.Count - 1, SelectedIndex - Math.Sign(e.Delta)));
                var handled = e as HandledMouseEventArgs;
                if (handled != null) handled.Handled = true;
                return;
            }
            base.OnMouseWheel(e);
        }

        private void ShowChoices()
        {
            if (!Visible || !Enabled || Items.Count == 0) return;
            Rectangle work = Screen.FromControl(this).WorkingArea, anchor = RectangleToScreen(ClientRectangle);
            int gap = Px(3), inset = Px(4);
            int below = work.Bottom - anchor.Bottom - gap, above = anchor.Top - work.Top - gap;
            int rows = Math.Max(1, Math.Min(Math.Min(MaxRows, Items.Count),
                (Math.Max(above, below) - 2 * inset) / list.ItemHeight));
            int width = Width;
            using (Graphics g = CreateGraphics())
                foreach (object item in Items)
                    width = Math.Max(width, TextRenderer.MeasureText(g, list.GetItemText(item), Font, new Size(int.MaxValue, int.MaxValue),
                        TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width +
                        Px(40) + 2 * inset + (Items.Count > rows ? SystemInformation.VerticalScrollBarWidth : 0));
            width = Math.Min(width, work.Width);
            int height = rows * list.ItemHeight + 2 * inset;
            popup.AccessibleName = list.AccessibleName = AccessibleName;
            popup.Padding = new Padding(inset);
            host.Size = new Size(width - 2 * inset, rows * list.ItemHeight);
            popup.Size = new Size(width, height);
            list.SelectedIndex = Math.Max(0, SelectedIndex);
            list.TopIndex = Math.Max(0, Math.Min(Items.Count - rows, list.SelectedIndex - rows / 2));
            int x = Math.Max(work.Left, Math.Min(anchor.Left, work.Right - width));
            int y = below >= height ? anchor.Bottom + gap : Math.Max(work.Top, anchor.Top - gap - height);
            lastPointer = Cursor.Position;
            popup.Show(this, PointToClient(new Point(x, y)));
            list.Focus();
        }

        private void ChoiceKeyDown(object sender, KeyEventArgs e)
        {
            if (HandleChoiceKey(e.KeyData)) e.SuppressKeyPress = true;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            return HandleChoiceKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
        }

        private bool HandleChoiceKey(Keys key)
        {
            if (Items.Count == 0) return false;
            // Shift may still be down from "Hold to preview". Each list has a
            // single choice, so Shift never extends the selection.
            key &= ~Keys.Shift;
            if (key == Keys.F4 || key == (Keys.Alt | Keys.Down) || key == (Keys.Alt | Keys.Up))
            { DroppedDown = !DroppedDown; return true; }
            int index = DroppedDown ? list.SelectedIndex : SelectedIndex;
            switch (key)
            {
                case Keys.Enter: case Keys.Space:
                    if (DroppedDown) Commit(index); else DroppedDown = true;
                    return true;
                case Keys.Escape:
                    if (!DroppedDown) return false;
                    DroppedDown = false; return true;
                case Keys.Left: case Keys.Up: index--; break;
                case Keys.Right: case Keys.Down: index++; break;
                case Keys.Home: index = 0; break;
                case Keys.End: index = Items.Count - 1; break;
                case Keys.PageUp: index -= DroppedDown ? list.ClientSize.Height / list.ItemHeight : MaxRows; break;
                case Keys.PageDown: index += DroppedDown ? list.ClientSize.Height / list.ItemHeight : MaxRows; break;
                default: return false;
            }
            index = Math.Max(0, Math.Min(Items.Count - 1, index));
            if (DroppedDown) list.SelectedIndex = index;
            else SelectedIndex = index;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && popup != null) popup.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            bool contrast = SystemInformation.HighContrast;
            bool active = DroppedDown || hovered || (Focused && ShowFocusCues);
            Color surface = contrast ? SystemColors.Window : DroppedDown ? Brand.SelectedSurface : Brand.Surface;
            Color ink = contrast ? SystemColors.WindowText : active ? Brand.Accent : Brand.Text;
            Color edge = contrast ? SystemColors.WindowText : active ? Brand.Accent : Brand.Border;
            Graphics g = e.Graphics;
            if (contrast) g.Clear(SystemColors.Control);
            else WindowBackdrop.Clear(g, this);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new RectangleF(uiScale, uiScale, Width - 2 * uiScale, Height - 2 * uiScale);
            using (var path = Brand.RoundRect(bounds, Px(8)))
            using (var brush = new SolidBrush(surface))
            using (var pen = new Pen(edge, uiScale)) { g.FillPath(brush, path); g.DrawPath(pen, path); }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(Px(10), 0, Math.Max(1, Width - Px(37)), Height), ink, LabelFlags);
            float x = Width - Px(14), y = Height / 2f, dy = (DroppedDown ? -2 : 2) * uiScale;
            using (var pen = new Pen(ink, 1.6f * uiScale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(x - Px(4), y - dy), new PointF(x, y + dy), new PointF(x + Px(4), y - dy) });
            if (contrast && Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -Px(3), -Px(3)));
        }

        private void DrawChoice(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            bool current = e.Index == SelectedIndex;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool contrast = SystemInformation.HighContrast;
            Color ink = contrast ? (selected ? SystemColors.HighlightText : SystemColors.WindowText) :
                (current || selected) ? Brand.Accent : Brand.Text;
            using (var brush = new SolidBrush(BackColor)) e.Graphics.FillRectangle(brush, e.Bounds);
            if (current || selected)
            {
                var row = Rectangle.Inflate(e.Bounds, -Px(3), -Px(1));
                Color fill = contrast ? (selected ? SystemColors.Highlight : SystemColors.Window) :
                    current ? Brand.SelectedSurface : Brand.HoverSurface;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                SettingsWindow.FillRound(e.Graphics, row, Px(5), fill);
            }
            TextRenderer.DrawText(e.Graphics, list.GetItemText(Items[e.Index]), Font,
                new Rectangle(e.Bounds.Left + Px(10), e.Bounds.Top, Math.Max(1, e.Bounds.Width - Px(36)), e.Bounds.Height), ink, LabelFlags);
            if (current)
            {
                float x = e.Bounds.Right - Px(15), y = e.Bounds.Top + e.Bounds.Height / 2f;
                using (var pen = new Pen(ink, 1.7f * uiScale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    e.Graphics.DrawLines(pen, new[] { new PointF(x - Px(5), y), new PointF(x - Px(2), y + Px(3)), new PointF(x + Px(5), y - Px(4)) });
            }
        }
    }
}
