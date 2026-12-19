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
                    BackColor=Brand.Background, ForeColor=Brand.Text, LargeImageList=images, MultiSelect=false,
                    Activation=ItemActivation.OneClick, HideSelection=false, BorderStyle=BorderStyle.None };
                UiDrawing.BindNativeTheme(pages);
                var text = ReaderBox(); text.Text = "…";
                var strip = SearchStrip();
                var status = new Label { Width=Px(150), Height=Px(34), TextAlign=ContentAlignment.MiddleCenter };
                var back = new HoverButton { Compact=true, UiScale=scale, Height=Px(34), Width=Px(42),Text="‹",
                    AccessibleName=LabelFor("Previous pages","Iepriekšējās lapas") };
                var forward = new HoverButton { Compact=true, UiScale=scale, Height=Px(34), Width=Px(42),Text="›",
                    AccessibleName=LabelFor("Next pages","Nākamās lapas"), Margin=new Padding(3,3,Px(22),3) };
                strip.Controls.AddRange(new Control[]{back,status,forward});
                var setContent = ReaderSearch(form, strip, text);
                form.Controls.Add(ReaderPanel(text)); form.Controls.Add(pages); form.Controls.Add(strip);
                var listSize = images.ImageSize;
                int batch = pageIndex/12;
                Action show = async delegate
                {
                    back.Enabled=forward.Enabled=false;
                    pages.Clear(); images.Images.Clear();
                    int first=batch*12, end=Math.Min(total,first+12);
                    status.Text = LabelFor("Pages ", "Lapas ") + (first+1) + "–" + end + " / " + total;
                    // Keep every page selectable even if a thumbnail cannot be rendered.
                    for (int i=first;i<end;i++)
                        pages.Items.Add(new ListViewItem((i+1).ToString()) { Tag = i, Selected = i == pageIndex });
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
                            if (bitmap == null) continue;
                            using (var tile = new Bitmap(106,138))
                            {
                                using (var g = Graphics.FromImage(tile)) g.DrawImageUnscaled(bitmap,(106-bitmap.Width)/2,(138-bitmap.Height)/2);
                                images.Images.Add(tile);
                            }
                            pages.Items[i-first].ImageIndex = images.Images.Count-1;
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
                    form.Search.Focus(); show();
                    string value = "";
                    try { value = await Task.Run(() => DocumentPreviewWorker.PdfText(path,token)); } catch (Exception) { }
                    if (token.IsCancellationRequested || form.IsDisposed) return;
                    bool readable = !String.IsNullOrWhiteSpace(value);
                    setContent(readable ? value : LabelFor("No readable text. This PDF needs a text layer and a Windows PDF filter.",
                        "Nav nolasāma teksta. Vajadzīgs PDF teksta slānis un Windows PDF filtrs."), readable);
                    form.Search.Enabled = readable;
                };
                form.ShowDialog(this); lifetime.Cancel();
                if (requested >= 0 && CurrentPath == path) NavigateToPage(requested);
            }
        }
    }
}
