using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private void PdfTools()
        {
            string path = CurrentPath;
            int total = pageCount;
            using (var form = ToolWindow(LabelFor("Pages and text","Lapas un teksts")))
            using (var images = new ImageList { ImageSize = new Size(106,138), ColorDepth = ColorDepth.Depth32Bit })
            using (var lifetime = new CancellationTokenSource())
            {
                var token = lifetime.Token;
                var pages = new ListView { View=View.LargeIcon, Dock=DockStyle.Left, Width=Px(190),
                    BackColor=Brand.Surface, ForeColor=Brand.Text, LargeImageList=images, MultiSelect=false,
                    Activation=ItemActivation.OneClick, HideSelection=false, BorderStyle=BorderStyle.None };
                UiDrawing.BindNativeTheme(pages);
                var text = ReaderBox(); text.WordWrap = true; text.Text = "…";
                var strip = new FlowLayoutPanel { Dock=DockStyle.Top, Height=Px(54), Padding = new Padding(Px(7)) };
                var search = new HoverSearchBox(scale) { Width=Px(225), Height=Px(34) };
                var find = search.Editor;
                find.AccessibleName = LabelFor("Find","Meklēt") + " (Ctrl+F)";
                search.ClearButton.AccessibleName = L10n.Text(language, "clear_search");
                form.KeyDown += delegate(object sender, KeyEventArgs e)
                {
                    if (e.KeyData != (Keys.Control | Keys.F)) return;
                    find.Focus(); find.SelectAll(); e.SuppressKeyPress = true;
                };
                var next = new HoverButton { Compact=true, UiScale=scale, Width=Px(100), Height=Px(34), Text=LabelFor("Find","Meklēt") };
                var status = new Label { Width=Px(150), Height=Px(34), TextAlign=ContentAlignment.MiddleCenter };
                var back = new HoverButton { Compact=true, UiScale=scale, Height=Px(34), Width=Px(55),Text="‹" };
                var forward = new HoverButton { Compact=true, UiScale=scale, Height=Px(34), Width=Px(55),Text="›" };
                strip.Controls.AddRange(new Control[]{back,forward,status,search,next});
                form.Controls.Add(text); form.Controls.Add(pages); form.Controls.Add(strip);
                form.AcceptButton=next;
                next.Click += delegate
                {
                    if (find.Text.Length == 0) return;
                    int start = text.SelectionStart + text.SelectionLength;
                    int pos = text.Text.IndexOf(find.Text,start,StringComparison.OrdinalIgnoreCase);
                    if (pos < 0) pos = text.Text.IndexOf(find.Text,StringComparison.OrdinalIgnoreCase);
                    if (pos < 0) { System.Media.SystemSounds.Beep.Play(); return; }
                    text.Select(pos,find.Text.Length); text.Focus(); text.ScrollToCaret();
                };
                var listSize = images.ImageSize;
                int batch = pageIndex/12;
                Action show = async delegate
                {
                    back.Enabled=forward.Enabled=false;
                    pages.Clear(); images.Images.Clear();
                    int first=batch*12, end=Math.Min(total,first+12);
                    status.Text = (first+1) + " – " + end + "   /   " + total;
                    for (int i=first;i<end;i++)
                    {
                        int index=i;
                        using (var bitmap = await Task.Run(delegate
                        {
                            int count;
                            return DocumentPreviewWorker.TryLoadPdfPage(path,listSize,token,index,out count);
                        }))
                        {
                            if (token.IsCancellationRequested || form.IsDisposed) return;
                            if (bitmap == null) break;
                            using (var tile = new Bitmap(106,138))
                            {
                                using (var g = Graphics.FromImage(tile)) g.DrawImageUnscaled(bitmap,(106-bitmap.Width)/2,(138-bitmap.Height)/2);
                                images.Images.Add(tile);
                            }
                            pages.Items.Add(new ListViewItem((i+1).ToString(),i-first) { Tag = i });
                        }
                    }
                    back.Enabled=first>0; forward.Enabled=end<total;
                };
                back.Click += delegate { batch--; show(); };
                forward.Click += delegate { batch++; show(); };
                int requested = -1;
                pages.ItemActivate += delegate { if (pages.SelectedItems.Count>0) { requested=(int)pages.SelectedItems[0].Tag; form.Close(); } };
                form.FormClosing += delegate { lifetime.Cancel(); };
                form.Shown += async delegate
                {
                    find.Focus(); show();
                    string value = "";
                    try { value = await Task.Run(() => DocumentPreviewWorker.PdfText(path,token)); } catch (Exception) { }
                    if (token.IsCancellationRequested) return;
                    text.Text = String.IsNullOrWhiteSpace(value) ? LabelFor("No readable text. This PDF needs a text layer and a Windows PDF filter.",
                        "Nav nolasāma teksta. Vajadzīgs PDF teksta slānis un Windows PDF filtrs.") : value;
                };
                form.ShowDialog(this); lifetime.Cancel();
                if (requested >= 0 && CurrentPath == path) NavigateToPage(requested);
            }
        }
    }
}
