using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Xml;
using Windows.Data.Json;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private TreeView NewTree()
        {
            var tree = new TreeView { Dock = DockStyle.Fill, HideSelection = false, BackColor = Brand.Surface,
                ForeColor = Brand.Text, LineColor = Brand.Border, BorderStyle = BorderStyle.None, ItemHeight = Px(29) };
            UiDrawing.BindNativeTheme(tree);
            return tree;
        }

        internal static string HumanBytes(string value)
        {
            long bytes;
            if (!Int64.TryParse(value.Split(' ')[0],out bytes)) return value;
            string[] units = { "B","KiB","MiB","GiB","TiB","PiB","EiB" };
            int index = 0;
            double size = bytes;
            while (size >= 1024 && index < units.Length - 1) { size /= 1024; index++; }
            return size.ToString("0.##") + " " + units[index];
        }

        private void OpenGrid()
        {
            bool archive = ArchiveListing.Supports(CurrentPath);
            var rows = textPreview == null ? null : textPreview.TableRows;
            var model = sheetGrid ?? new SheetGrid { Rows = rows.Length, Columns = textPreview.TableColumns,
                Cell = (r,c) => c < rows[r].Length ? rows[r][c] : "" };
            using (var form = ToolWindow(archive ? LabelFor("Browse archive","Arhīvs") : LabelFor("Select cells","Atlasīt šūnas")))
            {
                var grid = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                    MultiSelect = true, ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText,
                    ReadOnly = true, BackgroundColor = Brand.Background, BorderStyle = BorderStyle.None, VirtualMode = true,
                    AllowUserToResizeColumns = true, GridColor = Brand.Border, RowHeadersWidth = Px(54),
                    EnableHeadersVisualStyles = false, RowHeadersVisible = !archive, ColumnHeadersHeight = Px(32),
                    ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
                    RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single };
                foreach (ScrollBar bar in grid.Controls.OfType<ScrollBar>()) UiDrawing.BindNativeTheme(bar);
                grid.DefaultCellStyle.Padding = new Padding(Px(6),0,Px(6),0);
                grid.DefaultCellStyle.BackColor = Brand.Surface; grid.DefaultCellStyle.ForeColor = Brand.Text;
                grid.DefaultCellStyle.SelectionBackColor = Brand.AccentFill; grid.DefaultCellStyle.SelectionForeColor = Brand.AccentMark(Color.White);
                grid.ColumnHeadersDefaultCellStyle.BackColor = Brand.HoverSurface; grid.ColumnHeadersDefaultCellStyle.ForeColor = Brand.Text;
                grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Brand.SelectedSurface;
                grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Brand.Accent;
                grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(Px(6),0,Px(6),0);
                grid.RowHeadersDefaultCellStyle = grid.ColumnHeadersDefaultCellStyle;
                grid.RowTemplate.Height = Px(27);
                var strip = SearchStrip();
                var freeze = archive ? null : new HoverCheckBox { UiScale = scale, Text = LabelFor("Freeze first row","Fiksēt pirmo rindu"),
                    Height = Px(34), Width = Px(186), Checked = true };
                string filter = LabelFor("Filter","Filtrs");
                var search = archive ? ToolSearch(form, 290, filter) : null;
                var count = archive ? new Label { Name = "archive-count", Width = Px(208), Height = Px(34),
                    TextAlign = ContentAlignment.MiddleCenter, ForeColor = Brand.Muted, AutoEllipsis = true } : null;
                var reset = archive ? new HoverButton { Name = "reset-filters", Text = LabelFor("Clear filters","Notīrīt filtrus"),
                    Compact = true, UiScale = scale, Width = Px(142), Height = Px(34) } : null;
                int offset = 0;
                string startLabel = LabelFor("Start column","Sākuma kolonna");
                var start = !archive && model.Columns > 128 ? new HoverNumberBox(scale, startLabel, 1, model.Columns, 1) : null;
                int[] order = Enumerable.Range(0,model.Rows).ToArray();
                // Sort once per column, then filter the ordered indices on each keystroke.
                int[] byName = archive ? order.OrderBy(i => rows[i][0], ShellResolver.NameOrder).ToArray() : null;
                int[] bySize = null;
                string prefix = "";
                int sortColumn = 0;
                bool ascending = true;
                Action fill = delegate
                {
                    if (archive)
                    {
                        if (sortColumn == 1 && bySize == null)
                            bySize = byName.OrderBy(i => { long n; return Int64.TryParse(rows[i][1].Split(' ')[0],out n) ? n : -1; }).ToArray();
                        string term = search.Editor.Text.Trim().Replace('\\','/');
                        var indices = (sortColumn == 0 ? byName : bySize).Where(i =>
                            rows[i][0].StartsWith(prefix,StringComparison.OrdinalIgnoreCase) &&
                            rows[i][0].IndexOf(term,StringComparison.OrdinalIgnoreCase) >= 0);
                        order = (ascending ? indices : indices.Reverse()).ToArray();
                        count.Text = order.Length == 0 ? L10n.Text(language, "no_files_found") : order.Length + " / " + rows.Length;
                        reset.Enabled = prefix.Length != 0 || search.Editor.TextLength != 0;
                        foreach (DataGridViewColumn column in grid.Columns)
                            column.HeaderCell.SortGlyphDirection = column.Index != sortColumn ? SortOrder.None :
                                ascending ? SortOrder.Ascending : SortOrder.Descending;
                    }
                    grid.RowCount = order.Length;
                    if (order.Length > 0) grid.Rows[0].Frozen = freeze != null && freeze.Checked;
                    grid.Invalidate();
                };
                grid.CellValueNeeded += (s,e) =>
                {
                    if (e.RowIndex < 0 || e.RowIndex >= order.Length) return;
                    string value = model.Cell(order[e.RowIndex],offset+e.ColumnIndex);
                    e.Value = archive && e.ColumnIndex == 1 ? HumanBytes(value) : value;
                };
                Action columns = delegate
                {
                    offset = start == null ? 0 : start.Value - 1;
                    grid.Columns.Clear();
                    for (int i=0; i<Math.Min(128,model.Columns-offset); i++)
                    {
                        int n = offset+i+1;
                        string header = "";
                        while (n > 0) { n--; header = (char)('A'+n%26) + header; n /= 26; }
                        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = archive ?
                            L10n.Text(language, i == 0 ? "archive_path" : "archive_size") : header,
                            Width = Px(archive && i == 0 ? 406 : 128), SortMode = DataGridViewColumnSortMode.Programmatic });
                    }
                    if (archive && grid.ColumnCount > 0) grid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    fill();
                };
                if (archive)
                {
                    var tree = NewTree(); tree.Dock = DockStyle.Left; tree.Width = Px(196);
                    var root = tree.Nodes.Add("/");
                    var paths = new System.Collections.Generic.Dictionary<string,TreeNode>(StringComparer.OrdinalIgnoreCase);
                    foreach (var row in rows)
                    {
                        string[] parts = row[0].Split('/');
                        string path = "";
                        var parent = root;
                        for (int i = 0; i < Math.Min(32,parts.Length-1) && paths.Count < 8192; i++)
                        {
                            path += parts[i] + "/";
                            TreeNode node;
                            if (!paths.TryGetValue(path,out node))
                            { node = parent.Nodes.Add(parts[i]); node.Tag = path; paths[path] = node; }
                            parent = node;
                        }
                    }
                    root.Expand();
                    tree.AfterSelect += (s,e) => { prefix = (string)e.Node.Tag ?? ""; fill(); };
                    search.Editor.TextChanged += delegate { fill(); };
                    reset.Click += delegate { tree.SelectedNode = root; search.Editor.Clear(); search.Editor.Focus(); };
                    grid.ColumnHeaderMouseClick += (s,e) =>
                    {
                        if (e.ColumnIndex < 0 || e.Button != MouseButtons.Left) return;
                        ascending = sortColumn != e.ColumnIndex || !ascending;
                        sortColumn = e.ColumnIndex;
                        fill();
                    };
                    strip.Controls.Add(new Label { Text=filter, Width=Px(64), Height=Px(34), TextAlign=ContentAlignment.MiddleLeft });
                    strip.Controls.AddRange(new Control[] {search, count, reset});
                    form.Controls.Add(tree);
                }
                else
                {
                    strip.Controls.Add(freeze);
                    if (start != null)
                    {
                        strip.Controls.Add(new Label { Text=startLabel, Width=Px(116), Height=Px(34), TextAlign=ContentAlignment.MiddleRight });
                        strip.Controls.Add(start);
                        start.ValueChanged += delegate { columns(); };
                    }
                    strip.Controls.Add(new Label { Text = "Ctrl+C   ·   TSV", ForeColor=Brand.Muted, Width = Px(136), Height=Px(34), TextAlign=ContentAlignment.MiddleCenter });
                    freeze.CheckedChanged += delegate { fill(); };
                }
                form.Controls.Add(grid); grid.BringToFront(); form.Controls.Add(strip);
                columns();
                if (archive) form.Shown += delegate { search.Editor.Focus(); };
                form.ShowDialog(this);
            }
        }

        private void BrowseContents()
        {
            string path = CurrentPath;
            using (var form = ToolWindow(LabelFor("Contents","Saturs")))
            {
                if (Extension == ".cbz" || Extension == ".epub")
                {
                    using (var stream = new FileStream(path,FileMode.Open,FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        if (!DocumentArchiveGuard.IsSafe(stream,CancellationToken.None)) throw new InvalidDataException();
                        using (var archive = new ZipArchive(stream,ZipArchiveMode.Read))
                        {
                            bool comic = Extension == ".cbz";
                            var items = BookContents.Pages(archive, comic);
                            var list = new ListBox { Dock = DockStyle.Left, Width = Px(210), BackColor = Brand.Background, ForeColor = Brand.Text,
                                AccessibleName = comic ? LabelFor("Pages", "Lapas") : LabelFor("Chapters", "Nodaļas"),
                                BorderStyle = BorderStyle.None, IntegralHeight = false };
                            if (!SystemInformation.HighContrast)
                            {
                                list.DrawMode = DrawMode.OwnerDrawFixed;
                                list.ItemHeight = Px(36);
                                list.DrawItem += DrawBookItem;
                            }
                            UiDrawing.BindNativeTheme(list);
                            var box = ReaderBox();
                            var textPanel = ReaderPanel(box); textPanel.Visible = !comic;
                            var image = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Visible = comic };
                            form.Controls.Add(image); form.Controls.Add(textPanel); form.Controls.Add(list);
                            Action<string, bool> setContent = (value, searchable) => box.Text = value;
                            if (!comic)
                            {
                                var toolbar = SearchStrip();
                                toolbar.Controls.Add(new Label { Text = LabelFor("Find in chapter", "Meklēt nodaļā"),
                                    TextAlign = ContentAlignment.MiddleLeft, Width = Px(196), Height = Px(34) });
                                setContent = ReaderSearch(form, toolbar, box);
                                form.Controls.Add(toolbar);
                            }
                            image.Disposed += delegate { if (image.Image != null) image.Image.Dispose(); };
                            list.SelectedIndexChanged += delegate
                            {
                                if (list.SelectedIndex < 0) return;
                                try
                                {
                                    textPanel.Visible = !comic; image.Visible = comic;
                                    var entry = items[list.SelectedIndex];
                                    using (var input = entry.Open())
                                    using (var buffer = new MemoryStream())
                                    {
                                        var bytes = new byte[16384];
                                        int read;
                                        while ((read = input.Read(bytes,0,bytes.Length)) > 0)
                                        {
                                            if (buffer.Length + read > entry.Length) throw new InvalidDataException();
                                            buffer.Write(bytes,0,read);
                                        }
                                        buffer.Position = 0;
                                        if (comic)
                                        {
                                            var frame = System.Windows.Media.Imaging.BitmapFrame.Create(buffer,
                                                System.Windows.Media.Imaging.BitmapCreateOptions.DelayCreation,System.Windows.Media.Imaging.BitmapCacheOption.None);
                                            if ((long)frame.PixelWidth*frame.PixelHeight > 24000000) throw new InvalidDataException();
                                            buffer.Position=0;
                                            using (var source = Image.FromStream(buffer))
                                            {
                                                var old = image.Image;
                                                image.Image = new Bitmap(source);
                                                if (old != null) old.Dispose();
                                            }
                                        }
                                        else
                                        {
                                            var xml = SafeXml(Encoding.UTF8.GetString(buffer.ToArray()));
                                            string chapter = String.Join("\r\n\r\n",xml.SelectNodes("//*[local-name()='p' or local-name()='h1' or local-name()='h2' or local-name()='li']")
                                                .Cast<XmlNode>().Select(node => node.InnerText));
                                            setContent(chapter.Length == 0 ? xml.InnerText : chapter, true);
                                        }
                                    }
                                }
                                catch (Exception ex) { textPanel.Visible=true; image.Visible=false; setContent(ex.Message, false); }
                            };
                            list.Items.AddRange(items.Select(x=>x.FullName).ToArray());
                            if (items.Length > 0) list.SelectedIndex=0;
                            else { textPanel.Visible=true; image.Visible=false; setContent(LabelFor("No supported pages found.","Nav atrastas atbalstītas lapas."),false); }
                            form.ShowDialog(this);
                        }
                    }
                    return;
                }
                string text;
                using (var input = new FileStream(path, FileMode.Open,FileAccess.Read,FileShare.ReadWrite | FileShare.Delete))
                {
                    if (input.Length > 1048576) throw new InvalidDataException("Tree view limit   1 MiB");
                    using (var reader = new StreamReader(input)) text = reader.ReadToEnd();
                }
                var tree = NewTree(); form.Controls.Add(tree);
                int budget = 10000;
                if (Extension == ".json") JsonTree(tree.Nodes,"$", JsonValue.Parse(text),0,ref budget);
                else XmlTree(tree.Nodes,SafeXml(text).DocumentElement,0,ref budget);
                if (tree.Nodes.Count > 0) tree.Nodes[0].Expand();
                form.ShowDialog(this);
            }
        }

        private void DrawBookItem(object sender, DrawItemEventArgs e)
        {
            var list = (ListBox)sender;
            if (e.Index < 0 || e.Index >= list.Items.Count) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(Brand.Background)) e.Graphics.FillRectangle(brush,e.Bounds);
            var row = Rectangle.Inflate(e.Bounds,-Px(6),-Px(2));
            if (selected) SettingsWindow.FillRound(e.Graphics, row, Px(7), Brand.SelectedSurface);
            TextRenderer.DrawText(e.Graphics, list.GetItemText(list.Items[e.Index]), list.Font,
                Rectangle.Inflate(row,-Px(8),0), selected ? Brand.Accent : Brand.Text,
                TextFormatFlags.PathEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
        }

        private static XmlDocument SafeXml(string text)
        {
            var xml = new XmlDocument { XmlResolver = null };
            using (var input = XmlReader.Create(new StringReader(text.TrimStart('\uFEFF')),new XmlReaderSettings
                { DtdProcessing=DtdProcessing.Ignore, XmlResolver=null, MaxCharactersInDocument=1048576 }))
                xml.Load(input);
            return xml;
        }
        private static void XmlTree(TreeNodeCollection parent, XmlNode value, int depth, ref int budget)
        {
            if (--budget < 0 || depth >= 64) return;
            var node = parent.Add(value.NodeType == XmlNodeType.Text ? value.Value : value.Name);
            if (value.Attributes != null) foreach (XmlAttribute a in value.Attributes)
                if (--budget > 0) node.Nodes.Add(a.Name + " = " + a.Value);
            foreach (XmlNode child in value.ChildNodes) XmlTree(node.Nodes,child,depth+1,ref budget);
        }
        private static void JsonTree(TreeNodeCollection parent, string key, IJsonValue value, int depth, ref int budget)
        {
            if (--budget < 0 || depth >= 64) return;
            if (value.ValueType == JsonValueType.Object)
            {
                var node = parent.Add(key);
                foreach (var entry in value.GetObject()) JsonTree(node.Nodes,entry.Key,entry.Value,depth+1,ref budget);
            }
            else if (value.ValueType == JsonValueType.Array)
            {
                var node = parent.Add(key); int i=0;
                foreach (var entry in value.GetArray()) JsonTree(node.Nodes,"["+(i++)+"]",entry,depth+1,ref budget);
            }
            else parent.Add(key + "   " + value.Stringify());
        }
    }
}
