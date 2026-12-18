using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private MediaExtras audioDetails;
        private Timer frameDelay;
        private Form framePopup;
        private PictureBox framePicture;
        private int frameX;
        private bool frameBusy, fullVideo, previousTop;
        private Rectangle beforeVideo;
        private FormWindowState beforeVideoState;

        private void AddPlaybackTools(ContextMenuStrip menu, Action<string,Action> add)
        {
            var speed = new ToolStripMenuItem(LabelFor("Speed","Ātrums")) { AutoSize=false, Height=Px(34) };
            foreach (double rate in new[] {.25,.5,.75,1,1.25,1.5,1.75,2})
                speed.DropDownItems.Add(rate + "×",null,delegate { if (media != null) media.SetRate(rate); });
            menu.Items.Add(speed);
            add("−5 s   J", () => SeekBy(-5)); add("+5 s   L", () => SeekBy(5));
            add("−10 s   Shift+J", () => SeekBy(-10)); add("+10 s   Shift+L", () => SeekBy(10));
            if (media.HasVideo) add(LabelFor("Full screen   F11","Pilnekrāns   F11"),ToggleFullscreen);
        }

        private void SeekBy(int seconds)
        {
            if (media == null || !media.IsOpen) return;
            media.Seek(media.Position + TimeSpan.FromSeconds(seconds));
            UpdateMediaControls();
        }

        private Rectangle FullVideoBounds()
        {
            double ratio = Math.Min(Width/(double)media.NaturalWidth,Height/(double)media.NaturalHeight);
            int w=(int)(media.NaturalWidth*ratio),h=(int)(media.NaturalHeight*ratio);
            return new Rectangle((Width-w)/2,(Height-h)/2,w,h);
        }

        private void ToggleFullscreen()
        {
            if (!fullVideo)
            {
                beforeVideoState = WindowState; previousTop = TopMost;
                WindowState = FormWindowState.Normal; beforeVideo = Bounds; fullVideo=true;
                TopMost=true; Bounds=Screen.FromControl(this).Bounds;
            }
            else
            {
                fullVideo=false; Bounds=beforeVideo; WindowState=beforeVideoState; TopMost=previousTop;
            }
            LayoutInteractive();
            foreach (Control part in new Control[] { toolbar, pinnedHeader, pinnedMinimize, pinnedMaximize, pinnedClose,
                actionsButton, onTopButton, mediaControls }) part.Visible = !fullVideo;
            UpdatePreviewRegion(); Invalidate();
        }

        private async void LoadAudioDetails(string path, MediaPlayback owner)
        {
            MediaExtras details = await Task.Run(() => MediaExtras.Audio(path));
            if (IsDisposed || media != owner) { details.Dispose(); return; }
            audioDetails = details;
            Invalidate(imageArea);
        }

        private void InitializeThumbnails()
        {
            frameDelay = new Timer { Interval=225 };
            frameDelay.Tick += delegate { if (!frameBusy) { frameDelay.Stop(); ShowFrame(); } };
            mediaSeek.MouseMove += (s,e) =>
            {
                if (media == null || !media.HasVideo || !media.IsOpen || draggingSeek) return;
                frameX=e.X; frameDelay.Stop(); frameDelay.Start();
            };
            mediaSeek.MouseLeave += delegate { frameDelay.Stop(); if (framePopup != null) framePopup.Hide(); };
            Disposed += delegate { frameDelay.Dispose(); if (framePopup != null) framePopup.Dispose(); };
        }

        private sealed class FrameWindow : Form
        {
            protected override bool ShowWithoutActivation { get { return true; } }
        }

        private async void ShowFrame()
        {
            var owner = media;
            if (owner == null || !owner.HasVideo || IsDisposed) return;
            int x = frameX;
            var at = TimeSpan.FromTicks((long)(owner.Duration.Ticks*Math.Max(0,Math.Min(.999,x/(double)Math.Max(1,mediaSeek.Width)))));
            string path=CurrentPath;
            frameBusy=true;
            Bitmap frame = await Task.Run(() => MediaExtras.Frame(path,at));
            frameBusy=false;
            if (frame == null) return;
            if (IsDisposed || media!=owner || !Visible || !mediaSeek.ClientRectangle.Contains(mediaSeek.PointToClient(Cursor.Position)))
            { frame.Dispose(); return; }
            if (framePopup == null || framePopup.IsDisposed)
            {
                framePopup=new FrameWindow { ShowInTaskbar=false, StartPosition=FormStartPosition.Manual,
                    FormBorderStyle=FormBorderStyle.None, ClientSize=new Size(Px(176),Px(100)), BackColor=Brand.Background };
                framePicture = new PictureBox { Dock=DockStyle.Fill, SizeMode=PictureBoxSizeMode.Zoom };
                framePopup.Controls.Add(framePicture);
                framePicture.Disposed += delegate { if (framePicture.Image!=null) framePicture.Image.Dispose(); };
            }
            var old=framePicture.Image; framePicture.Image=frame; if (old!=null) old.Dispose();
            var point=mediaSeek.PointToScreen(new Point(x-framePopup.Width/2,-framePopup.Height-Px(4)));
            Rectangle area=Screen.FromControl(this).WorkingArea;
            framePopup.Location=new Point(Math.Max(area.Left,Math.Min(area.Right-framePopup.Width,point.X)),Math.Max(area.Top,point.Y));
            if (!framePopup.Visible) framePopup.Show(this);
        }

        private void ClearExtras()
        {
            if (frameDelay!=null) frameDelay.Stop();
            if (framePopup!=null && !framePopup.IsDisposed) framePopup.Hide();
            if (audioDetails!=null) audioDetails.Dispose();
            audioDetails=null;
            if (fullVideo && !IsDisposed && !Disposing) ToggleFullscreen();
        }
    }
}
