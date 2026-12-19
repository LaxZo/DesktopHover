using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace DesktopHover
{
    internal sealed class FolderRule
    {
        internal readonly string Path;
        internal readonly int Width, Delay, Volume;
        internal readonly Keys Key;
        internal FolderRule(string path, int width, int delay, int volume, Keys key)
        {
            Path = System.IO.Path.GetFullPath(path).TrimEnd('\\') + "\\";
            Width = width; Delay = delay; Volume = volume; Key = key;
        }

        public override string ToString()
        { return Path + "   ·   " + Width + " px   " + Delay + " ms   " + Volume + "%   " + Key; }
    }

    internal sealed partial class AppSettings
    {
        internal bool FolderPreview = true, QuickLook, RestorePins, PauseFullscreen;
        internal string PauseApps = "";
        internal int Placement, OpenMs = 160, CloseMs = 130, SwitchMs = 130;
        internal int OpenStyle, CloseStyle, SwitchStyle;
        internal List<FolderRule> Rules = new List<FolderRule>();

        // The tray can still change preferences while Workspace is open.
        // Apply only the fields edited in this dialog to the latest settings.
        internal AppSettings MergeWorkspace(AppSettings initial, AppSettings latest)
        {
            var result = latest.Clone();
            if (FolderPreview != initial.FolderPreview) result.FolderPreview = FolderPreview;
            if (QuickLook != initial.QuickLook) result.QuickLook = QuickLook;
            if (RestorePins != initial.RestorePins) result.RestorePins = RestorePins;
            if (PauseFullscreen != initial.PauseFullscreen) result.PauseFullscreen = PauseFullscreen;
            if (PauseApps != initial.PauseApps) result.PauseApps = PauseApps;
            if (Placement != initial.Placement) result.Placement = Placement;
            if (OpenMs != initial.OpenMs) result.OpenMs = OpenMs;
            if (CloseMs != initial.CloseMs) result.CloseMs = CloseMs;
            if (SwitchMs != initial.SwitchMs) result.SwitchMs = SwitchMs;
            if (OpenStyle != initial.OpenStyle) result.OpenStyle = OpenStyle;
            if (CloseStyle != initial.CloseStyle) result.CloseStyle = CloseStyle;
            if (SwitchStyle != initial.SwitchStyle) result.SwitchStyle = SwitchStyle;
            if (!Rules.SequenceEqual(initial.Rules)) result.Rules = new List<FolderRule>(Rules);
            return result;
        }

        internal FolderRule RuleFor(string path)
        {
            FolderRule best = null;
            if (path != null) foreach (var item in Rules)
                if ((best == null || item.Path.Length > best.Path.Length) &&
                    InFolder(path, item.Path)) best = item;
            return best;
        }

        internal FormatOptions EffectiveOptions(string path, bool? folder = null)
        {
            FormatOptions value = OptionsFor(path);
            if (!value.Inherits && (folder ?? ShellResolver.LocalDirectory(path))) value = new FormatOptions();
            var rule = RuleFor(path);
            if (rule != null) { value.Width = rule.Width; value.Delay = rule.Delay; value.Volume = rule.Volume; }
            return value;
        }

        internal static bool KeyHeld(Keys key, Func<int,short> state)
        {
            if (key == Keys.None) return true;
            return (state((int)(key == Keys.Control ? Keys.ControlKey : key == Keys.Alt ? Keys.Menu : Keys.ShiftKey)) & 0x8000) != 0;
        }

        internal string FolderKey()
        {
            return String.Join("|", new[] { DisabledExtensions, PreviewImages.ToString(), PreviewDocuments.ToString(),
                PreviewAudio.ToString(), PreviewVideo.ToString(), PreviewText.ToString(), String.Join("|", ExcludedFolders) });
        }

        private string WorkspaceText()
        {
            var text = new StringBuilder("schema=2\r\n");
            text.Append("workspace=").Append(String.Join(",", new[] {FolderPreview ? 1 : 0, QuickLook ? 1 : 0, RestorePins ? 1 : 0,
                PauseFullscreen ? 1 : 0, Placement, OpenMs, CloseMs, SwitchMs, OpenStyle, CloseStyle, SwitchStyle})).Append("\r\n");
            text.Append("pause_apps=").Append(PauseApps.Trim().Replace("\r", "").Replace("\n", "")).Append("\r\n");
            foreach (var rule in Rules)
                text.AppendFormat(CultureInfo.InvariantCulture, "folder_rule={0}|{1}|{2}|{3}|{4}\r\n",
                    rule.Path, rule.Width, rule.Delay, rule.Volume, (int)rule.Key);
            return text.ToString();
        }

        private void ReadWorkspace(string name, string value)
        {
            if (name == "pause_apps" && value.Length <= 1024) PauseApps = value;
            if (name == "workspace")
            {
                string[] fields = value.Split(',');
                int[] limits = { 1,1,1,1,4,800,800,800,2,2,2 };
                if (fields.Length != limits.Length) return;
                int[] n = new int[limits.Length];
                for (int i = 0; i < n.Length; i++)
                    if (!Int32.TryParse(fields[i], out n[i]) || n[i] < 0 || n[i] > limits[i]) return;
                FolderPreview = n[0] == 1; QuickLook = n[1] == 1; RestorePins = n[2] == 1; PauseFullscreen = n[3] == 1;
                Placement = n[4]; OpenMs = n[5]; CloseMs = n[6]; SwitchMs = n[7];
                OpenStyle = n[8]; CloseStyle = n[9]; SwitchStyle = n[10];
            }
            if (name != "folder_rule") return;
            var parts = value.Split('|');
            int w, d, v, k;
            if (parts.Length != 5 || parts[0].Length < 3 || parts[0][1] != ':' || parts[0][2] != '\\' ||
                !Int32.TryParse(parts[1], out w) || w < 320 || w > 1600 ||
                !Int32.TryParse(parts[2], out d) || d < 0 || d > 2000 ||
                !Int32.TryParse(parts[3], out v) || v < 0 || v > 100 ||
                !Int32.TryParse(parts[4], out k) || !PreviewRuleChoices.Modifiers.Contains((Keys)k)) return;
            try { Rules.Add(new FolderRule(parts[0], w, d, v, (Keys)k)); }
            catch (Exception) { }
        }
    }
}
