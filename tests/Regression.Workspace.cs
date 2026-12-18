using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Text;
using System.Windows.Media.Imaging;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static void Version22Data()
        {
            string root = Directory.CreateDirectory(Path.Combine(output,"2.2-data")).FullName;
            string file = Path.Combine(root,"prefs.ini");
            var prefs = new AppSettings { DelayMs=900, QuickLook=true, PauseFullscreen=true, RestorePins=true,
                PauseApps="edit.exe", Placement=4, Theme="system", OpenMs=245, SwitchStyle=1 };
            prefs.SetFormat(".mp4",new FormatOptions { Width=600, Delay=333, Volume=42 });
            prefs.Rules.Add(new FolderRule(root,960,180,25,Keys.Alt));
            prefs.Save(file);
            var restore=AppSettings.Import(file,false);
            Check(restore.QuickLook && restore.PauseFullscreen && restore.PauseApps=="edit.exe" && restore.RestorePins &&
                restore.SwitchStyle==1 && restore.OpenMs==245 && restore.Placement==4,"workspace preferences round-trip");
            Check(restore.RuleFor(file).Key==Keys.Alt && restore.EffectiveOptions(file).Width==960 &&
                restore.EarliestDelay==180,"folder activation and size override defaults");
            string backup=File.ReadAllText(file);
            File.WriteAllText(file, backup.Substring(0,backup.IndexOf("schema=2", StringComparison.Ordinal)));
            restore=AppSettings.Import(file,false);
            Check(!restore.QuickLook && restore.DelayMs==900 && restore.OptionsFor(".mp4").Volume==42,"v2.1 backups keep custom values and receive new defaults");
            string archive=Path.Combine(root,"sample.zip");
            using (var stream=File.Create(archive))
            using (var zip=new ZipArchive(stream,ZipArchiveMode.Create))
            {
                for (int i=0;i<300;i++) zip.CreateEntry("images/item-"+i+".png");
                zip.CreateEntry("docs/final.pdf");
            }
            var listing=ArchiveListing.Load(new FileInfo(archive),CancellationToken.None);
            Check(listing.TableRows.Length==301 && listing.TableRows[300][0]=="docs/final.pdf","search can reach an entry after 300 rows");
            Check(PreviewWindow.HumanBytes("1048576 B")=="1 MiB","archive sizes use binary units");
            string blend=Path.Combine(root,"preview.blend");
            using (var w=new BinaryWriter(File.Create(blend)))
            {
                w.Write(Encoding.ASCII.GetBytes("BLENDER-v300TEST")); w.Write(16); w.Write(new byte[16]);
                w.Write(1); w.Write(2); w.Write(new byte[]{255,0,0,255,0,0,255,255});
            }
            using (var picture=BlenderThumbnail.Read(blend))
                Check(picture.GetPixel(0,0).B==255 && picture.GetPixel(0,1).R==255,"embedded Blender RGBA thumbnail is upright");
            string wav=Path.Combine(root,"wave.wav"); WriteSilentWav(wav);
            Check(MediaExtras.Wave(wav).Length==180,"bounded PCM waveform sampling");
            string cache=Path.Combine(root,Guid.NewGuid().ToString("N"));
            string metadata=ReleaseJson("v7.4", new byte[]{1,2});
            string response=metadata.Replace("DesktopHover.exe","readme.txt");
            var releases=new ReleaseChecker(cache,()=>response);
            Action check=delegate {
                releases.CheckNow();
                Until(()=>{ releases.Tick(false,DateTime.UtcNow); return !releases.Busy; },3000);
            };
            check(); Check(releases.Available==null,"missing EXE never enables Update");
            response=metadata.Replace("sha256:","sha256:!"); check();
            Check(releases.Available==null,"invalid checksum never enables Update");
            response=metadata; check(); releases.Dismiss(true);
            Check(new ReleaseChecker(cache).Available==null,"skipped version is hidden across restarts");
            check(); Check(releases.Available=="v7.4","manual check can reveal skipped version");
            releases.Dismiss(false);
            Check(new ReleaseChecker(cache).Available==null,"four-hour snooze persists");
            foreach (string ext in new[] {"epub","cbz","cbr","cr2","cr3","nef","arw","ogg","opus","m4b","blend"})
                Check(MediaFiles.Kind("file."+ext)!=MediaKind.None && PreviewFormats.Extensions.Contains("."+ext),"format catalog   "+ext);
        }

        private static void Version22Windows()
        {
            var at=AtDisplay(300,300);
            string root=Directory.CreateDirectory(Path.Combine(output,"Workspace")).FullName;
            var prefs=new AppSettings { Language="en", AnimationsEnabled=false, VolumePercent=0, PinnedDisplay=TestDisplay.DeviceName };
            Brand.SetTheme(prefs);
            string[] names = {"Sky","Forest","Coast","Dawn"};
            for (int i=0;i<4;i++)
                using (var scene=Scene(i)) scene.Save(Path.Combine(root,names[i]+".png"),System.Drawing.Imaging.ImageFormat.Png);
            using (var preview=new PreviewWindow())
            {
                preview.Configure(prefs);
                Check(preview.ShowFile(root, at,Rectangle.Empty),"hover accepts a local folder");
                Until(()=>preview.HasImage,5000);
                Check(TestDisplay.WorkingArea.Contains(preview.Bounds) && Field<string>(preview,"folderSummary").Contains("4 files"),"folder card and tiles on requested monitor");
                Snapshot(preview,"workspace-folder.png");
                var excluded=prefs.Clone(); excluded.SetFolderExcluded(root,true); preview.Configure(excluded);
                Check(!preview.Visible,"excluding a folder hides its card");
                prefs.FolderPreview=false; preview.Configure(prefs);
                Check(!preview.ShowFile(root,at,Rectangle.Empty),"folder previews can be disabled");
                prefs.FolderPreview=true;
            }
            TestSession(prefs,root);
            using (var news = new WhatsNewWindow(prefs,TestDisplay))
            {
                news.Show(); Pump(60); Snapshot(news,"news.png");
                Check(TestDisplay.WorkingArea.Contains(news.Bounds),"illustrated release highlights on selected monitor");
            }
            using (var dialog=new WorkspaceWindow(prefs,1,p=>true))
            {
                dialog.StartPosition=FormStartPosition.Manual; dialog.Location=AtDisplay(100,100); dialog.Show(); Pump(100);
                Check(TestDisplay.WorkingArea.Contains(dialog.Bounds),"workspace stays on selected monitor");
                for (int i=0;i<5;i++)
                {
                    dialog.SelectSection(i); Pump(60); Snapshot(dialog,"workspace-"+i+".png");
                }
            }
            using (var owner=new SettingsWindow(prefs,false,null,null))
            {
                owner.ShowCentered(at); owner.ShowPersonalization(1);
                var panel=Field<PersonalizationWindow>(owner,"personalization");
                prefs.SetFormat(".mp4",new FormatOptions { Width=600, Delay=333, Volume=42 });
                panel.UpdateSettings(prefs);
                Field<ListBox>(panel,"formats").SelectedItem=".mp4"; Pump(50);
                var choices=Field<WorksheetPicker[]>(panel,"fields");
                Check(choices.Take(3).All(c=>c.SelectedIndex>0),"custom width, delay and volume are not shown as inherited");
                Snapshot(panel,"workspace-formats.png");
            }
            using (var window=new PreviewWindow(true))
            {
                window.Configure(prefs);
                string zip=Path.Combine(output,"2.2-data","sample.zip");
                window.ShowFile(zip,at,Rectangle.Empty);
                Until(()=>Field<TextPreviewContent>(window,"textPreview")!=null,5000);
                CaptureDialog(window,"OpenGrid","workspace-archive.png",350);
                string json=Path.Combine(output,"tree.json"); File.WriteAllText(json,"{\"scene\":[1,2,3],\"enabled\":true}");
                window.ShowFile(json,at,Rectangle.Empty);
                Until(()=>Field<TextPreviewContent>(window,"textPreview")!=null,5000);
                CaptureDialog(window,"BrowseContents","workspace-json.png",250);
                foreach (string ext in new[] {"cbz","epub"})
                {
                    string bookPath=Path.Combine(output,"book."+ext);
                    using (var stream=File.Create(bookPath))
                    using (var archive=new ZipArchive(stream,ZipArchiveMode.Create))
                    using (var entry=archive.CreateEntry(ext=="cbz" ? "image.png" : "book.xhtml").Open())
                    {
                        if (ext=="cbz") { using (var scene=Scene(0)) scene.Save(entry,System.Drawing.Imaging.ImageFormat.Png); }
                        else using (var writer=new StreamWriter(entry)) writer.Write("<html><body><p>Chapter one</p></body></html>");
                    }
                    window.ShowFile(bookPath,at,Rectangle.Empty);
                    Until(()=>Field<TextPreviewContent>(window,"textPreview")!=null,5000);
                    CaptureDialog(window,"BrowseContents","workspace-"+ext+".png",250);
                }
                string pdf=Path.Combine(output,"workspace.pdf"); WritePdf(pdf,true);
                string extracted=DocumentPreviewWorker.PdfText(pdf,CancellationToken.None);
                Check(extracted.Contains("Desktop Hover"),"Windows PDF filter extracts the searchable text layer");
                window.ShowFile(pdf,at,Rectangle.Empty); Until(()=>window.HasImage,12000);
                CaptureDialog(window,"PdfTools","workspace-pages.png",1800);
                string book=Path.Combine(output,"test.xlsx"); WriteOfficeFixture(book,true);
                window.ShowFile(book,at,Rectangle.Empty);
                Until(()=>Field<SheetGrid>(window,"sheetGrid")!=null,10000);
                CaptureDialog(window,"OpenGrid","workspace-cells.png",350);
                string video=Path.Combine(output,"workspace.avi"); WriteVideo(video);
                window.ShowFile(video,at,Rectangle.Empty); Until(()=>window.MediaState=="media_playing",15000);
                var session=Field<MediaPlayback>(window,"media");
                session.SetRate(.5);
                Check(Field<System.Windows.Media.MediaPlayer>(session,"player").SpeedRatio==.5,"media speed selection affects player");
                var frame = System.Threading.Tasks.Task.Run(() => MediaExtras.Frame(video, TimeSpan.FromMilliseconds(300)));
                Until(()=>frame.IsCompleted,10000);
                using (var thumbnail = frame.Result)
                {
                    Check(thumbnail != null && thumbnail.Width==176, "video timeline produces a frame for AVI");
                    thumbnail.Save(Path.Combine(output,"workspace-frame.png"));
                }
                string mp4=Path.Combine(Directory.GetParent(output).FullName,"pinned-updates","rewritten.mp4");
                if (File.Exists(mp4))
                {
                    var sample=System.Threading.Tasks.Task.Run(()=>MediaExtras.Frame(mp4,TimeSpan.FromMilliseconds(400)));
                    Until(()=>sample.IsCompleted,15000);
                    using(var image=sample.Result) Check(image!=null,"timeline supports local MP4");
                }
                Call(window,"ToggleFullscreen"); Pump(150);
                Check(window.Bounds==TestDisplay.Bounds,"video fills the requested display");
                Call(window,"ToggleFullscreen"); Pump(150);
                Check(TestDisplay.WorkingArea.Contains(window.Bounds),"leaving full screen restores the pinned window");
                window.Close();
            }
            using (var a=Scene(0))
            using (var b=Scene(1))
            using (var form=new Form { StartPosition=FormStartPosition.Manual, FormBorderStyle=FormBorderStyle.None,
                Bounds=new Rectangle(AtDisplay(220,120),new Size(720,360)) })
            {
                var compare=new CompareSurface(a,b){Dock=DockStyle.Fill};
                form.Controls.Add(compare); form.Show(); Pump(80);
                var gif=new GifBitmapEncoder();
                for (int i=0;i<24;i++)
                {
                    int x=(int)(360+260*Math.Sin(i*Math.PI/12));
                    typeof(CompareSurface).GetField("fraction",Private).SetValue(compare,x/720f);
                    using (var image=new Bitmap(720,360))
                    using (var stream=new MemoryStream())
                    {
                        compare.DrawToBitmap(image,new Rectangle(0,0,720,360));
                        image.Save(stream,System.Drawing.Imaging.ImageFormat.Png); stream.Position=0;
                        var source=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                        var metadata=new BitmapMetadata("gif");
                        metadata.SetQuery("/grctlext/Delay",(ushort)10);
                        gif.Frames.Add(BitmapFrame.Create(source,null,metadata,null));
                    }
                }
                using (var outputStream=File.Create(Path.Combine(output,"workspace-compare.gif")))
                using (var encoded=new MemoryStream())
                {
                    gif.Save(encoded);
                    byte[] data=encoded.ToArray();
                    int header = 13 + ((data[10]&128)!=0 ? 3*(2 << (data[10]&7)) : 0);
                    outputStream.Write(data,0,header);
                    outputStream.Write(new byte[]{33,255,11},0,3);
                    outputStream.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"),0,11);
                    outputStream.Write(new byte[]{3,1,0,0,0},0,5);
                    outputStream.Write(data,header,data.Length-header);
                }
                Check(TestDisplay.Bounds.Contains(form.Bounds),"comparison demo rendered on requested display");
            }
        }

        private static void TestSession(AppSettings original, string root)
        {
            string folder = Directory.CreateDirectory(Path.Combine(output,"session-"+Guid.NewGuid().ToString("N"))).FullName;
            string file=Path.Combine(folder,"preferences.ini");
            var prefs=original.Clone(); prefs.RestorePins=true; prefs.Save(file);
            File.WriteAllText(Path.Combine(folder,"version.txt"),AppInfo.Version);
            var locations = new Rectangle[2];
            using (var context = new HoverContext())
            {
                Field<System.Windows.Forms.Timer>(context,"timer").Stop();
                typeof(HoverContext).GetField("settings",Private).SetValue(context,prefs);
                context.StartServices(file);
                foreach (string name in new[] {"Sky.png","Forest.png"})
                {
                    typeof(HoverContext).GetField("lastPreview",Private).SetValue(context,new HoverItem { Path=Path.Combine(root,name) });
                    Call(context,"PinPreview");
                }
                var pins=Field<System.Collections.Generic.List<PreviewWindow>>(context,"pins");
                Until(()=>pins.Count==2 && pins.All(p=>p.HasImage),8000);
                Call(context,"Tile",true); Pump(120);
                for (int i=0;i<2;i++) locations[i]=pins[i].Bounds;
                Check(!locations[0].IntersectsWith(locations[1]) && locations.All(b=>TestDisplay.WorkingArea.Contains(b)),
                    "side-by-side placement keeps both pinned windows inside the selected display");
                Call(context,"SaveSession");
            }
            using (var context = new HoverContext())
            {
                Field<System.Windows.Forms.Timer>(context,"timer").Stop();
                typeof(HoverContext).GetField("settings",Private).SetValue(context,prefs);
                context.StartServices(file);
                var pins=Field<System.Collections.Generic.List<PreviewWindow>>(context,"pins");
                Until(()=>pins.Count==2 && pins.All(p=>p.HasImage),8000);
                Check(pins[0].Bounds==locations[0] && pins[1].Bounds==locations[1],"session restores both pinned bounds");
                prefs.RestorePins=false; Call(context,"SaveSession");
                Check(!File.Exists(Path.Combine(folder,"session.txt")),"turning restoration off removes the saved local paths on exit");
            }
        }

        private static void CaptureDialog(PreviewWindow owner,string method,string file,int delay)
        {
            using (var timer=new System.Windows.Forms.Timer {Interval=delay})
            {
                bool closed=false;
                timer.Tick+=delegate
                {
                    var dialog=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f!=owner && f.Modal);
                    if (dialog==null) return;
                    timer.Stop(); closed=true;
                    Check(TestDisplay.WorkingArea.Contains(dialog.Bounds),method+" on selected monitor");
                    if (file=="workspace-cbz.png")
                        Check(dialog.Controls.OfType<PictureBox>().Single().Image!=null,"CBZ shows the embedded PNG");
                    if (file=="workspace-epub.png")
                        Check(dialog.Controls.OfType<TextBox>().Single().Text.Contains("Chapter one"),"EPUB shows chapter text");
                    if (file=="workspace-cells.png")
                    {
                        var grid=dialog.Controls.OfType<DataGridView>().Single();
                        Check(grid.Rows[0].Frozen && grid[1,1].Value.ToString()=="640","spreadsheet grid has frozen headings and cached values");
                    }
                    Snapshot(dialog,file);
                    dialog.Close();
                };
                timer.Start(); Call(owner,method); Check(closed,"opens "+method);
            }
        }

        private static Bitmap Scene(int index)
        {
            var result=new Bitmap(720,360);
            using (var g=Graphics.FromImage(result))
            {
                Color sky=new[] {Color.FromArgb(98,86,203),Color.FromArgb(20,120,158),Color.FromArgb(45,99,172),Color.FromArgb(193,72,105)}[index];
                Color horizon=new[] {Color.FromArgb(248,156,174),Color.FromArgb(157,226,194),Color.FromArgb(252,193,142),Color.FromArgb(248,176,112)}[index];
                using (var fill=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,720,360),sky,horizon,90f)) g.FillRectangle(fill,0,0,720,360);
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillEllipse(Brushes.FloralWhite,278,75,116,116);
                for (int k=0;k<4;k++)
                {
                    var points=new Point[124];
                    for (int j=0;j<=120;j++) points[j]=new Point(j*6,(int)(184+39*k+25*Math.Sin(.106*j+k)+20*Math.Cos(.031*j+2*k)+9*Math.Sin(.28*j+k)));
                    points[121]=new Point(720,360); points[122]=new Point(0,360);points[123]=points[0];
                    using (var fill=new SolidBrush(UiMotion.Blend(sky,Color.FromArgb(11,14,39),.25+.21*k))) g.FillPolygon(fill,points);
                }
            }
            return result;
        }
    }
}
