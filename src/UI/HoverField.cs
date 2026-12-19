using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DesktopHover
{
    // Keep the native editor for selection, clipboard, IME and accessibility.
    internal class HoverField : Panel
    {
        private readonly float scale;

        internal HoverField(float scale)
        {
            this.scale = scale;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Brand.Surface;
            ForeColor = Brand.Text;
            Height = Px(36);
            Enter += delegate { Invalidate(); };
            Leave += delegate { Invalidate(); };
        }

        // Native GDI controls write zero alpha on a DWM backdrop. Black lets
        // the material show through without adding a second rectangular tint.
        private bool glass;
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SyncBackdrop();
        }

        protected override void OnInvalidated(InvalidateEventArgs e)
        {
            base.OnInvalidated(e);
            if (IsHandleCreated && !Disposing) SyncBackdrop();
        }

        private void SyncBackdrop()
        {
            bool active = WindowBackdrop.IsActive(this);
            if (glass == active) return;
            glass = active;
            foreach (Control child in Controls)
                if (child is TextBox || child is Label || child is ListBox)
                    child.BackColor = glass ? Color.Black : Brand.Surface;
        }

        protected int Px(int units) { return (int)Math.Round(units * scale); }

        internal TextBox AddEditor(string label, bool report = false)
        {
            var box = new TextBox { BorderStyle = BorderStyle.None, BackColor = Brand.Surface, ForeColor = Brand.Text,
                AccessibleName = label, ReadOnly = report, Multiline = report, ScrollBars = report ? ScrollBars.Vertical : ScrollBars.None };
            Controls.Add(box);
            UiDrawing.BindNativeTheme(box);
            Action arrange = () => {
                int inset = Px(12);
                int h = report ? Height - 2 * inset : box.PreferredHeight;
                box.SetBounds(inset, (Height - h) / 2, Width - 2 * inset, h);
            };
            Resize += delegate { arrange(); };
            box.FontChanged += delegate { arrange(); };
            MouseDown += delegate { box.Focus(); };
            arrange();
            return box;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            WindowBackdrop.Clear(g, this);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = Brand.RoundRect(new RectangleF(scale, scale, Width - 2 * scale, Height - 2 * scale), 9 * scale))
            using (var border = new Pen(ContainsFocus ? Brand.Accent : glass ?
                UiMotion.Blend(Brand.Border, Brand.Muted, .35) : Brand.Border, 1.2f * scale))
            {
                if (!glass)
                    using (var fill = new SolidBrush(Brand.Surface)) g.FillPath(fill, shape);
                g.DrawPath(border, shape);
            }
            base.OnPaint(e);
        }
    }

    internal sealed class HoverNumberBox : HoverField
    {
        private readonly TextBox editor;
        private readonly int min, max;
        private int current;
        internal event Action<int> ValueChanged;

        internal HoverNumberBox(float scale, string label, int min, int max, int value) : base(scale)
        {
            this.min = min;
            this.max = max;
            Width = Px(132);
            AccessibleName = label;
            editor = new TextBox { AccessibleName = label, TextAlign = HorizontalAlignment.Center,
                BorderStyle = BorderStyle.None, BackColor = Brand.Surface, ForeColor = Brand.Text, MaxLength = max.ToString().Length };
            Controls.Add(editor);
            var minus = StepButton("−", -1, scale);
            var plus = StepButton("+", 1, scale);
            Action arrange = () => {
                int side = Height - Px(8);
                minus.SetBounds(Px(4), Px(4), side, side);
                plus.SetBounds(Width - side - Px(4), Px(4), side, side);
                editor.SetBounds(Height, (Height - editor.PreferredHeight) / 2, Width - 2 * Height, editor.PreferredHeight);
            };
            Resize += delegate { arrange(); };
            editor.FontChanged += delegate { arrange(); };
            arrange();
            Value = value;
            editor.KeyPress += delegate(object sender, KeyPressEventArgs e) {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };
            editor.KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.KeyCode != Keys.Up && e.KeyCode != Keys.Down && e.KeyCode != Keys.Enter) return;
                if (e.KeyCode == Keys.Enter && FindForm() != null && FindForm().AcceptButton != null) return;
                Commit(e.KeyCode == Keys.Up ? 1 : e.KeyCode == Keys.Down ? -1 : 0);
                editor.SelectAll();
                e.SuppressKeyPress = true;
            };
            editor.Leave += delegate { Commit(0); };
        }

        private void Commit(int step) { Value = Value + step; }

        private HoverButton StepButton(string text, int step, float scale)
        {
            var button = new HoverButton { Compact = true, UiScale = scale, Text = text, AccessibleName = AccessibleName + " " + text };
            button.Click += delegate { Commit(step); };
            Controls.Add(button);
            return button;
        }

        internal int Value
        {
            get
            {
                int n;
                return int.TryParse(editor.Text, out n) ? Math.Max(min, Math.Min(max, n)) : current;
            }
            set
            {
                int next = Math.Max(min, Math.Min(max, value));
                editor.Text = next.ToString();
                if (next == current) return;
                current = next;
                if (ValueChanged != null) ValueChanged(current);
            }
        }
    }
}
