using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace DesktopHover
{
    // Null means that this extension continues to follow the global value.
    internal struct FormatOptions
    {
        internal int? Width, Delay, Volume;
        internal bool? Autoplay;
        internal bool Inherits { get { return !Width.HasValue && !Delay.HasValue && !Volume.HasValue && !Autoplay.HasValue; } }
        public override string ToString()
        {
            return String.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}", Width, Delay, Volume,
                Autoplay.HasValue ? (Autoplay.Value ? "on" : "off") : "");
        }
    }

    internal sealed partial class AppSettings
    {
        private SortedDictionary<string, FormatOptions> formats =
            new SortedDictionary<string, FormatOptions>(StringComparer.OrdinalIgnoreCase);

        internal FormatOptions OptionsFor(string path)
        {
            FormatOptions options;
            return path != null && formats.TryGetValue(Path.GetExtension(path), out options) ? options : new FormatOptions();
        }

        internal int EarliestDelay
        {
            get
            {
                int delay = DelayMs;
                foreach (FormatOptions options in formats.Values) delay = Math.Min(delay, options.Delay ?? delay);
                foreach (var rule in Rules) delay = Math.Min(delay, rule.Delay);
                return delay;
            }
        }

        internal void SetFormat(string extension, FormatOptions options)
        {
            extension = NormalizeExtension(extension);
            if (Array.IndexOf(PreviewFormats.Extensions, extension) < 0) return;
            if (options.Width < 320 || options.Width > 1600 || options.Delay < 0 || options.Delay > 2000 ||
                options.Volume < 0 || options.Volume > 100) return;
            if (options.Inherits) formats.Remove(extension);
            else formats[extension] = options;
        }

        private void ReadFormat(string extension, string value)
        {
            var fields = value.Split(',');
            if (fields.Length != 4 || (fields[3] != "" && fields[3] != "on" && fields[3] != "off")) return;
            int?[] numbers = new int?[3];
            for (int i = 0; i < 3; i++)
            {
                if (fields[i].Length == 0) continue;
                int n;
                if (!Int32.TryParse(fields[i], NumberStyles.None, CultureInfo.InvariantCulture, out n)) return;
                numbers[i] = n;
            }
            SetFormat(extension, new FormatOptions { Width = numbers[0], Delay = numbers[1], Volume = numbers[2],
                Autoplay = fields[3] == "" ? (bool?)null : fields[3] == "on" });
        }

        // Normal startup tolerates older preferences. An explicit restore must be
        // a complete, lossless export before we replace any current preferences.
        internal static AppSettings Import(string path, bool startup)
        {
            string text;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length == 0 || stream.Length > 1024 * 1024) throw new InvalidDataException();
                using (var reader = new StreamReader(stream, new UTF8Encoding(false, true)))
                    text = reader.ReadToEnd();
            }
            var lines = text.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
            if (lines[0] != "# Desktop Hover" || lines.Length > 8192) throw new InvalidDataException();
            var value = Parse(lines);
            var expected = value.Serialize().Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
            // Legacy exports have the complete v2.0/v2.1 key set and no schema.
            // Compare against that schema only, still rejecting partial or unknown keys.
            if (Array.FindIndex(lines, line => line.StartsWith("schema=")) < 0)
                Array.Resize(ref expected, Array.IndexOf(expected, "schema=2"));
            if (lines.Length != expected.Length) throw new InvalidDataException();
            Array.Sort(lines, StringComparer.Ordinal);
            Array.Sort(expected, StringComparer.Ordinal);
            for (int i = 0; i < lines.Length; i++)
                if (lines[i] != expected[i]) throw new InvalidDataException();
            // The Windows startup registration belongs to this machine.
            value.StartWithWindows = startup;
            return value;
        }
    }
}
