using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace DesktopHover
{
    internal sealed partial class AppSettings
    {
        public int MaxWidth=720;
        public int MaxHeight=540;
        public int DelayMs=450;
        public int VolumePercent=100;
        public int SlideIntervalSeconds=3;
        public bool Upscale=false;
        public bool AnimationsEnabled=true;
        public bool AutoPlayMedia=true;
        internal bool QuietHover;
        internal bool RoundedCorners = true;
        internal int CornerRadius = 12;
        internal int Transparency;
        internal string AccentHex = "";
        internal bool CheckUpdates = true;
        internal Keys HoldKey = Keys.None;
        internal string PinnedDisplay = "";
        private SortedSet<string> excludedFolders = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        internal string[] ExcludedFolders { get { return new List<string>(excludedFolders).ToArray(); } }

        internal bool SetFolderExcluded(string folder, bool exclude)
        {
            if (String.IsNullOrWhiteSpace(folder) || folder.Length < 3 || folder[1] != ':' ||
                (folder[2] != '\\' && folder[2] != '/') || folder.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return false;
            try
            {
                string path = Path.GetFullPath(folder).TrimEnd('\\') + "\\";
                return exclude ? excludedFolders.Add(path) : excludedFolders.Remove(path);
            }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
            catch (IOException) { return false; }
        }

        // Stored folder paths include a trailing separator. Match the folder
        // itself and its descendants without matching similarly named siblings.
        private static bool InFolder(string path, string folder)
        {
            return path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) ||
                (path.Length + 1 == folder.Length && folder.StartsWith(path, StringComparison.OrdinalIgnoreCase));
        }

        internal bool IsExcluded(string path)
        {
            if (excludedFolders.Count == 0) return false;
            string full = Path.GetFullPath(path);
            foreach (string folder in excludedFolders)
                if (InFolder(full, folder)) return true;
            return false;
        }

        internal bool HoverEnabled(Func<int, short> keyState)
        {
            if (HoldKey == Keys.None) return true;
            Keys key = HoldKey == Keys.Control ? Keys.ControlKey : HoldKey == Keys.Shift ? Keys.ShiftKey : Keys.Menu;
            return (keyState((int)key) & 0x8000) != 0;
        }

        internal Screen PreferredScreen()
        {
            if (!String.IsNullOrEmpty(PinnedDisplay))
                foreach (var screen in Screen.AllScreens)
                    if (String.Equals(screen.DeviceName, PinnedDisplay, StringComparison.OrdinalIgnoreCase)) return screen;
            return null;
        }
        public bool LoopVideo=true;
        public bool ShowWindowsInfoTips=false;
        public bool UseWindowsAccent;
        internal Keys ToggleShortcut = Shortcut.ToggleDefault, PinShortcut = Shortcut.PinDefault;
        public bool PreviewImages=true, PreviewDocuments=true, PreviewText=true, PreviewAudio=true, PreviewVideo=true;
        private HashSet<string> disabledExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        internal string DisabledExtensions
        {
            get { var values = new List<string>(disabledExtensions); values.Sort(StringComparer.Ordinal); return String.Join(",", values); }
            set
            {
                disabledExtensions.Clear();
                foreach (string extension in (value ?? "").Split(',')) SetExtensionDisabled(extension, true);
            }
        }
        private static string NormalizeExtension(string extension)
        {
            extension = (extension ?? "").Trim().ToLowerInvariant();
            if (extension.Length == 0) return null;
            if (extension[0] != '.') extension = "." + extension;
            if (extension.Length < 2 || extension.Length > 32) return null;
            for (int i = 1; i < extension.Length; i++)
                if (!Char.IsLetterOrDigit(extension[i]) && extension[i] != '-' && extension[i] != '_') return null;
            return extension;
        }
        internal bool IsExtensionDisabled(string extension)
        { return disabledExtensions.Contains(NormalizeExtension(extension) ?? ""); }
        internal void SetExtensionDisabled(string extension, bool disabled)
        {
            extension = NormalizeExtension(extension);
            if (extension == null) return;
            if (disabled) disabledExtensions.Add(extension); else disabledExtensions.Remove(extension);
        }
        // Use only for resolved shell items. A disabled folder card must not
        // disable individual files inside the folder or change folder rules.
        internal bool AllowsPreview(string path)
        {
            bool fileAllowed = Allows(path);
            if (FolderPreview && fileAllowed) return true;
            return ShellResolver.LocalDirectory(path) ? AllowsPreview(path, true) : fileAllowed;
        }

        internal bool AllowsPreview(string path, bool folder)
        {
            return folder ? FolderPreview && !IsExcluded(path) : Allows(path);
        }

        internal bool Allows(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) return false;
            try { return !IsExcluded(path) && Allows(MediaFiles.Kind(path)) && !IsExtensionDisabled(Path.GetExtension(path)); }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
            catch (IOException) { return false; }
        }

        internal bool Allows(MediaKind kind)
        {
            switch (kind)
            {
                case MediaKind.Image: return PreviewImages;
                case MediaKind.Document: return PreviewDocuments;
                case MediaKind.Text: return PreviewText;
                case MediaKind.Audio: return PreviewAudio;
                case MediaKind.Video: return PreviewVideo;
                default: return true;
            }
        }
        internal void SetAllowed(MediaKind kind, bool allowed)
        {
            switch (kind)
            {
                case MediaKind.Image: PreviewImages = allowed; break;
                case MediaKind.Document: PreviewDocuments = allowed; break;
                case MediaKind.Text: PreviewText = allowed; break;
                case MediaKind.Audio: PreviewAudio = allowed; break;
                case MediaKind.Video: PreviewVideo = allowed; break;
            }
        }
        public bool StartWithWindows;
        public string Language="system";
        public string Theme="dark";

        internal static string DefaultPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DesktopHover","settings.ini"); }
        }
        public AppSettings Clone()
        {
            var copy = (AppSettings)MemberwiseClone();
            copy.Rules = new List<FolderRule>(Rules);
            copy.formats = new SortedDictionary<string, FormatOptions>(formats, StringComparer.OrdinalIgnoreCase);
            copy.disabledExtensions = new HashSet<string>(disabledExtensions, StringComparer.OrdinalIgnoreCase);
            copy.excludedFolders = new SortedSet<string>(excludedFolders, StringComparer.OrdinalIgnoreCase);
            return copy;
        }
        internal void Validate()
        {
            MaxWidth=Math.Max(320,Math.Min(1600,MaxWidth));
            MaxHeight=Math.Max(240,Math.Min(1200,MaxHeight));
            DelayMs=Math.Max(0,Math.Min(2000,DelayMs));
            CornerRadius=Math.Max(4,Math.Min(32,CornerRadius));
            Transparency=Math.Max(0,Math.Min(60,Transparency));
            int rgb;
            AccentHex = AccentHex != null && AccentHex.Length == 6 &&
                Int32.TryParse(AccentHex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb)
                ? AccentHex.ToUpperInvariant() : "";
            VolumePercent=Math.Max(0,Math.Min(100,VolumePercent));
            SlideIntervalSeconds=Math.Max(1,Math.Min(10,SlideIntervalSeconds));
            Language=L10n.Normalize(Language);
            Theme=NormalizeTheme(Theme);
            if (HoldKey != Keys.Shift && HoldKey != Keys.Control && HoldKey != Keys.Alt) HoldKey = Keys.None;
            if (String.IsNullOrEmpty(PinnedDisplay) || !PinnedDisplay.StartsWith(@"\\.\DISPLAY", StringComparison.OrdinalIgnoreCase) ||
                PinnedDisplay.IndexOfAny(new[] { '\r', '\n' }) >= 0) PinnedDisplay = "";
        }
        internal static string NormalizeTheme(string theme)
        {
            if (theme == "system" || theme == "mica" || theme == "acrylic") return theme;
            if (String.Equals(theme, "light", StringComparison.OrdinalIgnoreCase)) return "light";
            return String.Equals(theme, "glass", StringComparison.OrdinalIgnoreCase) ? "glass" : "dark";
        }
        internal static AppSettings Load() { return Load(DefaultPath); }
        internal static AppSettings Load(string path)
        {
            try
            {
                if(File.Exists(path)) return Parse(File.ReadAllLines(path));
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            return new AppSettings();
        }

        private static AppSettings Parse(string[] lines)
        {
            var settings=new AppSettings();
            foreach(string line in lines)
            {
                int split=line.IndexOf('=');
                if(split<1) continue;
                string name=line.Substring(0,split).Trim();
                string value=line.Substring(split+1).Trim();
                int n; bool b;
                settings.ReadWorkspace(name, value);
                if(name=="width" && int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out n)) settings.MaxWidth=n;
                if(name=="height" && int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out n)) settings.MaxHeight=n;
                if(name=="delay_ms" && int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out n)) settings.DelayMs=n;
                if(name=="volume_percent" && int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out n)) settings.VolumePercent=n;
                if(name=="slide_interval_seconds" && int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out n)) settings.SlideIntervalSeconds=n;
                if(name=="upscale" && bool.TryParse(value,out b)) settings.Upscale=b;
                if(name=="animations_enabled" && bool.TryParse(value,out b)) settings.AnimationsEnabled=b;
                if(name=="autoplay_media" && bool.TryParse(value,out b)) settings.AutoPlayMedia=b;
                if(name=="quiet_hover" && bool.TryParse(value,out b)) settings.QuietHover=b;
                if(name=="rounded_corners" && bool.TryParse(value,out b)) settings.RoundedCorners=b;
                if(name=="corner_radius" && int.TryParse(value, out n)) settings.CornerRadius=n;
                if(name=="transparency" && int.TryParse(value, out n)) settings.Transparency=n;
                if(name=="accent_hex") settings.AccentHex=value;
                if(name=="check_updates" && bool.TryParse(value, out b)) settings.CheckUpdates=b;
                if(name.StartsWith("format.", StringComparison.Ordinal)) settings.ReadFormat(name.Substring(6), value);
                if(name=="hold_key") settings.HoldKey = value=="shift" ? Keys.Shift :
                    value=="ctrl" ? Keys.Control : value=="alt" ? Keys.Alt : Keys.None;
                if(name=="pinned_display") settings.PinnedDisplay=value;
                if(name=="exclude_folder") settings.SetFolderExcluded(value, true);
                if(name=="loop_video" && bool.TryParse(value,out b)) settings.LoopVideo=b;
                if(name=="show_windows_infotips" && bool.TryParse(value,out b)) settings.ShowWindowsInfoTips=b;
                if(name=="preview_images" && bool.TryParse(value,out b)) settings.PreviewImages=b;
                if(name=="preview_documents" && bool.TryParse(value,out b)) settings.PreviewDocuments=b;
                if(name=="preview_text" && bool.TryParse(value,out b)) settings.PreviewText=b;
                if(name=="preview_audio" && bool.TryParse(value,out b)) settings.PreviewAudio=b;
                if(name=="preview_video" && bool.TryParse(value,out b)) settings.PreviewVideo=b;
                if(name=="disabled_extensions") settings.DisabledExtensions=value;
                if(name=="language") settings.Language=value;
                if(name=="theme") settings.Theme=value;
                if(name=="use_windows_accent" && bool.TryParse(value,out b)) settings.UseWindowsAccent=b;
                if(name=="shortcut_toggle") settings.ToggleShortcut=Shortcut.Parse(value, Shortcut.ToggleDefault);
                if(name=="shortcut_pin") settings.PinShortcut=Shortcut.Parse(value, Shortcut.PinDefault);
            }
            if (settings.ToggleShortcut == settings.PinShortcut)
            { settings.ToggleShortcut = Shortcut.ToggleDefault; settings.PinShortcut = Shortcut.PinDefault; }
            settings.Validate();
            return settings;
        }
        private string Serialize()
        {
            Validate();
            string text=string.Format(CultureInfo.InvariantCulture,
                "# Desktop Hover\r\nwidth={0}\r\nheight={1}\r\ndelay_ms={2}\r\nupscale={3}\r\nlanguage={4}\r\nvolume_percent={5}\r\ntheme={6}\r\nslide_interval_seconds={7}\r\nanimations_enabled={8}\r\n",
                MaxWidth,MaxHeight,DelayMs,Upscale.ToString().ToLowerInvariant(),Language,VolumePercent,Theme,SlideIntervalSeconds,AnimationsEnabled.ToString().ToLowerInvariant());
            text += "autoplay_media=" + AutoPlayMedia.ToString().ToLowerInvariant() + "\r\n";
            text += "quiet_hover=" + QuietHover.ToString().ToLowerInvariant() + "\r\n";
            text += "rounded_corners=" + RoundedCorners.ToString().ToLowerInvariant() + "\r\n";
            text += "corner_radius=" + CornerRadius.ToString(CultureInfo.InvariantCulture) + "\r\n";
            text += "transparency=" + Transparency.ToString(CultureInfo.InvariantCulture) + "\r\n";
            text += "accent_hex=" + AccentHex + "\r\n";
            text += "check_updates=" + CheckUpdates.ToString().ToLowerInvariant() + "\r\n";
            foreach (var item in formats) text += "format" + item.Key + "=" + item.Value + "\r\n";
            text += "hold_key=" + (HoldKey == Keys.Shift ? "shift" : HoldKey == Keys.Control ? "ctrl" :
                HoldKey == Keys.Alt ? "alt" : "none") + "\r\n";
            text += "pinned_display=" + PinnedDisplay + "\r\n";
            foreach (string folder in excludedFolders) text += "exclude_folder=" + folder + "\r\n";
            text += "use_windows_accent=" + UseWindowsAccent.ToString().ToLowerInvariant() + "\r\n";
            text += "loop_video=" + LoopVideo.ToString().ToLowerInvariant() + "\r\n";
            text += "show_windows_infotips=" + ShowWindowsInfoTips.ToString().ToLowerInvariant() + "\r\n";
            text += "shortcut_toggle=" + Shortcut.Format(ToggleShortcut) + "\r\nshortcut_pin=" + Shortcut.Format(PinShortcut) + "\r\n";
            text += "preview_images=" + PreviewImages.ToString().ToLowerInvariant() + "\r\n";
            text += "preview_documents=" + PreviewDocuments.ToString().ToLowerInvariant() + "\r\n";
            text += "preview_text=" + PreviewText.ToString().ToLowerInvariant() + "\r\n";
            text += "preview_audio=" + PreviewAudio.ToString().ToLowerInvariant() + "\r\n";
            text += "preview_video=" + PreviewVideo.ToString().ToLowerInvariant() + "\r\n";
            text += "disabled_extensions=" + DisabledExtensions + "\r\n";
            return text + WorkspaceText();
        }

        internal void Save() { Save(DefaultPath); }
        internal void Save(string path)
        {
            string text = Serialize();
            string directory=Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(directory);
            string temporary=Path.Combine(directory,"settings-"+Guid.NewGuid().ToString("N")+".tmp");
            try
            {
                File.WriteAllText(temporary,text,new UTF8Encoding(false));
                if(File.Exists(path)) File.Replace(temporary,path,null);
                else File.Move(temporary,path);
            }
            finally { if(File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
