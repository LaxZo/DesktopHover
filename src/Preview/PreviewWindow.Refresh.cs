using System;
using System.Drawing;
using System.Threading.Tasks;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private Task<string> stampTask;
        private int pathRevision, stampRevision, stampRequest, requestedStamp;
        private DateTime nextStampCheck;
        private bool refreshRequested, repinRequested, refreshing;
        private PinnedViewState reloadView;

        private sealed class PinnedViewState
        {
            internal float Zoom;
            internal bool Fit, Paused, ActualSize;
            internal int QuarterTurns;
            internal Point Pan;
            internal int Page, Slide, TextOffset, TextLeft, TableColumn;
            internal char? CsvSeparator;
            internal OfficeViewOptions Office;
            internal TimeSpan Position;
        }

        private PinnedViewState CaptureView()
        {
            return reloadView ?? new PinnedViewState { Zoom = zoom, Fit = fitMode, Pan = pan,
                Paused = playbackPaused, Page = pageIndex, Slide = documentSlideIndex,
                ActualSize = actualSize, QuarterTurns = quarterTurns,
                TextOffset = textOffset, TextLeft = textLeft, TableColumn = tableColumn, CsvSeparator = csvSeparator,
                Office = officeView.Copy(), Position = PlaybackPosition };
        }

        // Establish the baseline before decoding, rather than at the first UI
        // timer tick. Otherwise a quick save can be mistaken for the displayed file.
        private Task<T> StartFileLoad<T>(string path, Func<T> load)
        {
            if (!interactive || contentStamp != null) return Task.Run(load);
            if (stampTask == null || stampRevision != pathRevision) BeginStampCheck(path);
            return stampTask.ContinueWith(_ => load(), TaskScheduler.Default);
        }

        private void BeginStampCheck(string path)
        {
            stampRevision = pathRevision;
            stampRequest = requestedStamp;
            nextStampCheck = DateTime.UtcNow.AddMilliseconds(WindowState == System.Windows.Forms.FormWindowState.Minimized ? 5000 : ContainsFocus ? 750 : 1500);
            bool probeLock = waitingForTextUnlock && !refreshRequested && !repinRequested;
            stampTask = Task.Run(delegate
            {
                try
                {
                    string stamp = PreviewFileStamp.Read(path);
                    if (probeLock && !PreviewFileStamp.IsUnavailable(stamp) && TextPreviewContent.IsStillLocked(path))
                        return null;
                    return stamp;
                }
                catch { return "unavailable|"; }
            });
        }

        // Results from an old path never affect the current preview, even if a
        // slow drive returns late.
        private void CheckFileChanges()
        {
            if (IsDisposed) return;
            if (stampTask != null)
            {
                if (!stampTask.IsCompleted) return;
                string stamp = null;
                try { stamp = stampTask.GetAwaiter().GetResult(); } catch { }
                stampTask = null;
                // A repin can arrive before the first timer tick. Keep the
                // original baseline, but only the new request may finish the repin.
                if (stampRevision == pathRevision && contentStamp == null && !waitingForTextUnlock)
                    contentStamp = stamp;
                if (stampRevision == pathRevision && stampRequest == requestedStamp && CurrentPath != null && stamp != null)
                {
                    bool manual = refreshRequested;
                    refreshRequested = false;
                    bool changed = stamp != contentStamp && (stamp == observedChange || (repinRequested && contentStamp != null));
                    bool unavailable = PreviewFileStamp.IsUnavailable(stamp);
                    bool missing = unavailable && mediaState != "file_unavailable" && stamp == observedChange;
                    repinRequested = false;
                    if (manual || missing || (!IsPreviewLoading && (changed || (waitingForTextUnlock && !unavailable))))
                    {
                        ReloadPinned(stamp);
                        return;
                    }
                    observedChange = stamp;
                }
            }
            if (!interactive || CurrentPath == null || !Visible || stampTask != null ||
                (!refreshRequested && !repinRequested && DateTime.UtcNow < nextStampCheck)) return;
            BeginStampCheck(CurrentPath);
        }

        private void CheckRepinnedFile() { repinRequested = true; requestedStamp++; CheckFileChanges(); }

        private void RefreshPinned()
        {
            if (!interactive || CurrentPath == null || IsDisposed) return;
            ReadFolder(true);
            refreshRequested = true;
            requestedStamp++;
            CheckFileChanges();
        }

        private void ReloadPinned(string stamp)
        {
            string path = CurrentPath; Point cursor = mediaCursor; Rectangle item = mediaItemBounds;
            PinnedViewState view = CaptureView();
            PowerPointPreviewReader.Invalidate(path);
            OfficePreviewReader.Invalidate(path);
            refreshing = true; reloadView = view;
            try
            {
                if (PreviewFileStamp.IsUnavailable(stamp) || !ShowFile(path, cursor, item))
                    ShowUnavailableFile(path, stamp, view);
            }
            finally { refreshing = false; }
        }

        private void ShowUnavailableFile(string path, string stamp, PinnedViewState view)
        {
            ClearPreview(false);
            CurrentPath = path; fileName = System.IO.Path.GetFileName(path); contentStamp = stamp;
            reloadView = view;
            mediaKind = MediaKind.Document; mediaState = "file_unavailable";
            description = L10n.Text(language, mediaState);
            LayoutInteractive(); ShowPreview(); Invalidate();
        }

        private void RestoreViewAfterClear()
        {
            if (!refreshing) { reloadView = null; return; }
            if (reloadView == null) return;
            pageIndex = reloadView.Page;
            csvSeparator = reloadView.CsvSeparator;
            playbackPaused = reloadView.Paused;
            officeView.SheetIndex = reloadView.Office.SheetIndex;
            officeView.SheetName = reloadView.Office.SheetName;
            officeView.ScrollX = reloadView.Office.ScrollX;
            officeView.ScrollY = reloadView.Office.ScrollY;
        }

        private void RestoreLoadedView()
        {
            if (reloadView == null) return;
            PinnedViewState view = reloadView; reloadView = null;
            fitMode = view.Fit; zoom = view.Zoom; pan = view.Pan; textOffset = view.TextOffset; tableColumn = view.TableColumn;
            quarterTurns = CanRotate ? view.QuarterTurns : 0;
            actualSize = CanShowActualSize && view.ActualSize;
            textLeft = view.TextLeft;
            playbackPaused = view.Paused;
            if (media != null && media.IsOpen)
            {
                media.Seek(view.Position);
                if (playbackPaused) media.Pause(); else media.Play();
                mediaState = playbackPaused ? "media_paused" : "media_playing";
            }
            LayoutInteractive(); ClampPan(); UpdateToolbar(); Invalidate(); QueueImageDetail();
        }
    }
}
