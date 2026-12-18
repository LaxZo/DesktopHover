using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Editing;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;
using Size = System.Drawing.Size;

namespace DesktopHover
{
    internal sealed class MediaExtras : IDisposable
    {
        private string artist;
        private Bitmap art;
        private float[] peaks;

        private static T Wait<T>(IAsyncOperation<T> operation)
        {
            try
            {
                for (int i=0; operation.Status == AsyncStatus.Started; i++)
                {
                    if (i > 500) { operation.Cancel(); throw new TimeoutException(); }
                    Thread.Sleep(10);
                }
                return operation.GetResults();
            }
            finally { operation.Close(); }
        }

        private static Bitmap ReadImage(IRandomAccessStream input)
        {
            if (input == null || input.Size < 1 || input.Size > 4*1024*1024) return null;
            input.Seek(0);
            using (var reader = new DataReader(input))
            {
                uint count = (uint)input.Size;
                if (Wait(reader.LoadAsync(count)) != count) return null;
                var bytes = new byte[count]; reader.ReadBytes(bytes);
                using (var stream = new MemoryStream(bytes))
                using (var source = Image.FromStream(stream)) return new Bitmap(source);
            }
        }

        internal static Bitmap Frame(string path, TimeSpan at)
        {
            try
            {
                var clip = Wait(MediaClip.CreateFromFileAsync(Wait(StorageFile.GetFileFromPathAsync(path))));
                var composition = new MediaComposition();
                composition.Clips.Add(clip);
                using (var input = Wait(composition.GetThumbnailAsync(at,176,100,VideoFramePrecision.NearestFrame)))
                {
                    var image = ReadImage(input);
                    if (image != null) return image;
                }
            }
            catch (Exception) { }
            return PlayerFrame(path, at);
        }

        // WPF can seek some local AVI streams that MediaComposition rejects.
        // Never disturb the visible player's position or play sound while sampling.
        private static Bitmap PlayerFrame(string path, TimeSpan at)
        {
            Bitmap result = null;
            var thread = new Thread(delegate()
            {
                var decoder = new System.Windows.Media.MediaPlayer { IsMuted=true, Volume=0, ScrubbingEnabled=true };
                var frame = new System.Windows.Threading.DispatcherFrame();
                var wait = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                bool opened = false;
                try
                {
                    decoder.MediaFailed += delegate { frame.Continue=false; };
                    decoder.MediaOpened += delegate
                    {
                        decoder.Pause(); decoder.Position = at;
                        opened = decoder.HasVideo;
                        wait.Stop(); wait.Interval=TimeSpan.FromMilliseconds(260); wait.Start();
                    };
                    wait.Tick += delegate { frame.Continue=false; };
                    wait.Start(); decoder.Open(new Uri(path)); System.Windows.Threading.Dispatcher.PushFrame(frame);
                    if (!opened || decoder.NaturalVideoWidth < 1) return;
                    var visual = new System.Windows.Media.DrawingVisual();
                    using (var g = visual.RenderOpen()) g.DrawVideo(decoder,new System.Windows.Rect(0,0,176,100));
                    var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(176,100,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                    bitmap.Render(visual);
                    var output = new Bitmap(176,100,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    var data=output.LockBits(new Rectangle(0,0,176,100),System.Drawing.Imaging.ImageLockMode.WriteOnly,output.PixelFormat);
                    try { bitmap.CopyPixels(System.Windows.Int32Rect.Empty,data.Scan0,data.Stride*100,data.Stride); }
                    finally { output.UnlockBits(data); }
                    result=output;
                }
                catch (Exception) { }
                finally
                {
                    wait.Stop(); decoder.Close();
                    System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown();
                }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start(); thread.Join();
            return result;
        }

        internal static MediaExtras Audio(string path)
        {
            var result = new MediaExtras();
            try
            {
                var file = Wait(StorageFile.GetFileFromPathAsync(path));
                result.artist = Wait(file.Properties.GetMusicPropertiesAsync()).Artist;
                using (var thumb = Wait(file.GetThumbnailAsync(ThumbnailMode.MusicView,180)))
                    if (thumb != null && thumb.Type == ThumbnailType.Image) result.art = ReadImage(thumb);
            }
            catch (Exception) { }
            try { if (path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) result.peaks = Wave(path); }
            catch (Exception) { }
            return result;
        }

        // Sample bounded slices of PCM audio instead of buffering an entire recording.
        internal static float[] Wave(string path)
        {
            using (var reader = new BinaryReader(new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)))
            {
                var stream = reader.BaseStream;
                if (reader.ReadUInt32() != 0x46464952) return null;
                stream.Position = 12;
                int bytes = 0, align = 0;
                for (int i=0; i<128 && stream.Position+8<=stream.Length; i++)
                {
                    uint id=reader.ReadUInt32(), n=reader.ReadUInt32();
                    long start=stream.Position;
                    if (start+n > stream.Length) break;
                    if (id==0x20746d66 && n>=16)
                    {
                        if (reader.ReadUInt16()!=1) return null;
                        stream.Position=start+12; align=reader.ReadUInt16(); bytes=reader.ReadUInt16()/8;
                    }
                    if (id==0x61746164 && align>0 && (bytes==1 || bytes==2))
                    {
                        var values=new float[180];
                        long frames=n/align;
                        for (int b=0;b<values.Length;b++)
                        {
                            stream.Position=start+(frames*b/values.Length)*align;
                            for (int j=0;j<800 && stream.Position+bytes<=start+n;j++)
                                values[b]=Math.Max(values[b],Math.Abs(bytes==2 ? reader.ReadInt16()/32768f : (reader.ReadByte()-128)/128f));
                        }
                        return values;
                    }
                    stream.Position=start+n+(n%2);
                }
            }
            return null;
        }

        internal bool Paint(Graphics g,Rectangle bounds,Font font,MediaPlayback session)
        {
            if (session==null || !session.IsOpen || (art == null && peaks==null && String.IsNullOrEmpty(artist))) return false;
            var area=Rectangle.Inflate(bounds,-14,-12);
            if (art!=null)
            {
                int side=Math.Min(150,Math.Min(area.Height,area.Width/3));
                g.DrawImage(art,area.X,area.Y+(area.Height-side)/2,side,side);
                area.X+=side+12; area.Width-=side+12;
            }
            if (peaks!=null)
            {
                double position=session.Position.TotalSeconds/Math.Max(.01,session.Duration.TotalSeconds);
                using (var active = new Pen(Brand.Accent,2))
                using (var idle = new Pen(Brand.Muted,2))
                for (int x=0;x<area.Width;x+=4)
                {
                    float ratio=x/(float)area.Width;
                    float h=Math.Max(1,peaks[(int)(ratio*peaks.Length)]*Math.Min(82,area.Height*.33f));
                    float y=area.Top+area.Height*.42f;
                    g.DrawLine(ratio<=position ? active : idle,area.X+x,y-h,area.X+x,y+h);
                }
            }
            TextRenderer.DrawText(g,string.IsNullOrEmpty(artist) ? (peaks == null ? "" : "PCM") : artist,font,
                new Rectangle(area.X,area.Bottom-24,area.Width,24),Brand.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
            return true;
        }

        public void Dispose() { if (art != null) art.Dispose(); }
    }
}
