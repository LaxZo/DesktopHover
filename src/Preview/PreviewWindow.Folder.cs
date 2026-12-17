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
            filePosition = new ToolStripLabel();
            toolbar.Items.Add(filePosition);
            nextFile = AddAction("→", "next_file", () => BrowseFile(1));
            fileSeparator = new ToolStripSeparator();
            toolbar.Items.Add(fileSeparator);
            UpdateFileButtons();
        }

        internal void PinFile(HoverItem origin, PlaybackBookmark playback)
        {
            bool same = String.Equals(CurrentPath, origin.Path, StringComparison.OrdinalIgnoreCase);
            if (!ShowFile(origin.Path, Cursor.Position, Rectangle.Empty)) return;
            if (!same && playback != null && String.Equals(CurrentPath, playback.Path, StringComparison.OrdinalIgnoreCase))
                pinPlayback = playback;
            folderOrigin = origin;
            ReadFolder();
            ActivatePinned();
            MovePinToDisplay();
        }

        private void MovePinToDisplay()
        {
            var target = previewSettings.PreferredScreen();
            if (target == null || !Visible || WindowState == FormWindowState.Minimized ||
                Screen.FromControl(this).DeviceName == target.DeviceName) return;
            entranceMotion.Finish();
            bool maximized = WindowState == FormWindowState.Maximized;
            if (maximized) WindowState = FormWindowState.Normal;
            Rectangle work = target.WorkingArea;
            scale = GetScale(work.Location);
            SetFonts();
            MinimumSize = new Size(Math.Min(Px(520), work.Width), Math.Min(Px(360), work.Height));
            int width = Math.Min(Width, work.Width), height = Math.Min(Height, work.Height);
            Bounds = new Rectangle(work.Left + (work.Width - width) / 2, work.Top + (work.Height - height) / 2, width, height);
            pinnedNormalBounds = Bounds;
            if (maximized) WindowState = FormWindowState.Maximized;
            LayoutInteractive();
        }

        private void ClearFolder()
        {
            if (folderCancellation != null)
            {
                folderCancellation.Cancel();
                folderCancellation.Dispose();
                folderCancellation = null;
            }
            folderOrigin = null; folderTask = null; folderFiles = null;
            folderIndex = -1; pendingSteps = 0;
        }

        private void ReadFolder()
        {
            if (folderOrigin == null || CurrentPath == null) return;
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
                    using (var resolver = new ShellResolver { Trace = false })
                        completion.SetResult(resolver.FolderFiles(origin, settings, token));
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
            int steps = pendingSteps; pendingSteps = 0;
            if (steps != 0) BrowseFile(steps);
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
            filePosition.AccessibleName = filePosition.ToolTipText = String.Format(L10n.Text(language, "file_position"),
                folderIndex + 1, folderFiles.Length);
        }

        private void BrowseFile(int steps)
        {
            if (folderTask != null) { pendingSteps += steps; return; }
            if (folderIndex < 0 || folderFiles == null || steps == 0) return;
            int direction = Math.Sign(steps);
            int index = Math.Max(0, Math.Min(folderFiles.Length - 1, folderIndex + steps));
            if (index == folderIndex) return;
            bool stale = false;
            // Opening a file can clear the preview and its folder on failure.
            while (folderFiles != null && index >= 0 && index < folderFiles.Length)
            {
                string path = folderFiles[index];
                if (previewSettings.Allows(path) && ShellResolver.IsLocalFile(path))
                {
                    if (pageInput.Available) EndPageJump();
                    Focus();
                    if (ShowFile(path, Location, Rectangle.Empty))
                    {
                        folderIndex = index;
                        UpdateFileButtons();
                        break;
                    }
                }
                stale = true;
                index += direction;
            }
            if (stale) ReadFolder();
        }
    }
}
