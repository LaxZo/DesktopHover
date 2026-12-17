using System;
using System.Threading;
using System.Threading.Tasks;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private Task<TextPreviewContent> textTask;
        private CancellationTokenSource textCancellation;
        private bool waitingForTextUnlock;

        private void CompleteTextLoad()
        {
            if (textTask == null || !textTask.IsCompleted) return;
            var task = textTask; textTask = null;
            textCancellation.Dispose(); textCancellation = null;
            mediaTimer.Stop(); mediaTimer.Interval = 200;
            bool archive = ArchiveListing.Supports(CurrentPath);
            string errorKey = archive ? "archive_unavailable" : "text_unavailable";
            try { textPreview = task.GetAwaiter().GetResult(); }
            catch (ArchiveListing.EntryLimitException) { textPreview = null; errorKey = "archive_entry_limit"; }
            catch (Exception error)
            {
                textPreview = null;
                if (interactive && TextPreviewContent.IsLockError(error))
                {
                    // Closing a writer need not change the file size or timestamp.
                    // Discard any metadata check made before we knew about the lock.
                    waitingForTextUnlock = true;
                    requestedStamp++;
                }
                else if (archive) AppLog.PreviewError("Reading archive directory", CurrentPath, error);
            }
            if (textPreview == null)
            {
                mediaState = errorKey;
                LayoutImage(); ShowPreview(); Invalidate();
            }
            else { mediaState = null; LayoutText(); RestoreLoadedView(); if (findOpen) RebuildMatches(); }
        }

        private void CancelTextLoad()
        {
            waitingForTextUnlock = false;
            var cancellation = textCancellation; var task = textTask;
            textCancellation = null; textTask = null;
            if (cancellation == null) return;
            cancellation.Cancel();
            task.ContinueWith(completed =>
            {
                try { completed.GetAwaiter().GetResult(); } catch { }
                finally { cancellation.Dispose(); }
            }, TaskScheduler.Default);
        }
    }
}
