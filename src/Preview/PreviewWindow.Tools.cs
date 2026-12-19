using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Timer = System.Windows.Forms.Timer;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private SheetGrid sheetGrid;
        private string Extension { get { return showingFolder ? "" : (Path.GetExtension(CurrentPath) ?? "").ToLowerInvariant(); } }
        private string LabelFor(string en,string lv)
        { return L10n.Culture(language).TwoLetterISOLanguageName == "lv" ? lv : en; }

        private void AddViewerTools(ContextMenuStrip menu, string path)
        {
            Action<string,Action> add = (name, action) =>
            {
                var item = new ToolStripMenuItem(name) { AutoSize = false, Height = Px(34) };
                item.Click += delegate
                {
                    if (CurrentPath != path || !previewSettings.AllowsPreview(path, showingFolder)) return;
                    try { action(); }
                    catch (Exception ex) { AppNotice.Show(this, ex.Message, name, MessageBoxIcon.Warning); }
                };
                menu.Items.Add(item);
            };
            add(showingFolder ? LabelFor("Folder information", "Mapes informācija") :
                LabelFor("File information", "Faila informācija"), Information);
            if (showingFolder)
            {
                add(LabelFor("Calculate folder size", "Aprēķināt mapes izmēru"), FolderSize);
                return;
            }
            if (mediaKind == MediaKind.Image && preview != null)
                add(LabelFor("Compare with…", "Salīdzināt ar…"), Compare);
            if (Extension == ".pdf" && pageCount > 0)
                add(LabelFor("Pages and text   Ctrl+F", "Lapas un teksts   Ctrl+F"), PdfTools);
            if (sheetGrid != null || HasTable)
                add(ArchiveListing.Supports(path) ? LabelFor("Browse archive", "Pārlūkot arhīvu") :
                    LabelFor("Select cells", "Atlasīt šūnas"), OpenGrid);
            if (Extension == ".json" || Extension == ".xml" || Extension == ".epub" || Extension == ".cbz")
                add(LabelFor("Browse contents", "Pārlūkot saturu"), BrowseContents);
            if (HasReader) add(LabelFor("Go to line   Ctrl+G", "Pāriet uz rindu   Ctrl+G"), JumpToLine);
            if (Extension == ".log") add(LabelFor("Follow log", "Sekot žurnālam"), FollowLog);
            if (media != null && media.IsOpen) AddPlaybackTools(menu, add);
        }

        private ToolDialog ToolWindow(string title, int width = 932, int height = 646)
        {
            Rectangle work = Screen.FromControl(this).WorkingArea;
            var form = new ToolDialog { Text = title + "   ·   " + fileName, StartPosition = FormStartPosition.Manual,
                KeyPreview = true, Icon = Icon, Font = toolbarFont, BackColor = Brand.Background, ForeColor = Brand.Text,
                Size = new Size(Math.Min(Px(width),work.Width),Math.Min(Px(height),work.Height)), ShowInTaskbar = false };
            form.Location = new Point(work.Left + (work.Width-form.Width)/2, work.Top + (work.Height-form.Height)/2);
            form.Shown += delegate { WindowBackdrop.ApplyCaption(form); };
            return form;
        }

        private TextBox ReaderBox()
        {
            var box = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both,
                BackColor = Brand.Surface, ForeColor = Brand.Text, Font = codeFont, BorderStyle = BorderStyle.None, WordWrap = false };
            UiDrawing.BindNativeTheme(box);
            return box;
        }

        private Panel ReaderPanel(TextBox box)
        {
            box.Name = "document-reader";
            box.WordWrap = true;
            box.ScrollBars = ScrollBars.Vertical;
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Brand.Surface,
                Padding = new Padding(Px(16), Px(12), 0, Px(12)) };
            panel.Controls.Add(box);
            return panel;
        }

        private void FolderSize()
        {
            string target = CurrentPath;
            var snapshot = previewSettings;
            using (var form = ToolWindow(LabelFor("Local folder size","Lokālās mapes izmērs"), 480, 268))
            using (var heading = new Font("Segoe UI", Px(24), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var cancel = new CancellationTokenSource())
            {
                var token = cancel.Token;
                form.Name = "folder-size";
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = form.MinimizeBox = false;
                int width = form.ClientSize.Width;
                var size = new Label { Name = "total-size", Font = heading, ForeColor = Brand.Accent,
                    TextAlign = ContentAlignment.MiddleCenter, Text = LabelFor("Calculating…", "Aprēķina…") };
                size.SetBounds(0, Px(16), width, Px(42));
                var items = new Label { Name = "item-count", TextAlign = ContentAlignment.MiddleCenter };
                items.SetBounds(0, Px(61), width, Px(30));
                var detail = new Label { ForeColor = Brand.Muted, TextAlign = ContentAlignment.MiddleCenter,
                    Text = LabelFor("Counting visible local files in subfolders too.", "Ieskaita arī apakšmapēs redzamos lokālos failus.") };
                detail.SetBounds(Px(12), Px(94), width - Px(24), Px(50));
                var close = new HoverButton { Compact = true, UiScale = scale, Text = LabelFor("Cancel", "Atcelt"),
                    DialogResult = DialogResult.Cancel };
                close.SetBounds((width - Px(152)) / 2, form.ClientSize.Height - Px(58), Px(152), Px(38));
                form.Controls.AddRange(new Control[] { size, items, detail, close });
                form.CancelButton = close;
                form.Shown += async delegate
                {
                    try
                    {
                        var result = await Task.Run(() => FolderCard.Size(target, snapshot, token), token);
                        if (token.IsCancellationRequested || form.IsDisposed) return;
                        size.Text = FormatBytes(result.Bytes);
                        items.Text = result.Summary(snapshot.Language);
                        detail.Text = result.Partial ? LabelFor("Some folders could not be read.", "Dažas mapes nevarēja nolasīt.") :
                            result.Bytes.ToString("N0", L10n.Culture(snapshot.Language)) + " B";
                    }
                    catch (OperationCanceledException) { return; }
                    catch (Exception ex)
                    {
                        if (token.IsCancellationRequested || form.IsDisposed) return;
                        AppLog.PreviewError("Folder size", target, ex);
                        size.Text = LabelFor("Size unavailable", "Izmērs nav pieejams");
                        detail.Text = LabelFor("Check that the folder is still accessible.", "Pārbaudi, vai mape joprojām ir pieejama.");
                    }
                    close.Text = LabelFor("Close", "Aizvērt");
                };
                try { form.ShowDialog(this); }
                finally { cancel.Cancel(); }
            }
        }

        private void Information()
        {
            var info = new FileInfo(CurrentPath);
            var report = new StringBuilder().AppendLine(fileName).AppendLine(description).AppendLine();
            if (info.Exists) report.AppendLine(info.Length.ToString("N0") + " B");
            report.AppendLine(LabelFor("Created","Izveidots") + "    " + File.GetCreationTime(CurrentPath));
            report.AppendLine(LabelFor("Modified","Mainīts") + "    " + File.GetLastWriteTime(CurrentPath));
            using (var form = ToolWindow(showingFolder ? LabelFor("Folder information","Mapes informācija") :
                LabelFor("File information","Faila informācija")))
            {
                var box = ReaderBox(); box.Text = report.ToString();
                form.Controls.Add(box);
                form.Shown += async delegate
                {
                    string extra = await Task.Run(() => Metadata(info.FullName));
                    if (!form.IsDisposed) box.AppendText(extra);
                };
                form.ShowDialog(this);
            }
        }

        private static string Metadata(string path)
        {
            var text = new StringBuilder();
            object shell = null, folder = null, item = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                folder = ((dynamic)shell).NameSpace(Path.GetDirectoryName(path));
                item = ((dynamic)folder).ParseName(Path.GetFileName(path));
                foreach (string key in new[] { "Image.Dimensions","Image.BitDepth","Photo.CameraManufacturer","Photo.CameraModel",
                    "Photo.DateTaken","Photo.ISOSpeed","Photo.FNumber","Photo.ExposureTime","Photo.FocalLength","Video.Compression",
                    "Video.FrameWidth","Video.FrameHeight","Video.FrameRate","Video.TotalBitrate","Audio.EncodingBitrate","Audio.SampleRate",
                    "Music.Artist","Music.AlbumTitle" })
                {
                    try
                    {
                        object value = ((dynamic)item).ExtendedProperty("System." + key);
                        if (value == null) continue;
                        string display = value is string[] ? String.Join(", ",(string[])value) : value.ToString();
                        if (key == "Video.FrameRate") display = (Convert.ToDouble(value)/1000).ToString("0.###") + " FPS";
                        if (key.EndsWith("Bitrate")) display = (Convert.ToDouble(value)/1000).ToString("0.#") + " kbps";
                        if (display.Length != 0) text.AppendLine(key + "     " + display);
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
            finally
            {
                foreach (object obj in new[] { item, folder, shell })
                    if (obj != null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj);
            }
            return text.ToString();
        }

        private void JumpToLine()
        {
            if (!HasReader) return;
            using (var dialog = ToolWindow(LabelFor("Go to line","Pāriet uz rindu")))
            {
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.ClientSize = new Size(Px(360),Px(70));
                var number = new HoverNumberBox(scale, LabelFor("Line","Rinda"), 1, Math.Max(1,textPreview.SourceLines.Length), 1)
                    { Left = Px(14), Top = Px(15), Width = Px(195) };
                var ok = new HoverButton { Text = "OK", Compact = true, Left = Px(230), Top = Px(15), Width = Px(98),
                    Height = Px(36), DialogResult = DialogResult.OK };
                dialog.Controls.AddRange(new Control[] { number,ok }); dialog.AcceptButton = ok;
                if (dialog.ShowDialog(this) != DialogResult.OK || !HasReader) return;
                int row = Array.FindIndex(textPreview.Lines,line => line.SourceRow >= number.Value - 1);
                if (row >= 0) ScrollText(row-textOffset);
            }
        }

        private void FollowLog()
        {
            string path = CurrentPath;
            using (var dialog = ToolWindow(LabelFor("Follow log","Sekot žurnālam")))
            using (var clock = new Timer { Interval = 800 })
            {
                var box = ReaderBox();
                var follow = new HoverCheckBox { UiScale = scale, Text = LabelFor("Follow latest lines","Sekot jaunākajām rindām"),
                    Checked = true, Dock = DockStyle.Top, Height = Px(36) };
                dialog.Controls.Add(box); dialog.Controls.Add(follow);
                string seen = null;
                clock.Tick += async delegate
                {
                    if (!follow.Checked) return;
                    clock.Stop();
                    try
                    {
                        string stamp = PreviewFileStamp.Read(path);
                        if (stamp == seen) return;
                        string content = await Task.Run(delegate
                        {
                            using (var file = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                            {
                                file.Seek(Math.Max(0,file.Length-131072),SeekOrigin.Begin);
                                using (var reader = new StreamReader(file))
                                {
                                    var chars = new char[131072];
                                    return new string(chars,0,reader.ReadBlock(chars,0,chars.Length));
                                }
                            }
                        });
                        if (!dialog.IsDisposed && follow.Checked)
                        { seen = stamp; box.Text = content; box.SelectionStart = content.Length; box.ScrollToCaret(); }
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    finally { if (!dialog.IsDisposed && dialog.Visible) clock.Start(); }
                };
                clock.Start(); dialog.ShowDialog(this);
            }
        }

        private async void Compare()
        {
            string original = CurrentPath;
            using (var open = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.tiff;*.webp;*.avif;*.heic;*.dng;*.gif;*.svg|All|*.*" })
            {
                if (open.ShowDialog(this) != DialogResult.OK || preview == null) return;
                string path = open.FileName;
                if (!ShellResolver.IsLocalFile(path) || MediaFiles.Kind(path) != MediaKind.Image || !previewSettings.Allows(path)) return;
                using (var first = new Bitmap(preview))
                using (var other = await Task.Run(() => ImagePreviewLoader.Load(path,new Size(2000,1600),CancellationToken.None)))
                {
                    if (IsDisposed || !Visible || CurrentPath != original) return;
                    if (other.Image == null) { AppNotice.Show(this, L10n.Text(language,"image_unavailable"),Text,MessageBoxIcon.Warning); return; }
                    using (var form = ToolWindow(LabelFor("Compare","Salīdzināt") + "   ·   " + Path.GetFileName(path)))
                    {
                        form.Controls.Add(new CompareSurface(first, other.Image) { Dock = DockStyle.Fill });
                        form.ShowDialog(this);
                    }
                }
            }
        }
    }

    internal sealed class CompareSurface : Control
    {
        private readonly Image a,b;
        private float fraction = .5f, factor = 1;
        private Point origin, offset;
        private bool sliding;
        internal CompareSurface(Image first, Image second)
        {
            a = first; b = second; DoubleBuffered = true; ResizeRedraw = true; BackColor = Brand.Background;
            MouseDown += (s,e) => { Focus(); Capture = true; origin = e.Location; sliding = Math.Abs(e.X - Width*fraction) < 18; };
            MouseUp += (s,e) => Capture = false;
            MouseMove += (s,e) =>
            {
                Cursor = Math.Abs(e.X - Width*fraction) < 18 ? Cursors.VSplit : Cursors.SizeAll;
                if (!Capture) return;
                if (sliding) fraction = Math.Min(1,Math.Max(0,e.X/(float)Math.Max(Width,1)));
                else offset.Offset(e.X-origin.X,e.Y-origin.Y);
                origin = e.Location; Invalidate();
            };
            MouseWheel += (s,e) => { factor = Math.Min(10,Math.Max(.25f,factor*(e.Delta > 0 ? 1.15f : 1/1.15f))); Invalidate(); };
            DoubleClick += delegate { factor = 1; fraction = .5f; offset = Point.Empty; Invalidate(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            int split = (int)(Width*fraction);
            foreach (Image image in new[] {a,b})
            {
                float f = Math.Min(Width/(float)image.Width,Height/(float)image.Height)*factor;
                float w = image.Width*f, h = image.Height*f;
                e.Graphics.SetClip(image == a ? new Rectangle(0,0,split,Height) : new Rectangle(split,0,Width-split,Height));
                e.Graphics.DrawImage(image, (Width-w)/2+offset.X,(Height-h)/2+offset.Y,w,h);
            }
            e.Graphics.ResetClip();
            using (var pen = new Pen(Brand.Accent,3)) e.Graphics.DrawLine(pen,split,0,split,Height);
            using (var brush = new SolidBrush(Brand.Accent)) e.Graphics.FillEllipse(brush,split-14,Height/2-14,28,28);
            TextRenderer.DrawText(e.Graphics,"↔",Font,new Rectangle(split-14,Height/2-14,28,28),Color.White,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
    }
}
