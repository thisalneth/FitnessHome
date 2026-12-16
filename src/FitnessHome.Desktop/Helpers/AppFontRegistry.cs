using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace fitness_home.Helpers
{
    /// <summary>
    /// Loads bundled TTF fonts from Resources\fonts so workstations without installed
    /// Noto Sans, Rajdhani, or Roboto still render the intended typography.
    /// </summary>
    internal static class AppFontRegistry
    {
        private static readonly PrivateFontCollection Collection = new();
        private static readonly Dictionary<string, FontFamily> FamiliesByName = new(StringComparer.OrdinalIgnoreCase);
        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;

            string fontsDir = Path.Combine(AppContext.BaseDirectory, "Resources", "fonts");
            if (!Directory.Exists(fontsDir))
            {
                return;
            }

            List<string> fontFiles = Directory.EnumerateFiles(fontsDir, "*.ttf")
                .OrderBy(p => Path.GetFileName(p).Contains("Italic", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .ThenBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase)
                .ToList();

            bool hasRegularNotoVariable = fontFiles.Any(p =>
                string.Equals(Path.GetFileName(p), "NotoSans-VariableFont_wdth,wght.ttf", StringComparison.OrdinalIgnoreCase));

            foreach (string ttfPath in fontFiles)
            {
                string fileName = Path.GetFileName(ttfPath);
                // GDI+ PrivateFontCollection does not cleanly separate separate italic/upright variable font files.
                if (hasRegularNotoVariable
                    && string.Equals(fileName, "NotoSans-Italic-VariableFont_wdth,wght.ttf", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                try
                {
                    Collection.AddFontFile(ttfPath);
                }
                catch
                {
                    // Ignore unreadable font files and fall back to installed fonts.
                }
            }

            foreach (FontFamily family in Collection.Families)
            {
                FamiliesByName[family.Name] = family;
            }
        }

        public static Font CreateFont(string familyName, float emSize, FontStyle style = FontStyle.Regular, GraphicsUnit unit = GraphicsUnit.Point)
        {
            if (!_initialized)
            {
                Initialize();
            }

            if (!string.IsNullOrWhiteSpace(familyName) && FamiliesByName.TryGetValue(familyName, out FontFamily bundled))
            {
                FontStyle resolvedStyle = bundled.IsStyleAvailable(style) ? style : FontStyle.Regular;
                return new Font(bundled, emSize, resolvedStyle, unit);
            }

            return new Font(familyName, emSize, style, unit);
        }

        public static void ApplyToTree(Control root)
        {
            if (root == null || root.IsDisposed || FamiliesByName.Count == 0 || DesignModeHelper.IsDesignMode(root))
            {
                return;
            }

            TryApplyBundledFont(root);
            foreach (Control child in root.Controls)
            {
                ApplyToTree(child);
            }
        }

        private static void TryApplyBundledFont(Control control)
        {
            Font current = control.Font;
            if (current == null)
            {
                return;
            }

            string requested = current.OriginalFontName ?? current.FontFamily.Name;
            if (string.IsNullOrEmpty(requested))
            {
                return;
            }

            // Only substitute when Windows fell back to a different family (e.g., Microsoft Sans Serif).
            if (string.Equals(current.FontFamily.Name, requested, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string lookupName = requested;
            if (!FamiliesByName.TryGetValue(lookupName, out FontFamily family))
            {
                int spaceIndex = requested.LastIndexOf(' ');
                if (spaceIndex > 0)
                {
                    FamiliesByName.TryGetValue(requested[..spaceIndex], out family);
                }
            }

            if (family != null)
            {
                FontStyle style = family.IsStyleAvailable(current.Style) ? current.Style : FontStyle.Regular;
                control.Font = new Font(family, current.Size, style, current.Unit);
            }
        }
    }
}
