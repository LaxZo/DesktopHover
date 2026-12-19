using System;

namespace DesktopHover
{
    // Keep the main window and tray in the same order and on the same setting.
    internal sealed class PreviewTypes
    {
        internal readonly string Key;
        internal readonly Func<AppSettings, bool> Enabled;
        private readonly Action<AppSettings, bool> set;

        private PreviewTypes(string key, Func<AppSettings, bool> read, Action<AppSettings, bool> write)
        {
            Key = key; Enabled = read; set = write;
        }

        internal void Toggle(AppSettings value) { set(value, !Enabled(value)); }

        internal static readonly PreviewTypes[] All =
        {
            new PreviewTypes("type_images", s => s.PreviewImages, (s,v) => s.PreviewImages = v),
            new PreviewTypes("type_documents", s => s.PreviewDocuments, (s,v) => s.PreviewDocuments = v),
            new PreviewTypes("type_text", s => s.PreviewText, (s,v) => s.PreviewText = v),
            new PreviewTypes("type_audio", s => s.PreviewAudio, (s,v) => s.PreviewAudio = v),
            new PreviewTypes("type_video", s => s.PreviewVideo, (s,v) => s.PreviewVideo = v),
            new PreviewTypes("type_folders", s => s.FolderPreview, (s,v) => s.FolderPreview = v)
        };
    }
}
