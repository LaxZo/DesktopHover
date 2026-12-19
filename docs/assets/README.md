# README artwork and screenshots

All 18 language guides keep the illustrated walkthrough visible. Standalone screenshots belong inside a closed `<details>` block with a localized `<summary>`. Include the entire comparison table in that block so its headings stay with the images.

The [preferences screenshots](preferences) show the v2.2.1 Windows Forms controls. The `personalization` regression test renders the blue accent and MP4 examples. The `updater` test uses a simulated newer release to show both Update buttons. The tests store their own preferences in temporary directories.

## Illustrated walkthrough

The [English](../../README.md) and [Latvian](../../README.lv.md) walkthroughs use the files in [showcase](showcase). The application windows and settings controls come from the Windows Forms UI rendered from the v1.6 source with `DrawToBitmap`. The desktop icons, pointer, shadows and shortcut labels are illustrations. The ribbon wallpaper and the sample landscape in `Fjord.png` were created with OpenAI image generation. No personal desktop or files appear in the illustrations.

| Asset | What it shows |
| --- | --- |
| `title-light.png`, `title-dark.png` | The [application icon](../../assets/icon-preview.png) and name on light and dark GitHub backgrounds. |
| `download-*.png` | Localized button for the Windows x64 release asset. |
| `hover.webp` | The same landscape in a desktop thumbnail and a hover preview, with the original file information. |
| `find-*.webp` | A pinned JavaScript preview with a search for `Fjord` in `gallery.js`. |
| `play-*.webp` | Playback controls for the silent 30-second WAV sample in a pinned window. |
| `pages-*.webp` | Page 2 of a four-page sample PDF rendered by the Windows PDF reader. |
| `settings-*.webp` | Close-ups of the delay and volume controls in the dark theme and file categories in the light theme. |

The `-en` and `-lv` variants pair localized controls with matching captions. The shortcut labels use the default bindings. The commands below regenerate the standalone screenshots only. Keep the walkthrough images separate when refreshing the gallery.

## Standalone screenshots

The v2.0 portable build shows the same sample [with rounded corners](hover-round.png) and [with square corners](hover-square.png). The [archive screenshots](archives) show a local 7-Zip archive containing four sample files in all 18 interface languages. The two example exclusions in the Preview rules screenshots are fictional.

The [fitted image](fit.png) and [100% view](actual.png) show the same 1586 × 992 landscape in the Windows x64 v1.12 portable build. Both captures use a 780 × 530 pinned window. The second view is panned toward the cabin. Both languages use the same pair because the toolbar uses icons and a numeric scale.

The [English](reader-en.png) and [Latvian](reader-lv.png) pinned code screenshots and the [English](folder-en.png) and [Latvian](folder-lv.png) file lists were captured from the Windows x64 v1.11 portable build. The sample folder contains seven files with `gallery.js` in third place. The code screenshots show a selection spanning a wrapped line. The selected title copies as a single line. The screenshot generator below leaves these files intact.

The hover-preview interaction shown in these screenshots is similar to QTTabBar's preview feature and the Hover Zoom+ browser extension: content appears when you rest the pointer over a file.

The Preview rules screenshots use Desktop Hover **2.0**, Settings uses **2.2.1**, and the tray menu uses **1.10**. The other eight screenshots in the table are from **2026-11-01**. The samples use a 720 × 540 preview limit, a 0.45-second delay and 65% playback volume. Interface animations are disabled for stable captures. The `version22` tests capture the 1000 × 780 Settings window at 100% scaling, with volume muted and folder previews turned off. Use `workspace-main.png` and `workspace-main-light.png` from the test output for the full-size dark and light screenshots.

| File | Content |
| --- | --- |
| `settings-dark.png`, `settings-light.png` | Dark and light Settings with the version in the header, editable shortcuts and the Preview rules button. |
| [rules-en.png](rules-en.png), [rules-lv.png](rules-lv.png) | English and Latvian Preview rules with two fictional folder paths. The selected display name and resolution come from the capture monitor. |
| `code-dark.png`, `code-light.png` | An original `hello.cpp` sample in the real code preview. |
| `image-preview.png` | An original landscape illustration drawn in the new palette and opened by the image preview. |
| `photoshop-preview.png` | An original typography and palette board saved as a valid RGB PSD with a raw merged image. |
| `word-preview.png` | A generated DOCX project brief with headings and a table, shown as a simplified excerpt using the dark theme. |
| `excel-preview.png` | A generated XLSX launch budget with demonstration values, dark cells and burgundy headers. |
| `powerpoint-preview.png` | A generated PPTX with native text, shapes, the new logo and landscape sample. |
| `audio-preview.png` | A silent 30-second WAV sample opened by the real audio player. |
| `tray-menu.png` | The compact tray menu with Preview rules and keyboard shortcuts. |

These screenshots use demonstration data. The renderer calls `DrawToBitmap` after the application loads each file. Word and Excel excerpts follow the application theme. Pictures and PowerPoint slides retain their source colors. The generator draws the logo and sample artwork in code and creates the Office fixtures with python-docx, openpyxl and python-pptx.

## Regenerate the standalone screenshots

On Windows, with .NET Framework 4.8, Microsoft PowerPoint for native slide rendering, and Python containing `python-docx`, `openpyxl` and `python-pptx`:

```powershell
.\scripts\refresh-assets.ps1 -PythonPath 'C:\path\to\python.exe'
.\build.ps1
```

The generator lives in [scripts/assets](../../scripts/assets), and temporary sample files and its executable go into the ignored `.verification/readme-assets` folder. It does not save or change the user's application preferences.

Run `.\scripts\refresh-assets.ps1 -SettingsOnly` for the four Settings and Preview rules screenshots or `.\scripts\refresh-assets.ps1 -TrayOnly` for the tray menu. Add `-DisplayName '\\.\DISPLAY1'` to either command to select a specific Windows display. Both commands use only the Windows build tools.

To refresh only Word and Excel screenshots using existing demonstration fixtures, run `.\scripts\refresh-assets.ps1 -OfficeOnly`.

The application icon and README logo live in [assets](../../assets). Both are generated from `Brand.DrawLogo`, matching the in-app logo. `DesktopHover.ico` contains 16, 20, 24, 32, 48, 64, 128 and 256-pixel PNG frames; `icon-preview.png` is a transparent 512-pixel export. Rebuild the executable after regeneration to embed the updated icon.
