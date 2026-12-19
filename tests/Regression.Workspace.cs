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
            Check(restore.RuleFor(root).Key==Keys.Alt && restore.RuleFor(root+"-other")==null,
                "rules apply to the folder itself without matching a sibling with the same prefix");
            restore.Rules.Add(new FolderRule(Path.Combine(root,"child"),720,15,0,Keys.Control));
            Check(restore.RuleFor(Path.Combine(root,"CHILD")).Key==Keys.Control &&
                restore.RuleFor(Path.Combine(root,"child","image.png")).Delay==15 &&
                restore.RuleFor(Path.Combine(root,"children")).Delay==180,"most specific matching folder wins");
            CheckFolderContents(root);
            string backup=File.ReadAllText(file);
            File.WriteAllText(file, backup.Substring(0,backup.IndexOf("schema=2", StringComparison.Ordinal)));
            restore=AppSettings.Import(file,false);
            Check(!restore.QuickLook && restore.DelayMs==900 && restore.OptionsFor(".mp4").Volume==42,"v2.1 backups keep custom values and receive new defaults");
            string archive=Path.Combine(root,"sample.zip");
            using (var stream=File.Create(archive))
            using (var zip=new ZipArchive(stream,ZipArchiveMode.Create))
            {
                for (int i=0;i<300;i++) zip.CreateEntry("images/item-"+i+".png");
                using (var last=zip.CreateEntry("docs/final.pdf").Open()) last.Write(new byte[2048],0,2048);
            }
            var listing=ArchiveListing.Load(new FileInfo(archive),CancellationToken.None);
            Check(listing.TableRows.Length==301 && listing.TableRows[300][0]=="docs/final.pdf","search can reach an entry after 300 rows");
            CheckBookOrder();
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

        private static void CheckBookOrder()
        {
            foreach (bool broken in new[]{false,true})
            using (var buffer=new MemoryStream())
            {
                using (var book=new ZipArchive(buffer,ZipArchiveMode.Create,true))
                {
                    Action<string,string> add=(name,text)=>{
                        using (var writer=new StreamWriter(book.CreateEntry(name).Open())) writer.Write(text);
                    };
                    add("META-INF/container.xml","<container><rootfiles><rootfile full-path='OPS/book.opf'/></rootfiles></container>");
                    add("OPS/book.opf",broken ? "<invalid>" :
                        "<package xmlns='http://www.idpf.org/2007/opf'><manifest>" +
                        "<item id='two' href='../Text/part%202.xhtml#top'/><item id='ten' href='../Text/part%2010.xhtml'/>" +
                        "<item id='extra' href='../Text/bonus.xhtml'/></manifest>" +
                        "<spine><itemref idref='extra' linear='no'/><itemref idref='ten'/><itemref idref='two'/></spine></package>");
                    add("Text/part 10.xhtml","Ten"); add("Text/bonus.xhtml","Other"); add("Text/part 2.xhtml","Two");
                }
                buffer.Position=0;
                using (var book=new ZipArchive(buffer,ZipArchiveMode.Read))
                {
                    var names=BookContents.Pages(book,false).Select(p=>p.Name);
                    if (broken) Check(names.SequenceEqual(new[]{"bonus.xhtml","part 2.xhtml","part 10.xhtml"}),
                        "invalid EPUB metadata falls back to numeric file order");
                    else Check(names.SequenceEqual(new[]{"part 10.xhtml","part 2.xhtml","bonus.xhtml"}),
                        "EPUB spine order handles relative paths, escaped names, anchors and optional material");
                }
            }
        }

        private static void CheckFolderContents(string root)
        {
            string path=Directory.CreateDirectory(Path.Combine(root,"Photos.jpg")).FullName;
            string sub=Directory.CreateDirectory(Path.Combine(path,"Sub")).FullName;
            string ignored=Directory.CreateDirectory(Path.Combine(path,"Ignored")).FullName;
            File.WriteAllBytes(Path.Combine(sub,"notes.txt"),new byte[120]);
            File.WriteAllBytes(Path.Combine(ignored,"skip.dat"),new byte[900]);
            var settings=new AppSettings { Language="en" };
            settings.SetFolderExcluded(ignored,true);
            settings.SetFormat(".jpg",new FormatOptions { Width=480,Delay=20 });
            settings.SetExtensionDisabled(".jpg",true);
            Check(settings.AllowsPreview(path) && settings.EffectiveOptions(path).Inherits &&
                !settings.AllowsPreview(Path.Combine(path,"test.jpg")),"folder names are independent of file extension filters and sizes");
            for (int i=0;i<4;i++) File.WriteAllBytes(Path.Combine(path,"a"+i+".png"),new byte[] {1,2,3});
            string good=Path.Combine(path,"z.png");
            using (var picture=new Bitmap(24,24))
            using (var g=Graphics.FromImage(picture))
            {
                g.Clear(Color.Lime);
                picture.Save(good,System.Drawing.Imaging.ImageFormat.Png);
            }
            using (var card=FolderCard.Load(path,settings,CancellationToken.None))
                Check(card.Description=="5 files   ·   1 folder" && card.Image.GetPixel(340,76).G>240 &&
                    card.Image.GetPixel(340,76).R<10,"a readable thumbnail fills the first slot even after four broken images");
            var total=FolderCard.Size(path,settings,CancellationToken.None);
            Check(!total.Partial && total.Files==6 && total.Folders==1 && total.Bytes==132+new FileInfo(good).Length,
                "recursive size counts nested local files and skips excluded trees");
            Check(new FolderCard.Totals { Files=21,Folders=11 }.Summary("lv")=="21 fails   ·   11 mapes" &&
                new FolderCard.Totals { Files=1,Folders=1 }.Summary("en")=="1 file   ·   1 folder","localized singular and plural counts");
            bool cancelled=false;
            try { FolderCard.Size(path,settings,new CancellationToken(true)); }
            catch (OperationCanceledException) { cancelled=true; }
            Check(cancelled,"folder size honors cancellation before accessing a directory");
        }

        // DrawToBitmap misses the difference between GDI and DWM alpha on real glass.
        private static void WorkspaceFields()
        {
            using (var background = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual, TopMost = true, BackColor = Color.FromArgb(116,51,113),
                Bounds = Rectangle.Intersect(TestDisplay.WorkingArea, new Rectangle(AtDisplay(40,40), new Size(960,870))) })
            {
                background.Show();
                foreach (string theme in new[] { "glass", "acrylic", "mica", "dark", "light" })
                {
                    float scale = theme == "acrylic" && background.Height >= 800 ? 1.25f : 1f;
                    var settings = new AppSettings { Theme = theme, AccentHex = "c436ad", Language = "en", AnimationsEnabled = false };
                    if (theme == "acrylic" || theme == "mica")
                        settings.Rules.Add(new FolderRule(@"C:\Photos", 960, 240, 50, Keys.Alt));
                    Brand.SetTheme(settings);
                    using (var dialog = new WorkspaceWindow(settings, scale, p => true))
                    {
                        dialog.Owner = background;
                        dialog.TopMost = true;
                        dialog.StartPosition = FormStartPosition.Manual;
                        dialog.Location = AtDisplay(90,80);
                        dialog.Show(); Pump(240);
                        Check(TestDisplay.WorkingArea.Contains(dialog.Bounds), theme + " workspace fields on selected display");
                        Console.WriteLine(theme + " backdrop active: " + WindowBackdrop.IsActive(dialog));
                        for (int i = 0; i < 5; i++)
                        {
                            dialog.SelectSection(i);
                            var page = dialog.Controls["workspace-page-" + i];
                            if (i == 0 && theme == "acrylic")
                            {
                                var apps = (TextBox)page.Controls.Find("pause-apps",true).Single();
                                apps.Focus(); apps.Text = "demo.exe"; apps.SelectionStart = apps.TextLength;
                            }
                            Pump(110);
                            string name = "fields-" + theme + "-" + i + ".png";
                            CaptureScreen(dialog, name);
                            using (var bitmap = new Bitmap(Path.Combine(output, name)))
                            {
                                foreach (var panel in page.Controls.OfType<HoverField>())
                                foreach (Control child in panel.Controls)
                                {
                                    if (!child.Visible || !(child is TextBox || child is Label || child is ListBox)) continue;
                                    // Sample a blank patch just inside and outside the child's upper edge.
                                    var origin = dialog.PointToClient(child.PointToScreen(Point.Empty));
                                    int x = origin.X + (child is TextBox && !(panel is HoverNumberBox) ? child.ClientSize.Width - 14 : 5);
                                    Color a = bitmap.GetPixel(x, origin.Y + 2), b = bitmap.GetPixel(x, origin.Y - 3);
                                    Check(Math.Abs(a.R-b.R) <= 10 && Math.Abs(a.G-b.G) <= 10 && Math.Abs(a.B-b.B) <= 10,
                                        name + " continuous background at " + child.GetType().Name + " " + origin + " " + a + " " + b);
                                }
                            }
                        }
                    }
                }
            }
            Brand.SetTheme("dark");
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
                prefs.FolderPreview=false; preview.Configure(prefs);
                Check(!preview.Visible && preview.CurrentPath==null, "disabling folders closes the current card");
                Check(!preview.ShowImage(root,at,Rectangle.Empty) && !preview.ShowFile(root,at,Rectangle.Empty),
                    "both preview entry points honor the folder preference");
                Check(preview.ShowFile(Path.Combine(root,"Sky.png"),at,Rectangle.Empty),"images inside a disabled folder still open");
                Until(()=>preview.HasImage,5000);
                prefs.FolderPreview=true; preview.Configure(prefs);
                Check(preview.ShowFile(root,at,Rectangle.Empty),"re-enabling folders restores folder cards");
                Until(()=>preview.HasImage,5000);
                var excluded=prefs.Clone(); excluded.SetFolderExcluded(root,true); preview.Configure(excluded);
                Check(!preview.Visible,"excluding a folder hides its card");

            }
            using (var pin=new PreviewWindow(true))
            {
                var options=prefs.Clone();
                pin.Configure(options);
                pin.PinFile(new HoverItem { Path=root },null);
                options.PreviewImages=false;
                pin.Configure(options);
                Until(()=>pin.HasImage,5000);
                Check(Field<Bitmap>(pin,"preview").GetPixel(340,76)==Brand.Surface && Field<object>(pin,"folderTask")==null,
                    "disabling images while a folder is opening discards old thumbnails and skips sibling file navigation");
                options.PreviewImages=true;
                pin.Configure(options);
                Until(()=>pin.HasImage,5000);
                Check(Field<Bitmap>(pin,"preview").GetPixel(340,76)!=Brand.Surface,"pinned thumbnails return when images are enabled");
                options.SetExtensionDisabled(".png",true);
                options.Theme="light";
                options.Language="lv";
                pin.Configure(options);
                Until(()=>pin.HasImage,5000);
                Check(Field<Bitmap>(pin,"preview").GetPixel(340,76).ToArgb()==Color.White.ToArgb() &&
                    Field<string>(pin,"folderSummary").Contains("4 faili"),"pinned card refreshes file filters, theme and language");
                CaptureDialog(pin,"FolderSize","workspace-folder-size.png",400);
            }
            Brand.SetTheme(prefs);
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
            var initial=prefs.Clone();
            initial.Rules.Add(new FolderRule(@"C:\Photos",960,240,50,Keys.Alt));
            initial.Rules.Add(new FolderRule(@"C:\Photos\Exports",1280,100,20,Keys.None));
            var latest=initial.Clone();
            string ruleFile=Path.Combine(output,"edited-rules.ini");
            using (var dialog=new WorkspaceWindow(initial,1,p=>{p.Save(ruleFile);return true;},()=>latest))
            {
                dialog.StartPosition=FormStartPosition.Manual; dialog.Location=AtDisplay(100,100); dialog.Show();
                dialog.SelectSection(2);
                var list=Field<ListBox>(dialog,"rules");
                list.SelectedIndex=0;
                Pump(60); Snapshot(dialog,"workspace-rules.png");
                var width=dialog.Controls["workspace-page-2"].Controls.OfType<HoverNumberBox>().OrderBy(f=>f.Left).First();
                width.Value=1150;
                ((HoverButton)dialog.Controls.Find("update-rule",true).Single()).PerformClick();
                list.SelectedIndex=1;
                Check(width.Value==1280,"switching rules loads the second folder's values");
                latest.FolderPreview=false; latest.VolumePercent=43;
                ((HoverButton)dialog.Controls.Find("workspace-apply",true).Single()).PerformClick();
                var saved=AppSettings.Load(ruleFile);
                Check(saved.Rules.Count==2 && saved.Rules[0].Width==1150 && saved.Rules[1].Width==1280 &&
                    !saved.FolderPreview && saved.VolumePercent==43,"Apply saves the edited rule without overwriting newer preferences");
            }
            var light = prefs.Clone();
            light.Theme = "light"; light.Language = "lv";
            light.Rules.Add(new FolderRule(@"C:\Photos", 960, 240, 50, Keys.Alt));
            Brand.SetTheme(light);
            using (var dialog=new WorkspaceWindow(light,1.25f,p=>true))
            {
                dialog.StartPosition=FormStartPosition.Manual; dialog.Location=AtDisplay(110,90); dialog.Show(); Pump(60);
                Check(TestDisplay.WorkingArea.Contains(dialog.Bounds),"scaled light workspace stays on selected monitor");
                var folders=(HoverToggle)dialog.Controls.Find("type_folders",true).Single();
                folders.PerformClick();
                Check(!Field<AppSettings>(dialog,"draft").FolderPreview && light.FolderPreview,"workspace keeps the folder change in its draft");
                Snapshot(dialog,"workspace-light.png");
                dialog.SelectSection(1);
                var field=dialog.Controls["workspace-page-1"].Controls.OfType<HoverNumberBox>().First();
                field.Controls.OfType<HoverButton>().Single(b=>b.Text=="+").PerformClick();
                Check(Field<AppSettings>(dialog,"draft").OpenMs==light.OpenMs+1,"styled increment updates the duration");
                var editor=field.Controls.OfType<TextBox>().Single();
                editor.Focus(); editor.Text="999";
                Field<System.Collections.Generic.List<HoverButton>>(dialog,"tabs")[2].Focus(); dialog.SelectSection(2); Pump(50);
                Check(Field<AppSettings>(dialog,"draft").OpenMs==800,"leaving duration commits a clamped value");
                var list=Field<ListBox>(dialog,"rules");
                var update=(HoverButton)dialog.Controls.Find("update-rule",true).Single();
                Check(!update.Enabled,"a folder must be selected before updating its rule");
                list.SelectedIndex=0;
                Pump(50); Snapshot(dialog,"workspace-rules-light.png");
                var controls=dialog.Controls["workspace-page-2"].Controls;
                var drafts=controls.OfType<HoverNumberBox>().OrderBy(f=>f.Left).ToArray();
                var key=controls.OfType<WorksheetPicker>().Single();
                Check(drafts.Select(f=>f.Value).SequenceEqual(new[]{960,240,50}) && key.SelectedIndex==3 && update.Enabled,
                    "selection loads all saved folder settings");
                drafts[0].Value=1150; drafts[1].Value=300; drafts[2].Value=15; key.SelectedIndex=2;
                update.PerformClick();
                var edited=Field<AppSettings>(dialog,"draft").Rules.Single();
                Check(list.SelectedIndex==0 && list.SelectedItem==edited && edited.Width==1150 && edited.Delay==300 &&
                    edited.Key==Keys.Control && edited.Volume==15 && light.Rules.Single().Width==960,
                    "editing a rule updates the draft in place and leaves the original settings intact");
                var empty = dialog.Controls.Find("no-rules",true).Single();
                Check(!empty.Visible,"empty message is hidden for populated folder rules");
                ((HoverButton)dialog.Controls.Find("remove-rule",true).Single()).PerformClick();
                Check(empty.Visible && !update.Enabled && Field<AppSettings>(dialog,"draft").Rules.Count==0 && light.Rules.Count==1,
                    "removing the last rule restores the empty message and does not change settings until Apply");
            }
            Brand.SetTheme(prefs);
            string prefsFile=Path.Combine(output,"folder-toggle.ini");
            Action<AppSettings> save=value=>{ prefs=value.Clone(); prefs.Save(prefsFile); };
            using (var owner=new SettingsWindow(prefs,false,save,null))
            {
                owner.ShowCentered(at); Pump(80);
                var toggle=Field<HoverToggle[]>(owner,"typeToggles").Single(t=>t.Name=="type_folders");
                toggle.PerformClick(); Pump(60);
                Check(!toggle.Checked && !AppSettings.Load(prefsFile).FolderPreview && prefs.PreviewImages,
                    "folder switch saves immediately without disabling images");
                CheckToggleSpacing(owner);
                Snapshot(owner,"workspace-main.png");
                var latvian = prefs.Clone(); latvian.Language="lv"; latvian.Theme="light";
                owner.UpdateSettings(latvian); Pump(60);
                Check(toggle.Text=="Mapes" && !toggle.Checked,"Latvian folder switch displays the saved state");
                Snapshot(owner,"workspace-main-lv.png");
                var lightEnglish=prefs.Clone(); lightEnglish.Theme="light";
                owner.UpdateSettings(lightEnglish); Pump(60);
                Snapshot(owner,"workspace-main-light.png");
                owner.UpdateSettings(prefs); Pump(60);
                using(var tray=new TrayMenu(()=>prefs,()=>false,save,delegate{},delegate{},delegate{}))
                {
                    var item=(ToolStripMenuItem)((ToolStripMenuItem)tray.Items["file-types"]).DropDownItems["type_folders"];
                    item.PerformClick();
                    owner.UpdateSettings(prefs);
                    Check(toggle.Checked && AppSettings.Load(prefsFile).FolderPreview,"tray and main window share the folder preference");
                }
                owner.ShowPersonalization(1);
                var panel=Field<PersonalizationWindow>(owner,"personalization");
                prefs.SetFormat(".mp4",new FormatOptions { Width=600, Delay=333, Volume=42 });
                panel.UpdateSettings(prefs);
                Field<ListBox>(panel,"formats").SelectedItem=".mp4"; Pump(50);
                var choices=Field<WorksheetPicker[]>(panel,"fields");
                Check(choices.Take(3).All(c=>c.SelectedIndex>0),"custom width, delay and volume are not shown as inherited");
                var navigation=Field<HoverButton>(panel,"workspace");
                Check(navigation.Top>Field<Panel[]>(panel,"pages")[1].Bottom && navigation.Bottom<panel.ClientSize.Height &&
                    TestDisplay.WorkingArea.Contains(panel.Bounds),"Workspace opens from a separate row below the personalization pages");
                Snapshot(panel,"workspace-formats.png");
                using (var timer = new System.Windows.Forms.Timer { Interval=150 })
                {
                    timer.Tick += delegate
                    {
                        timer.Stop();
                        var dialog = Application.OpenForms.OfType<WorkspaceWindow>().Single();
                        Check(TestDisplay.WorkingArea.Contains(dialog.Bounds),"Workspace opens on the owner's monitor");
                        ((HoverToggle)dialog.Controls.Find("type_folders",true).Single()).PerformClick();
                        using (var tray=new TrayMenu(()=>prefs,()=>false,save,delegate{},delegate{},delegate{}))
                            ((ToolStripMenuItem)tray.Items["autoplay"]).PerformClick();
                        owner.UpdateSettings(prefs);
                        ((HoverButton)dialog.Controls.Find("workspace-apply",true).Single()).PerformClick();
                    };
                    timer.Start();
                    navigation.PerformClick();
                    Check(!toggle.Checked && !AppSettings.Load(prefsFile).FolderPreview,"workspace Apply updates the main folder switch");
                    Check(!AppSettings.Load(prefsFile).AutoPlayMedia,"workspace Apply preserves an autoplay change made in the tray");
                }
                prefs.FolderPreview=true; prefs.AutoPlayMedia=true;
                panel.Close();
                owner.FitToArea(TestDisplay.WorkingArea,1.25f); Pump(60);
                CheckToggleSpacing(owner);
                Snapshot(owner,"settings-spacing-125.png");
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
                    {
                        foreach (int i in new[]{10,2})
                        using (var entry=archive.CreateEntry(ext=="cbz" ? "page-"+i+".png" : "chapter-"+i+".xhtml").Open())
                        {
                            if (ext=="cbz") { using (var scene=Scene(i==2?0:1)) scene.Save(entry,System.Drawing.Imaging.ImageFormat.Png); }
                            else using (var writer=new StreamWriter(entry)) writer.Write(i==2 ?
                                "<html><body><h1>Chapter two</h1><p>Morning on the coast.</p><p>The coast road bends north.</p></body></html>" :
                                "<html><body><p>Chapter ten</p></body></html>");
                        }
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
                typeof(HoverContext).GetField("lastPreview",Private).SetValue(context,new HoverItem { Path=root });
                Call(context,"PinPreview");
                Until(()=>pins.Count==3 && pins[2].HasImage,5000);
                prefs.FolderPreview=false;
                Call(context,"ConfigurePins");
                Pump(80);
                Check(pins.Count==2 && pins.All(p=>File.Exists(p.CurrentPath)),"disabling folders closes only the pinned folder");
                Call(context,"PinPreview");
                Check(pins.Count==2,"pin shortcut cannot reopen a disabled folder");
                prefs.FolderPreview=true;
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

        private static void CheckReaderSearch(Form dialog, bool pdf)
        {
            var search=dialog.Controls.Find("tool-search",true).OfType<TextBox>().Single();
            var reader=(TextBox)dialog.Controls.Find("document-reader",true).Single();
            var count=dialog.Controls.Find("match-count",true).Single();
            var previous=(HoverButton)dialog.Controls.Find("match-previous",true).Single();
            var next=(HoverButton)dialog.Controls.Find("match-next",true).Single();
            if (pdf)
            {
                var pages=dialog.Controls.OfType<ListView>().Single();
                Until(()=>reader.Text.Contains("Desktop Hover") && pages.Items.Count==2 && pages.Items[1].ImageIndex>=0,10000);
                Check(pages.Items[0].ImageIndex==0,"PDF page numbers retain their thumbnails");
            }
            else Check(reader.Text.Contains("Chapter two"),"EPUB chapter 2 precedes chapter 10");
            string term=pdf ? "O" : "COAST";
            search.Text=term;
            int first=reader.SelectionStart;
            Check(count.Text=="1 / 2" && reader.SelectedText.ToUpperInvariant()==term && !reader.HideSelection,
                "typing highlights the first case-insensitive result without moving focus");
            previous.PerformClick();
            Check(count.Text=="2 / 2" && reader.SelectionStart>first,"previous match wraps to the last result");
            next.PerformClick();
            Check(reader.SelectionStart==first && count.Text=="1 / 2","next match wraps to the first result");
            Call(dialog,"ProcessCmdKey",new Message(),Keys.Shift | Keys.F3);
            Check(count.Text=="2 / 2","Shift+F3 searches backwards from any control");
            Call(dialog,"ProcessCmdKey",new Message(),Keys.F3);
            Check(count.Text=="1 / 2","F3 searches forwards");
            Call(dialog,"ProcessCmdKey",new Message(),Keys.Control | Keys.F);
            Check(search.Focused && search.SelectedText==term,"Ctrl+F focuses and selects the current query");
            Call(dialog,"ProcessCmdKey",new Message(),Keys.Enter);
            Check(count.Text=="2 / 2" && search.Focused,"Enter steps forward without leaving the search field");
            if (!pdf)
            {
                var chapters=dialog.Controls.OfType<ListBox>().Single();
                chapters.SelectedIndex=1;
                Check(reader.Text.Contains("Chapter ten") && search.Text==term && count.Text=="No matches",
                    "switching chapters reuses the query and discards stale results");
                chapters.SelectedIndex=0;
                Check(count.Text=="1 / 2","reopening the first chapter rebuilds the match list");
            }
            search.Text="unmatched";
            Check(!previous.Enabled && !next.Enabled && count.Text=="No matches" && reader.SelectionLength==0,
                "a missing query displays a message and clears stale selection");
            Call(dialog,"ProcessCmdKey",new Message(),Keys.Escape);
            Check(dialog.Visible && search.TextLength==0 && count.Text=="","Escape clears a nonempty search first");
            search.Text=pdf ? "Hover" : "coast";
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
                    if (file=="workspace-folder-size.png")
                        Check(dialog.Controls["item-count"].Text=="4 faili   ·   0 mapes" &&
                            dialog.Controls["total-size"].Text.Contains("B"),"compact folder size window shows bytes and counts");
                    if (file=="workspace-cbz.png")
                        Check(dialog.Controls.OfType<PictureBox>().Single().Image!=null,"CBZ shows the embedded PNG");
                    if (file=="workspace-cbz.png")
                        Check(dialog.Controls.OfType<ListBox>().Single().Items[0].ToString()=="page-2.png","CBZ uses numeric page order");
                    if (file=="workspace-epub.png" || file=="workspace-pages.png")
                        CheckReaderSearch(dialog,file=="workspace-pages.png");
                    if (file=="workspace-archive.png")
                    {
                        var search = dialog.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<HoverSearchBox>().Single();
                        var grid = dialog.Controls.OfType<DataGridView>().Single();
                        var count = dialog.Controls.Find("archive-count",true).Single();
                        var reset = (HoverButton)dialog.Controls.Find("reset-filters",true).Single();
                        Check(grid[0,3].Value.ToString()=="images/item-2.png" && grid.Columns[0].HeaderCell.SortGlyphDirection==SortOrder.Ascending,
                            "archive paths use natural ordering and display sort direction");
                        search.Editor.Text = "final";
                        Check(grid.Rows.Count==1 && count.Text=="1 / 301" && grid[0,0].Value.ToString()=="docs/final.pdf","themed archive search filters entries");
                        search.ClearButton.PerformClick();
                        Check(grid.Rows.Count==301,"clearing the archive search restores all entries");
                        var tree=dialog.Controls.OfType<TreeView>().Single();
                        tree.SelectedNode=tree.Nodes[0].Nodes[0];
                        search.Editor.Text=@"IMAGES\item-10.png";
                        Check(grid.Rows.Count==1 && grid[0,0].Value.ToString()=="images/item-10.png","archive path search accepts Windows separators");
                        search.Editor.Text="final";
                        Check(grid.Rows.Count==0 && count.Text==L10n.Text("en","no_files_found"),"empty archive result is explained");
                        Call(dialog,"ProcessCmdKey",new Message(),Keys.Escape);
                        Check(grid.Rows.Count==300 && reset.Enabled && dialog.Visible,"Escape clears the query and retains the selected folder");
                        reset.PerformClick();
                        Check(grid.Rows.Count==301 && !reset.Enabled && tree.SelectedNode==tree.Nodes[0],"clear filters also resets the folder");
                        var click=new DataGridViewCellMouseEventArgs(1,-1,2,2,new MouseEventArgs(MouseButtons.Left,1,2,2,0));
                        Call(grid,"OnColumnHeaderMouseClick",click);
                        Check(grid[1,300].Value.ToString()=="2 KiB","archive sizes sort numerically");
                        Call(grid,"OnColumnHeaderMouseClick",click);
                        Check(grid[1,0].Value.ToString()=="2 KiB" && grid.Columns[1].HeaderCell.SortGlyphDirection==SortOrder.Descending,
                            "descending sort keeps the header and data in sync");
                    }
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
