using System;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        // Only the view turns. Decoded pixels stay in source orientation for
        // animation, page changes, cache reuse and background detail loads.
        private int quarterTurns;
        private bool actualSize;

        private bool CanRotate
        {
            get { return interactive && preview != null && !IsOfficeView &&
                (mediaKind == MediaKind.Image || mediaKind == MediaKind.Document); }
        }

        // Bound native drawing coordinates for very long panoramas and SVGs.
        private const int MaxActualSizeEdge = 32767;
        private bool CanShowActualSize
        {
            get { return interactive && preview != null && mediaKind == MediaKind.Image &&
                sourceWidth > 0 && sourceHeight > 0 && Math.Max(sourceWidth, sourceHeight) <= MaxActualSizeEdge; }
        }

        private Size Orient(Size size)
        {
            return (quarterTurns & 1) == 0 ? size : new Size(size.Height, size.Width);
        }

        private Size ViewReference
        {
            get
            {
                if (preview == null) return Size.Empty;
                if (mediaKind == MediaKind.Image && sourceWidth > 0 && sourceHeight > 0)
                    return Orient(new Size(sourceWidth, sourceHeight));
                // A higher resolution document render must not change its scale.
                if (documentReference.IsEmpty) documentReference = preview.Size;
                return Orient(documentReference);
            }
        }

        private int FittedEdge { get { return Math.Max(1, Math.Max(imageArea.Width, imageArea.Height)); } }
        private float NativeZoom { get { return CanShowActualSize ? Math.Max(sourceWidth, sourceHeight) / (float)FittedEdge : 1; } }
        private float MinimumZoom { get { return Math.Min(.1f, NativeZoom); } }
        private float MaximumZoom { get { return Math.Max(16, NativeZoom); } }
        private float ClampZoom(float value) { return Math.Max(MinimumZoom, Math.Min(MaximumZoom, value)); }

        private Size DisplaySize
        {
            get
            {
                if (actualSize && CanShowActualSize) return ViewReference;
                if (fitMode || preview == null) return imageArea.Size;
                Size reference = ViewReference;
                double scale = FittedEdge * (double)zoom / Math.Max(reference.Width, reference.Height);
                return new Size(Math.Max(1, (int)Math.Round(reference.Width * scale)),
                    Math.Max(1, (int)Math.Round(reference.Height * scale)));
            }
        }

        private void FitBounds(Size source, float previousEdge)
        {
            double fit = Math.Min((double)viewport.Width / source.Width, (double)viewport.Height / source.Height);
            int width = Math.Max(1, (int)Math.Round(source.Width * fit));
            int height = Math.Max(1, (int)Math.Round(source.Height * fit));
            imageArea = new Rectangle(viewport.X + (viewport.Width - width) / 2,
                viewport.Y + (viewport.Height - height) / 2, width, height);
            if (actualSize && CanShowActualSize) zoom = NativeZoom;
            else if (!fitMode && previousEdge > 0) zoom = ClampZoom(previousEdge / FittedEdge);
        }

        private void ShowActualSize()
        {
            if (!CanShowActualSize || actualSize) return;
            if (panning) StopPanning();
            float factor = NativeZoom / zoom;
            pan = new Point((int)Math.Round(pan.X * factor), (int)Math.Round(pan.Y * factor));
            fitMode = false; actualSize = true; zoom = NativeZoom;
            ClampPan(); UpdateToolbar(); Invalidate(viewport); QueueImageDetail();
        }

        private void RotateView(int direction)
        {
            if (!CanRotate) return;
            if (panning) StopPanning();
            quarterTurns = (quarterTurns + direction + 4) % 4;
            pan = new Point(-direction * pan.Y, direction * pan.X);
            FitBounds(ViewReference, FittedEdge * zoom);
            ClampPan(); UpdateToolbar(); Invalidate(viewport); QueueImageDetail();
        }

        private void UpdateImageTools()
        {
            rotateLeftButton.Visible = rotateRightButton.Visible = CanRotate;
            rotateLeftButton.AccessibleName = rotateLeftButton.ToolTipText = L10n.Text(language, "rotate_left") + " (Ctrl+Shift+R)";
            rotateRightButton.AccessibleName = rotateRightButton.ToolTipText = L10n.Text(language, "rotate_right") + " (Ctrl+R)";
            bool clickable = CanShowActualSize;
            zoomLabel.IsLink = clickable;
            zoomLabel.AccessibleRole = clickable ? AccessibleRole.PushButton : AccessibleRole.StaticText;
            zoomLabel.LinkColor = Brand.Text; zoomLabel.ActiveLinkColor = Brand.Accent;
            Size reference = ViewReference;
            int edge = Math.Max(1, Math.Max(reference.Width, reference.Height));
            zoomLabel.Text = Math.Max(1, Math.Round(FittedEdge * zoom * 100.0 / edge)) + "%";
            zoomLabel.ToolTipText = !clickable ? L10n.Text(language, "zoom_level") :
                actualSize ? L10n.Text(language, "fit") + " (0)" : L10n.Text(language, "actual_size") + " (1)";
            zoomLabel.AccessibleName = zoomLabel.Text + " · " + zoomLabel.ToolTipText;
        }

        private void DrawPreviewImage(Graphics graphics, Rectangle area)
        {
            if (quarterTurns == 0) { graphics.DrawImage(preview, area); return; }
            // GDI+ maps the source's top left, top right and bottom left to
            // three destination corners. This also works for a clipped zoom.
            var corners = new[] { area.Location, new Point(area.Right, area.Top),
                new Point(area.Right, area.Bottom), new Point(area.Left, area.Bottom) };
            graphics.DrawImage(preview, new[] { corners[quarterTurns],
                corners[(quarterTurns + 1) % 4], corners[(quarterTurns + 3) % 4] });
        }
    }
}
