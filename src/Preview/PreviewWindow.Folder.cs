using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private ToolStripButton previousFile, nextFile;
        private ToolStripLabel filePosition;
        private ToolStripSeparator fileSeparator;
        private FolderPicker filePicker;
        private string pendingPickerQuery;
        private HoverItem folderOrigin;
        private CancellationTokenSource folderCancellation;
        private Task<string[]> folderTask;
        private string[] folderFiles;
        private int folderIndex = -1, pendingSteps;
        private PlaybackBookmark pinPlayback;

        internal sealed class PlaybackBookmark
        {
            internal string Path;
            internal TimeSpan Position;
            internal bool Paused;
            internal int Slide = -1;
        }

        internal PlaybackBookmark CapturePlayback()
        {
            if (documentSlides != null && documentSlides.Length > 0)
                return new PlaybackBookmark { Path = CurrentPath, Slide = documentSlideIndex, Paused = playbackPaused };
            if (media == null || !media.IsOpen || mediaState == "media_ended") return null;
            return new PlaybackBookmark { Path = CurrentPath, Position = PlaybackPosition, Paused = playbackPaused };
        }

        private void InitializeFileButtons()
        {
            previousFile = AddAction("←", "previous_file", () => BrowseFile(-1));
            filePosition = new ToolStripLabel { Name = "choose-file", IsLink = true,
                LinkBehavior = LinkBehavior.HoverUnderline, AccessibleRole = AccessibleRole.PushButton };
            filePosition.Click += delegate { ShowFilePicker(); };
            toolbar.Items.Add(filePosition);
            nextFile = AddAction("→", "next_file", () => BrowseFile(1));
            fileSeparator = new ToolStripSeparator();
            toolbar.Items.Add(fileSeparator);
            UpdateFileButtons();
        }

        internal void PinFile(HoverItem origin, PlaybackBookmark playback)
        {
            bool same = String.Equals(CurrentPath, origin.Path, StringComparison.OrdinalIgnoreCase);
            Point anchor = Cursor.Position;
#if REGRESSION
            anchor = Regression.AtDisplay(300, 300);
#endif
            if (!ShowFile(origin.Path, anchor, Rectangle.Empty)) return;
            if (!same && playback != null && String.Equals(CurrentPath, playback.Path, StringComparison.OrdinalIgnoreCase))
                pinPlayback = playback;
            folderOrigin = origin;
            ReadFolder(false);
            ActivatePinned();
            MovePinToDisplay();
        }

        internal void RestorePlacement(Rectangle bounds)
        {
            entranceMotion.Finish(); Bounds = bounds; pinnedNormalBounds = bounds;
        }

        private void EnableDrop()
        {
            AllowDrop = true;
            DragEnter += delegate(object sender, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            DragDrop += delegate(object sender, DragEventArgs e)
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length == 1 && previewSettings.AllowsPreview(files[0]) && ShellResolver.Previewable(files[0]))
                    PinFile(new HoverItem { Path = files[0] }, null);
            };
        }

        private bool waitForRestore;

        private void MovePinToDisplay()
        {
            var target = previewSettings.PreferredScreen();
            waitForRestore = target != null && WindowState == FormWindowState.Minimized;
            if (target == null || !Visible || waitForRestore ||
                Screen.FromControl(this).DeviceName == target.DeviceName) return;
            MoveToScreen(target);
        }

        internal void MoveToScreen(Screen target)
        {
            entranceMotion.Finish();
            Rectangle source = Screen.FromControl(this).WorkingArea;
            bool maximized = WindowState == FormWindowState.Maximized;
            if (maximized) WindowState = FormWindowState.Normal;
            Rectangle work = target.WorkingArea;
            scale = GetScale(work.Location);
            SetFonts();
            MinimumSize = new Size(Math.Min(Px(520), work.Width), Math.Min(Px(360), work.Height));
            int width = Math.Min(Width, work.Width), height = Math.Min(Height, work.Height);
            double x = (Left - source.Left) / (double)Math.Max(1, source.Width - Width);
            double y = (Top - source.Top) / (double)Math.Max(1, source.Height - Height);
            Bounds = new Rectangle(work.Left + (int)(Math.Min(1, Math.Max(0, x)) * (work.Width - width)),
                work.Top + (int)(Math.Min(1, Math.Max(0, y)) * (work.Height - height)), width, height);
            pinnedNormalBounds = Bounds;
            if (maximized) WindowState = FormWindowState.Maximized;
            LayoutInteractive();
        }

        private void ClearFolder()
        {
            CancelAdjacent();
            pendingPickerQuery = null;
            CloseFilePicker();
            if (folderCancellation != null)
            {
                folderCancellation.Cancel();
                folderCancellation.Dispose();
                folderCancellation = null;
            }
            folderOrigin = null; folderTask = null; folderFiles = null;
            folderIndex = -1; pendingSteps = 0;
        }

        private CancellationTokenSource preload;
        private void PrepareAdjacent()
        {
            CancelAdjacent();
            preload = new CancellationTokenSource();
            FolderOrder.Prepare(folderFiles, folderIndex, preload.Token);
        }
        private void CancelAdjacent()
        {
            if (preload != null) { preload.Cancel(); preload.Dispose(); preload = null; }
        }

        private void ReadFolder(bool fresh)
        {
            if (folderOrigin == null || CurrentPath == null) return;
            if (showingFolder) { ClearFolder(); UpdateFileButtons(); return; }
            var origin = new HoverItem { Root = folderOrigin.Root, Tab = folderOrigin.Tab, Path = CurrentPath };
            ClearFolder();
            folderOrigin = origin;
            var settings = previewSettings.Clone();
            var completion = new TaskCompletionSource<string[]>();
            folderTask = completion.Task;
            folderCancellation = new CancellationTokenSource();
            var token = folderCancellation.Token;
            // Keep Shell objects on their own STA. A slow folder must not delay
            // the first frame, hover requests or disposal of the pinned window.
            var worker = new Thread(delegate()
            {
                try
                {
                    completion.SetResult(FolderOrder.Load(origin, settings, token, fresh));
                }
                catch (OperationCanceledException) { completion.TrySetCanceled(); }
                catch (Exception error)
                {
                    if (!token.IsCancellationRequested) AppLog.PreviewError("Reading folder", origin.Path, error);
                    completion.TrySetResult(new string[0]);
                }
            }) { IsBackground = true, Name = "Desktop Hover file order" };
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
            UpdateFileButtons();
        }

        private void CompleteFolderLoad()
        {
            if (folderTask == null || !folderTask.IsCompleted) return;
            var completed = folderTask; folderTask = null;
            folderCancellation.Dispose(); folderCancellation = null;
            if (completed.IsCanceled || CurrentPath == null) return;
            folderFiles = completed.Result;
            folderIndex = Array.FindIndex(folderFiles, p => String.Equals(p, CurrentPath, StringComparison.OrdinalIgnoreCase));
            UpdateFileButtons();
            PrepareAdjacent();
            int steps = pendingSteps; pendingSteps = 0;
            if (steps != 0) BrowseFile(steps);
            if (pendingPickerQuery != null)
            {
                string query = pendingPickerQuery;
                pendingPickerQuery = null;
                if (ContainsFocus) ShowFilePicker(query);
            }
        }

        private void UpdateFileButtons()
        {
            bool show = folderIndex >= 0 && folderFiles != null && folderFiles.Length > 1;
            previousFile.Visible = nextFile.Visible = filePosition.Visible = fileSeparator.Visible = show;
            if (!show) return;
            previousFile.Enabled = folderIndex > 0;
            nextFile.Enabled = folderIndex + 1 < folderFiles.Length;
            previousFile.AccessibleName = previousFile.ToolTipText = L10n.Text(language, "previous_file") + " (Alt+←)";
            nextFile.AccessibleName = nextFile.ToolTipText = L10n.Text(language, "next_file") + " (Alt+→)";
            filePosition.Text = (folderIndex + 1) + " / " + folderFiles.Length;
            filePosition.LinkColor = Brand.Text; filePosition.ActiveLinkColor = Brand.Accent;
            filePosition.AccessibleName = filePosition.ToolTipText = String.Format(L10n.Text(language, "file_position"),
                folderIndex + 1, folderFiles.Length) + "  ·  " + L10n.Text(language, "choose_file") + " (Ctrl+K)";
        }

        private void CloseFilePicker()
        {
            if (filePicker != null) filePicker.Close();
        }

        private void ShowFilePicker(string query = "")
        {
            if (filePicker != null) { CloseFilePicker(); return; }
            if (folderTask != null) { pendingPickerQuery = query; return; }
            if (folderIndex < 0 || folderFiles == null || folderFiles.Length < 2 || !Visible) return;
            if (pageInput.Available) EndPageJump();
            if (sheetPicker.DroppedDown) sheetPicker.DroppedDown = false;
            var files = folderFiles;
            var picker = new FolderPicker(files, folderIndex, language, scale, delegate(int index)
            {
                // A direct choice must never silently open a neighbour if the file disappeared.
                if (folderFiles != files || index == folderIndex || CurrentPath == null) return;
                if (!TryBrowseFile(index))
                {
                    ReadFolder(true);
                    if (Visible) contentTip.Show(L10n.Text(language, "file_unavailable"), this, Px(14), Px(88), 2400);
                }
            }, delegate(string filter)
            {
                if (folderFiles != files || CurrentPath == null) return;
                Focus();
                ReadFolder(true);
                pendingPickerQuery = filter;
            });
            filePicker = picker;
            picker.Closed += delegate
            {
                filePicker = null;
                // WinForms still reparents the popup handle after raising Closed.
                picker.BeginInvoke((MethodInvoker)picker.Dispose);
            };
            picker.ShowAt(toolbar, filePosition.Bounds, query);
        }

        private bool TryBrowseFile(int index)
        {
            string path = folderFiles[index];
            if (!previewSettings.Allows(path) || !ShellResolver.IsLocalFile(path)) return false;
            if (pageInput.Available) EndPageJump();
            Focus();
            if (!ShowFile(path, Location, Rectangle.Empty)) return false;
            entranceMotion.SwitchAt(Location);
            folderIndex = index;
            PrepareAdjacent();
            UpdateFileButtons();
            return true;
        }

        private void BrowseFile(int steps)
        {
            CloseFilePicker();
            if (folderTask != null) { pendingSteps += steps; return; }
            if (folderIndex < 0 || folderFiles == null || steps == 0) return;
            int direction = Math.Sign(steps);
            int index = Math.Max(0, Math.Min(folderFiles.Length - 1, folderIndex + steps));
            if (index == folderIndex) return;
            bool stale = false;
            // Opening a file can clear the preview and its folder on failure.
            while (folderFiles != null && index >= 0 && index < folderFiles.Length)
            {
                if (TryBrowseFile(index)) break;
                stale = true;
                index += direction;
            }
            if (stale) ReadFolder(true);
        }
    }
}
