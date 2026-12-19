<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/assets/showcase/title-dark.png">
    <img src="docs/assets/showcase/title-light.png" width="430" alt="Desktop Hover">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/LaxZo/DesktopHover/releases/latest"><img height="18" src="https://img.shields.io/github/v/release/LaxZo/DesktopHover" alt="Latest GitHub release"></a>
  <a href="https://github.com/LaxZo/DesktopHover/releases"><img height="18" src="https://img.shields.io/github/downloads/LaxZo/DesktopHover/total?color=32cd32" alt="Total GitHub release downloads"></a>
  <a href="#themes-and-languages"><img height="18" src="https://img.shields.io/badge/languages-18-eaaa09" alt="18 interface languages"></a>
  <a href="https://github.com/LaxZo/DesktopHover/graphs/contributors"><img height="18" src="https://img.shields.io/github/contributors-anon/LaxZo/DesktopHover?color=daa520" alt="GitHub contributors"></a>
</p>

<p align="center">
  <strong>English</strong> · <a href="README.lv.md">Latviešu</a> · <a href="docs/i18n/README.ru.md">Русский</a> · <a href="docs/i18n/README.uk.md">Українська</a> · <a href="docs/i18n/README.lt.md">Lietuvių</a> · <a href="docs/i18n/README.et.md">Eesti</a> · <a href="docs/i18n/README.fi.md">Suomi</a> · <a href="docs/i18n/README.pl.md">Polski</a> · <a href="docs/i18n/README.de.md">Deutsch</a><br>
  <a href="docs/i18n/README.es.md">Español</a> · <a href="docs/i18n/README.fr.md">Français</a> · <a href="docs/i18n/README.pt.md">Português (Brasil)</a> · <a href="docs/i18n/README.it.md">Italiano</a> · <a href="docs/i18n/README.tr.md">Türkçe</a> · <a href="docs/i18n/README.id.md">Bahasa Indonesia</a> · <a href="docs/i18n/README.zh.md">简体中文</a> · <a href="docs/i18n/README.ja.md">日本語</a> · <a href="docs/i18n/README.ko.md">한국어</a>
</p>

<p align="center">
  <strong>Preview a file without opening it.</strong><br>
  Hover over a local file on your Windows desktop or in File Explorer. Move away to close the preview.
</p>

<p align="center">
  <a href="https://github.com/LaxZo/DesktopHover/releases/latest/download/DesktopHover.exe"><img src="docs/assets/showcase/download-en.png" width="202" alt="Download Desktop Hover for Windows x64 (.exe)"></a>
</p>

![The pointer rests on Fjord.png on the desktop. A preview beside it shows a lakeside cabin, the filename, pixel dimensions and file size.](docs/assets/showcase/hover.webp)

<p align="center">
  <a href="#get-started">Get started</a> &nbsp;·&nbsp;
  <a href="#screenshots">Screenshots</a> &nbsp;·&nbsp;
  <a href="#supported-files">Formats</a> &nbsp;·&nbsp;
  <a href="#troubleshooting">Help</a>
</p>

## Get started

1. Download [DesktopHover.exe](https://github.com/LaxZo/DesktopHover/releases/latest/download/DesktopHover.exe) and run it. The icon appears in the Windows system tray, sometimes under **Show hidden icons**.
2. Hover over a photo, PDF or song. To keep the last preview open while you move the pointer, press <kbd>Ctrl+Alt+P</kbd>.
3. Click the tray icon to change settings. Right-click it for quick controls, or press <kbd>Ctrl+Alt+H</kbd> to pause or resume previews.

Requires **64-bit Windows**, .NET Framework 4.x with Windows Forms and WPF, and compatible Windows codecs for media. Files must be available locally. Network drives and online-only files are skipped.

<details>
<summary>Portable files, optional installation and updates</summary>

For a portable copy, keep `DesktopHover.exe`, [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) together. The [repository ZIP](https://github.com/LaxZo/DesktopHover/archive/refs/heads/main.zip) includes all three. Desktop Hover supports the Windows desktop and File Explorer only.

**[Desktop Hover v2.2.3](docs/releases/v2.2.3.md)** adds match counts and keyboard shortcuts to PDF and EPUB searches, follows EPUB reading order and improves archive filtering and sorting. On v2.1 or newer, choose **Update** in Settings when it appears. On older builds, quit from the tray, replace the EXE and start it again.

The download button points to the latest published release. The older [v1.6 download](https://github.com/LaxZo/DesktopHover/releases/tag/v1.6) displays **1.5.2** in its file properties.

### Optional per-user installation

Download or clone the whole repository, open PowerShell in its folder, then run:

```powershell
powershell -ExecutionPolicy Bypass -File .\Install.ps1 -OpenSettings
```

The script copies the app and documentation to `%LOCALAPPDATA%\DesktopHover` and opens Settings. **A first installation enables startup with Windows.** You can turn it off in Settings. Running the script again updates the installed copy while keeping your preferences.

Updates request a normal exit and wait for settings saves and preview/Explorer helpers to finish before replacing the executable. If an older running version cannot accept this request, quit it from the tray menu first. A timeout leaves the installed executable intact.

</details>

## Screenshots

### Compare two images

Pin an image with **Ctrl+Alt+P**, open **… → Compare with…** and choose a second image. Drag the divider to reveal either side. Scroll to zoom, drag the picture to pan both views or double-click to reset.

<p align="center"><img src="docs/assets/showcase/compare.gif" width="720" alt="Moving the comparison divider between two color treatments of the same mountain scene"></p>

### Set up your workspace

Hover over a folder to see file and subfolder counts and up to four local image thumbnails. A **+** means the preview stopped after 10,000 entries. Pin the folder and choose **… → Calculate folder size** to include subfolders. The calculation skips hidden, excluded and online-only items.

To hide folder previews, turn off **Settings → Enabled file types → Folders**. You can also use **Enabled file types → Folders** in the tray menu. The change is saved immediately. Files inside folders still preview normally.

In **Personalize → Workspace → Folder rules**, select a folder and adjust the preview width, delay, volume or hold key. Choose **Update rule**, then **Apply**. Subfolders inherit the rule unless they have a more specific one.

Enable **Quick Look** in **Workspace** to press **Space** on a selected item in Explorer or on the desktop. Session restore saves local paths and window positions in the settings folder. Restored media starts paused. Turning off session restore removes the saved list.

<details>
<summary>Folder preview and Workspace screenshots</summary>

| On hover | In Personalize |
| --- | --- |
| ![A folder with four local image thumbnails](docs/assets/showcase/workspace-folder.png) | ![Individual preview switch and custom MP4 settings](docs/assets/showcase/workspace-formats.png) |
| Pin the folder and choose **… → Calculate folder size**. | Open **Workspace** below the current tab to set folder rules, adjust animations or save profiles. |

![Workspace options for folder previews, Quick Look, session restore and app exclusions](docs/assets/showcase/workspace-general.png)

![Editing the preview settings for a folder and its subfolders](docs/assets/showcase/workspace-rules.png)

</details>

<details>
<summary>Explore the new shortcuts and format support</summary>

| File | Try this in a pinned window |
| --- | --- |
| PDF | Press **Ctrl+F** to browse page thumbnails and search or copy the text returned by the Windows PDF filter. The counter shows your position among the matches. Scans without a text layer have no searchable text. |
| Excel, CSV and TSV | Choose **Select cells** to resize columns, freeze the first row and copy a range with **Ctrl+C**. |
| Archives | Choose **Browse archive** and press **Ctrl+F** to filter by path. Select a folder to narrow results or click a column heading to change the sort order. **Clear filters** returns to the entire archive. |
| Video and audio | Press **J** or **L** to seek five seconds. Hold **Shift** to seek ten. Press **F11** for full-screen video. Hover over the seek bar for a frame when supported. Waveforms support 8-bit and 16-bit PCM WAV. |
| Code and logs | Press **Ctrl+G** for a line number. Use **…** for JSON and XML trees or to follow the end of a log. |
| EPUB, CBZ and CBR | Open **… → Browse contents** to read EPUB chapters in the book's reading order or view CBZ pages in numerical order. **Ctrl+F** searches the current EPUB chapter and keeps your query when you switch chapters. CBR supports directory listing. |
| RAW and media | CR2, CR3, NEF, ARW, OGG, OPUS and M4B depend on available Windows codecs. BLEND requires a compatible embedded thumbnail. |

In PDF and EPUB searches, press **F3** for the next match or **Shift+F3** for the previous one. **Enter** and **Shift+Enter** work in the search field too. **Esc** clears the query first and closes the dialog when the field is empty.

See the [v2.2 verification checklist](docs/v2.2-checklist.md) for all 44 changes. Run the full regression suite on a named display with `./scripts/test.ps1 -DisplayName 'LG ULTRAWIDE'`. Build local release files with `./scripts/release.ps1 -FullSuite -DisplayName 'LG ULTRAWIDE'`. The package includes a ZIP, an EXE, English notes and checksums. No release is published automatically.

</details>

### Compare files side by side

Hover over a file and press <kbd>Ctrl+Alt+P</kbd>. Repeat on another file to open a second window. Drag the title bars to arrange them. Each window keeps its own zoom, search and playback position. Pin the same file again to bring its existing window forward. Close one with <kbd>Esc</kbd> after dismissing any active search or page field.

### Personalize your previews

Open **Settings → Personalize**. On a new installation, **Quick guide** opens automatically. You can reopen it here at any time.

<details>
<summary>Appearance and file type screenshots</summary>

| Appearance | File types |
| :---: | :---: |
| ![A custom blue accent, 18 px corners and 20% transparency.](docs/assets/preferences/appearance-en.png) | ![An MP4 rule uses a 1080 px preview, 250 ms delay and 40% volume, starting paused.](docs/assets/preferences/formats-en.png) |

</details>

- **Appearance** lets you choose a color, follow Windows or reset to pink. Adjust the radius from 4 to 32 px or turn off rounding. Transparency ranges from 0 to 60%. Translucent mode adjusts the background tint. In other themes audio and video windows stay opaque.
- **File types** lets you search for an extension and override the hover width and delay. For audio and video you can also set volume and autoplay. A dot marks edited formats. **Reset** returns that extension to global settings. Use **Advanced settings** to disable formats entirely.
- **App** checks GitHub for a new stable release daily by default. You can turn off automatic checks and still use **Check now**. The download starts only when you click **Update**.
- **Export settings** saves an INI backup, including shortcuts, format rules and excluded folder paths. **Import settings** validates a complete backup before asking to replace your preferences. Windows startup is kept on the current PC.

### Update Desktop Hover

When a newer stable version is available, click **Update** next to the GitHub, theme and language buttons in Settings, or open **Personalize → App → Update**. Both buttons show the same download progress. The example below uses a simulated release.

<details>
<summary>Where to find both Update buttons</summary>

| Settings | Personalize → App |
| :---: | :---: |
| ![Update appears to the left of the GitHub button in the Settings footer.](docs/assets/preferences/update-settings-en.png) | ![The App tab shows the available version and an Update button.](docs/assets/preferences/update-app-en.png) |

</details>

Desktop Hover checks the downloaded EXE against the release's SHA-256 digest and version, saves settings, closes previews and restarts. The previous executable stays beside the new one as `DesktopHover.exe.previous`. If Windows cannot launch the new file, Desktop Hover restores the previous one. If the folder is read-only, use **GitHub Releases** and install in a writable folder.

### Look inside a 7-Zip or WinRAR archive

Hover over a `.7z`, `.rar` or `.zip` file to see paths and uncompressed sizes without extracting anything. In this example, the folder contains one photo. To find it, pin the preview with <kbd>Ctrl+Alt+P</kbd>, press <kbd>Ctrl+F</kbd> and type `.png`.

<details>
<summary>Archive preview screenshot</summary>

![Fjord.7z contains four files. The third row shows Photos/Fjord.png and its size in bytes.](docs/assets/archives/en.png)

</details>

The table lists and searches up to 4,096 entries. For 7z and RAR, Desktop Hover uses the Windows archive reader. If that reader is missing, it looks for 7-Zip in `%ProgramFiles%\7-Zip`. Encrypted file lists, split archives and files above 512 MiB may be unavailable.

### Choose rounded or square corners

Open **Settings → Preview rules → Rounded corners** or right-click the tray icon and open **Preview rules**. The switch changes both the window and the image immediately, including pinned previews. The original image and clipboard copy keep all their pixels.

<details>
<summary>Compare rounded and square corners</summary>

| Rounded · default | Square |
| :---: | :---: |
| ![The photo and its frame have matching rounded corners.](docs/assets/hover-round.png) | ![The same photo and frame with square corners.](docs/assets/hover-square.png) |

</details>

### Inspect an image at 100%

Pin a photo with <kbd>Ctrl+Alt+P</kbd>. Click **38%** in this example or press <kbd>1</kbd>, then drag the photo to inspect the cabin. Click **100%** or press <kbd>0</kbd> to see the whole scene again.

<details>
<summary>Compare fit to window and 100% zoom</summary>

| Fit to window · 38% | Actual size · 100% |
| :---: | :---: |
| ![Fjord.png fitted to the pinned window, showing a cabin beside a lake at sunset.](docs/assets/fit.png) | ![The same photo at 100%, panned to the cabin and its reflection.](docs/assets/actual.png) |

</details>

If a scan is sideways, use the two curved arrows next to the fit button. <kbd>Ctrl+R</kbd> turns the preview right and <kbd>Ctrl+Shift+R</kbd> turns it left. The original file stays unchanged.

### Jump to another file

Pin a preview with <kbd>Ctrl+Alt+P</kbd>. Click the **3 / 7** counter or press <kbd>Ctrl+K</kbd>. The checkmark shows the current file. Type `.png` to see both images in this example, or `#2` to go straight to `Fjord.png`. Press <kbd>Enter</kbd> to preview the highlighted file or <kbd>Esc</kbd> to keep reading `gallery.js`.

<details>
<summary>File picker screenshot</summary>

![The file list shows seven available previews. The current file is gallery.js at position 3, with Coast.png and Fjord.png above it.](docs/assets/folder-en.png)

</details>

### Find a line of code

Where does `gallery.js` use `Fjord.png`? Hover over the script, pin the preview with <kbd>Ctrl+Alt+P</kbd>, then press <kbd>Ctrl+F</kbd> and type `Fjord`. Press <kbd>F3</kbd> to jump to the next match in the loaded text.

![A pinned JavaScript preview highlights Fjord on line 2. Ctrl+Alt+P pins the preview and Ctrl+F opens search.](docs/assets/showcase/find-en.webp)

### Listen to a clip

Hover over an audio or video file to start playback. Pin it to continue from the same position, seek, adjust the volume or mute the sound. <kbd>Space</kbd> pauses and resumes playback. <kbd>Esc</kbd> closes the player.

![The pinned audio player shows the timeline, volume slider and mute button. Space plays or pauses and Esc closes the window.](docs/assets/showcase/play-en.webp)

### Look inside documents and design files

Hover over a PDF to see the first page. Pin it and use <kbd>←</kbd> and <kbd>→</kbd> to turn pages, or press <kbd>Ctrl+G</kbd> to jump to a page. In a pinned Excel preview, you can switch worksheets and scroll through saved values.

![A pinned preview of North.pdf on page 2 of 4. Use the arrow keys to turn pages or Ctrl+G to enter a page number.](docs/assets/showcase/pages-en.webp)

<details>
<summary>Word, Excel, PowerPoint and Photoshop examples</summary>

These hover previews show sample files. Word displays a document excerpt and Excel shows the first visible worksheet, both in the selected theme. PowerPoint uses slide images to preserve the original design. The footer identifies the preview type.

<table>
  <tr><th>Photoshop</th><th>Word</th></tr>
  <tr>
    <td><img src="docs/assets/photoshop-preview.png" width="360" alt="PSD merged image preview"></td>
    <td><img src="docs/assets/word-preview.png" width="360" alt="DOCX excerpt with headings and a table"></td>
  </tr>
  <tr><th>Excel</th><th>PowerPoint</th></tr>
  <tr>
    <td><img src="docs/assets/excel-preview.png" width="360" alt="XLSX first worksheet with cached values"></td>
    <td><img src="docs/assets/powerpoint-preview.png" width="360" alt="PowerPoint slide in Desktop Hover's black, burgundy and rose visual style"></td>
  </tr>
</table>

</details>

### Choose when previews appear

Open **Settings → Preview rules**. For example, hold <kbd>Shift</kbd> to preview a video silently, then pin it with <kbd>Ctrl+Alt+P</kbd> to hear it on your chosen display. The two example folders below stay out of previews, including their subfolders.

<details>
<summary>Preview rules screenshot</summary>

![Preview rules with sound only when pinned, Shift to preview, a 2560 × 1080 display and two excluded folders.](docs/assets/rules-en.png)

</details>

### Themes and languages

Click the tray icon to open **Settings**. If previews appear while you’re moving between files, increase **Hover delay**. Use **Advanced settings** to choose individual extensions, or switch off an entire category.

![Dark settings show a 0.45-second hover delay and 65% volume. Light settings show switches for images, documents, code, audio and video.](docs/assets/showcase/settings-en.webp)

Choose **Dark**, **Light** or **Translucent**, use the Windows accent color and pick from **18 languages**. New installations follow your Windows display language.

<details>
<summary>Full-size screenshots in English</summary>

<p align="center">
  <img src="docs/assets/settings-dark.png" width="900" alt="Dark settings window showing the app version, editable shortcuts, Windows file tooltips and the Open error log button">
</p>

<p align="center">
  <img src="docs/assets/settings-light.png" width="900" alt="The same settings window with pale surfaces and rose accents">
</p>

### Code, without launching an editor

Press <kbd>Alt+Z</kbd> to fit long lines in the pinned window. The selected title below spans two rows on screen. Copy it with <kbd>Ctrl+C</kbd> and it pastes as a single line.

![The title of Fjord.png is selected across two visual rows of line 2. The file actions menu and pushpin are at the top right.](docs/assets/reader-en.png)

The preview highlights keywords, strings, comments, numbers and other tokens. Its colors follow your chosen theme.

![C++ code preview in the dark theme](docs/assets/code-dark.png)

![C++ code preview in the light theme](docs/assets/code-light.png)

| Audio preview | Quick settings |
| :---: | :---: |
| ![Audio preview with playback information](docs/assets/audio-preview.png) | ![Tray menu with preview, size, delay, volume and theme options](docs/assets/tray-menu.png) |

<p align="center">
  <img src="docs/assets/image-preview.png" width="720" alt="Desktop Hover showing a sample landscape image with its filename, dimensions and file size">
</p>

[About the screenshots and illustrations](docs/assets/README.md)

</details>

## Everyday controls

A pinned preview refreshes when the file changes. Press <kbd>F5</kbd> to reload the file and update the folder list after adding or sorting files. You can change both global shortcuts in Settings.

<details>
<summary>Tray menu, file filters and pinned previews</summary>

Open **Settings → Advanced settings** to choose allowed file extensions. **Checked means previews are allowed; unchecked means disabled.** For example, `.jpg` does not affect `.jpeg`. Each section has a switch synchronized with its category switch in the main settings. Turning a section off pauses all its previews and preserves individual format choices. Search narrows the list, changes save immediately, and **Allow all formats** clears individual exclusions.

Pinned previews detect changes to the file and to matching Adobe preview exports. Press **F5** to reload from disk. Where the updated file allows it, the viewer restores zoom, pan, scroll position, the selected Excel worksheet, PDF or TIFF page, PowerPoint slide, CSV delimiter and media playback position. If a page was removed, the viewer selects an available page. If the file disappears, the window stays open and reloads it when it returns.

If another app temporarily locks a text file, CSV, TSV or archive while saving, the pinned preview retries automatically once the file is readable. Search returns to the same position or the nearest remaining match. If a CSV file still splits into the wrong columns, choose **Delimiter → Semicolon** or another separator in the pinned toolbar.

Pinned audio and video previews have a seek bar, volume control and mute button. In the translucent theme, the video surface stays opaque to preserve its colors.

Pinned Word OOXML documents scroll beyond the initial excerpt (up to 2,000 blocks); Excel OOXML workbooks offer visible worksheet selection, saved column-width proportions and scrolling through up to 5,000 rows and columns through XFD. Saved number formats support dates, times, elapsed time, percentages, decimals and currencies, including custom formats. Unsupported formats such as fractions fall back to the saved numeric value. These are simplified readers, without formula recalculation or full Office layout fidelity. Use the mouse wheel to scroll, **Shift+wheel** to scroll Excel horizontally and **Ctrl+wheel** to zoom.

Zooming images, PDFs and supported design previews requests more detail from the source, up to 4,096 pixels per edge. The viewer keeps the current zoom and pan as the sharper image arrives. The detail available in an embedded thumbnail depends on its saved resolution.

Turn **Windows file tooltips** off in Settings to suppress Windows file descriptions in the current Explorer or desktop file view, including unsupported files. This setting also applies while previews are paused. Leaving the view, turning the setting on or quitting restores the controls according to Windows preferences. A small background helper restores them if the main process is forcibly stopped; if that helper fails, the app restarts it automatically when suppression is needed. Windows preferences and the Explorer Preview pane are unchanged.

| Action | Result |
| --- | --- |
| Hover over a supported file | Show its preview after the selected delay. |
| Move off the file | Close the preview and stop playback. |
| Left-click the tray icon | Open Settings, or restore the existing window. New windows open on the pointer's monitor. |
| Right-click the tray icon | Open quick settings for previews, size, delay, volume, theme and startup. Choose **Preview rules** to change sound, the hold key or the pinned display. Folder exclusions stay in Settings. |
| Click the **down-chevron** in Settings | Minimize Settings to the Windows taskbar. Click its taskbar button to restore it. |
| Click the **up-chevron** or drag a window edge | Maximize/restore Settings or choose its size; controls reflow with the available width. The caption buttons stay visible while scrolling. |
| Click **×** in Settings | Close the settings window and keep Desktop Hover running in the system tray. |
| Choose **Quit app** in the tray menu | Quit Desktop Hover completely. |
| Switch off **Previews enabled** | Pause previews without closing the app. |
| **Ctrl+Alt+H** | Enable or pause hover previews. |
| **Ctrl+Alt+P**, or **Pin last preview** in the tray menu | Open the last preview in an independent window that stays open when the pointer moves away. |

In Settings, select either shortcut, choose its modifier keys and key, then select **Save shortcut**. If the combination is already in use, the previous binding stays active.

</details>

<details>
<summary>Keyboard shortcuts, scrolling and zoom</summary>

### Pinned preview controls

| Task | Control |
| --- | --- |
| Keep the window on top | Press **Ctrl+T** or click the pushpin in the title bar. The choice stays active as you browse files until you toggle it off or close the window. |
| Open, reveal or copy a file path | Click **…** or press **Shift+F10**. Open the file, select it in File Explorer or copy its full path. Text, code, Markdown and CSV files open in Notepad so scripts stay readable without running. Other formats use the Windows default app. |
| Copy the rendered image | Choose **Copy preview image** from **…** to copy the whole rendered image or PDF page in its current orientation, including areas outside the window. |
| Browse files in the same folder | Press **Alt+←** or **Alt+→**, or click the arrows beside the file counter. **2 / 7** means the second of seven available files. |
| Find a file by name or number | Press **Ctrl+K** or click the counter. Type one or more parts of the filename, such as `fjord .png`. Use `#12` for the twelfth file in the original list. The numbers stay the same while filtering. |
| Select a search result | Click a file or move with **↑ / ↓** and **Page Up / Page Down**, then press **Enter**. **Esc** cancels. **F5** inside the list refreshes the folder and keeps the query. |
| Browse PDF or TIFF pages and PowerPoint slides | Use **← / →**, the mouse wheel or the buttons beside the page counter. To jump directly, press **Ctrl+G** or click the page counter, enter a number and press **Enter**. Choosing a slide pauses the slideshow. |
| Scroll text, code, Markdown or tables | **↑ / ↓** scroll one row. **Page Up / Page Down** scroll one screen. |
| Read long lines | Press **Alt+Z** or click **Wrap lines**. Plain text and Markdown wrap automatically. Code starts unwrapped. Use **Shift+wheel**, **← / →** or the horizontal scrollbar to read across a wide line. |
| Select and copy text, code or Markdown | Drag to select, double-click a word or extend the selection with **Shift+arrows**. **Ctrl+A** selects the loaded text. **Ctrl+C** or the Copy button copies the selection. |
| Search the loaded text or table | **Ctrl+F** opens search. Select part of a line first to search for it. **Enter** or **F3** selects the next match. **Shift+F3** selects the previous match. |
| Zoom or pan | Use **+ / −** or **Ctrl+wheel** to zoom. Drag to pan. Press **0** or double-click the image to fit it to the window. |
| Inspect an image at 100% | Press **1** or click the percentage. Click it again to fit. Available for images up to 32,767 pixels per side. Background detail rendering is limited to 4,096 pixels per side. |
| Rotate a preview | **Ctrl+R** turns right by 90°, **Ctrl+Shift+R** turns left. Rotation survives **F5** and page changes in PDFs and TIFFs. Switching files resets it. |
| Play or pause | Press **Space** for audio, video, animated GIFs or a slideshow. |
| Close | **Esc** dismisses the page-number field or search first. Otherwise it closes the pinned window. |

The file counter appears when the folder contains at least two available previews. Desktop Hover follows the order in the original File Explorer tab when available. Otherwise it sorts by filename, placing `photo2` before `photo10`. It skips subfolders, unsupported or disabled formats and online-only files.

Pinning keeps the playback position and pause state of an open audio or video file, or the current PowerPoint slide. If the hover preview already loaded all slides, you can browse them while PowerPoint prepares sharper images in the background.

Wheel zoom is centered on the pointer, and the toolbar shows the current scale. You can resize or maximize the pinned window. Switching files keeps its size and position. Pinning the same unchanged file again brings the existing view forward.

</details>

<details>
<summary>Settings, themes and all 18 interface languages</summary>

### Available settings

Open **Preview rules** at the bottom of Settings. Press **F4** to open a focused list, use the arrows to highlight a choice, then press **Enter** to save or **Esc** to cancel. The same keys work in the Excel worksheet list. **Page Up** and **Page Down** move through longer lists.

| Preview rule | Effect |
| --- | --- |
| Rounded corners | Round the image and window together. Turn off to show square corners. A maximized window always fills the work area. |
| Sound only when pinned | Mute audio and video on hover. Pinning uses your chosen volume. Autoplay stays a separate setting. |
| Hold to preview | Choose **Shift**, **Ctrl** or **Alt**. Releasing the key hides the hover preview and leaves the pinned window open. The default requires no key. |
| Pinned window display | Choose a display by Windows name and resolution. A new window opens on the pointer's display by default or if the selected display is disconnected. |
| Excluded folders | Choose local folders to skip in hover and pinned previews, including all subfolders. **Remove from list** restores previews without changing any files. |

### Other settings

| Setting | Options |
| --- | --- |
| Preview size | Choose 480 × 360, 720 × 540, 1080 × 810 or 1440 × 1080, or use the slider for a width from 320 to 1600 px in 40 px steps. The preview fits within a 4∶3 box and preserves the file’s proportions. |
| Hover delay | 0, 0.25, 0.45, 0.75 or 1.00 seconds. Zero removes the added wait; file detection and loading still take time. |
| Slide interval | 1–10 seconds for PowerPoint presentations. |
| Playback volume | 0–100% for audio and video. Set 0% to mute. |
| Autoplay audio and video | Start playback on hover, or open paused and play from a pinned window. |
| Loop videos | Restart videos after playback ends. Enabled by default; available in Settings and the tray menu. Pausing or leaving a hover preview stops playback. Audio is not looped. |
| Enabled file types | Choose which previews to show for images and GIFs, documents and design projects, text and code, audio, video and folders. |
| Windows file tooltips | Off by default. Turn this on to allow Windows file descriptions in Explorer and on the desktop, including while hover previews are paused. |
| Appearance | Dark, light or translucent. Turn off **Use Windows accent color** to restore your custom color or the default pink. |
| Animations | Enable or disable interface motion in Settings or the tray menu. Enabled by default. |
| Enlarge small images | Allow an image smaller than the preview limit to be enlarged. |
| Start with Windows | Run automatically after you sign in. |

**Interface languages:** English · Latviešu · Русский · 简体中文 · Deutsch · Español · Français · Português (Brasil) · Italiano · 日本語 · 한국어 · Українська · Lietuvių · Eesti · Suomi · Polski · Türkçe · Bahasa Indonesia. New installations follow the Windows display language. Choose a specific language in Settings to override it.

Preferences are stored in `%LOCALAPPDATA%\DesktopHover\settings.ini`. Startup is stored separately in the current user's Windows Run registry key.

### Themes and system appearance

Choose Dark, Light, Translucent, System, Mica or Acrylic from the theme button beside the language selector, or from the tray menu. The translucent theme uses native Windows Acrylic blur with a dark tint; text, controls and preview images remain opaque. Unsupported systems use a solid background. Settings open in a resizable application window with a 1000 × 780 content area at 100% scaling, bounded by your screen. Use the title bar to maximize or minimize it. Wide windows show two columns; narrow windows switch to a scrolling single column. Reopening an existing window preserves its size and maximized state. Switches apply immediately; slider changes are saved after a 300 ms pause or when you close Settings.

Settings open with a short fade and rise, buttons and switches respond smoothly, and the compact tray menu rises from the corner nearest its icon. Language menus fade in, and preview cards have a brief entrance motion. Turn **Animations** off in Settings or the tray menu to disable these effects immediately; this preference is saved. GIFs, videos and automatic slide changes keep playing normally.

The dark theme pairs black and burgundy surfaces with rose accents. Buttons change their text and icon colors on hover and use your Windows cursor scheme.

</details>

## Supported files

| Type | Examples |
| --- | --- |
| Images and graphics | JPEG, PNG, GIF, TIFF, WebP, HEIC, AVIF, SVG |
| Audio and video | MP3, WAV, FLAC, MP4, MOV, MKV, WebM |
| Documents and design | PDF, Word, Excel, PowerPoint, Photoshop, PDF-compatible Illustrator files |
| Text, code and data | Markdown, C++, JavaScript, Python, JSON, CSV, TSV |
| Archives, signed containers and fonts | 7Z, RAR, ZIP, EDOC, ASiC-E, TTF, OTF |

Some formats need a Windows codec, a saved thumbnail or a separate preview file. Office previews can show simplified content. Formulas and macros never run.

<details>
<summary>Full format list, dependencies and rendering details</summary>

| Kind | Recognized formats and examples |
| --- | --- |
| **Images** | JPG/JPEG/JFIF, PNG, BMP, GIF (including animation), TIFF, ICO, WebP, HEIC/HEIF, AVIF and Adobe DNG (requires a compatible Windows RAW decoder). |
| **Audio** | MP3, WAV, WMA, M4A, AAC, FLAC, AIF/AIFF. |
| **Video** | MP4/M4V, MOV, AVI, WMV, MPG/MPEG, MKV, WebM, FLV/F4V; playback requires a compatible Windows codec. |
| **Text & data** | TXT, LOG, JSON, YAML, INI, TOML and other configuration files. |
| **Markdown** | Headings, lists, wrapped paragraphs and fenced code blocks in the current theme. |
| **SVG** | Static vector shapes, paths, groups and gradients with transparent backgrounds. |
| **7Z, RAR, ZIP, EDOC & ASiC-E** | Browse paths, folders and uncompressed sizes. Supports RAR4 and RAR5. Signed containers list the enclosed documents. The footer counts files and the table includes up to 4,096 entries. Disable individual formats under **Advanced settings → Documents and design projects**. |
| **TTF & OTF** | Family name and letter samples at several sizes, including Latvian characters. |
| **CSV & TSV** | A table with numbered rows and lettered columns. Use **← / →** or **Shift + mouse wheel** to reach more columns in a pinned window. Hover over a cell to read clipped text. For CSV, the **Delimiter** menu offers automatic detection, comma, semicolon and tab. Automatic detection handles semicolon-separated numbers with decimal commas. A manual choice survives **F5** and resets when you pin another file. |
| **Source code** | C/C++, C#, JavaScript/TypeScript, Python, Java, Go, Rust, Kotlin, Lua, Dart, Swift, PHP, Ruby, SQL, HTML/XML/CSS and related formats. |
| **Scripts & project files** | PowerShell, shell and batch scripts; Dockerfile, Makefile, CMakeLists.txt, README, LICENSE and common dotfiles. |
| **PDF** | First page on hover; page navigation in the pinned window. Uses the built-in Windows 10/11 PDF renderer without Adobe or a thumbnail provider. |
| **Photoshop** | PSD/PSB/PSDT merged 8-bit RGB/grayscale images with raw or RLE compression, fitted to the preview size. Saved thumbnails are a fallback. |
| **Word, Excel & PowerPoint** | DOCX, XLSX, PPTX and their macro-enabled or template variants, plus PPSX/PPSM. Word and Excel try to render themed document content first, then fall back to a thumbnail if available. For supported presentations, PowerPoint can export slide images. Other presentations use a saved or Windows thumbnail when available. |
| **Illustrator** | AI/AIT with PDF-compatible content render their first page at the selected size. EPS/EPSF/EPSI can use a saved TIFF or XMP preview, a matching preview file or a Windows thumbnail. PostScript is not executed. |
| **Adobe layout and motion projects** | INDD/INDT/INDB/IDML/INX, ICML/ICMT, XD, AEP/AEPX/AET/AETX, PRPROJ/PRTL, MOGRT/AEGRAPHIC, FLA/XFL/SWF and CHPROJ/PUPPET are recognized. **A supported embedded preview, matching image/video preview file or Windows thumbnail is required.** SWF content is not executed. |
| **Other Adobe projects** | Captivate CP/CPT/CPTX/CPTL, Audition SESX, Dimension DN and Substance SBS/SBSAR/SPP/SSA/ALCH/SSG/SMOD use supported saved previews, matching image/video preview files or Windows thumbnails. Proprietary project scenes and timelines are not rendered. |
| **Other documents** | Legacy DOC/XLS/PPT and templates, and XLSB depend on a Windows thumbnail provider. ODT/ODS/ODP can also use their saved PNG thumbnail. |

File extensions identify preview candidates; **actual image decoding and media playback depend on the Windows codecs installed on your machine**. See [MediaFiles.cs](src/Preview/MediaFiles.cs), [TextPreviewContent.cs](src/Preview/TextPreviewContent.cs), [AdobeProjectFiles.cs](src/Preview/Documents/AdobeProjectFiles.cs) and [DocumentPreviewContent.cs](src/Preview/Documents/DocumentPreviewContent.cs) for the full extension lists.

Document previews load in the background and are canceled when you move away. The built-in readers work without Office or Adobe applications; higher-resolution native PowerPoint export requires the installed desktop PowerPoint application. Windows thumbnail support depends on the handlers installed on your computer; if no usable preview exists, the app shows an explanation.

Supported Photoshop composites and native PowerPoint exports fill the configured preview bounds while keeping their proportions, without enabling **Enlarge small images**. PowerPoint themes, fonts, backgrounds and shapes come from an actual slide image; slides are never reconstructed from partial XML content. If only a small saved thumbnail can be read, enlarging it cannot recover missing detail.

Word and Excel OOXML excerpts (`.docx`, `.xlsx` and their macro/template variants) follow the app’s dark or light theme, including page backgrounds, text, table lines and headers. Changing the theme also refreshes an open pinned preview without resetting its zoom. Embedded Word pictures keep their original colors. Legacy Office files and saved-thumbnail fallbacks retain the colors provided by Windows or the document.

Native PowerPoint export handles PPTX/POTX/PPSX packages when PowerPoint is installed and idle. It opens a temporary read-only copy without a visible window. Hidden OLE metadata (including think-cell data) is removed from that copy; visible OLE objects use their saved pictures. The source presentation is unchanged. Macros, ActiveX and linked external resources remain unsupported. If PowerPoint is already open, a saved/Windows preview is used without attaching to that session. Presentation previews fill the selected size even when only a thumbnail is available. A saved thumbnail can appear first, followed by exported slides as they become ready, without waiting for the whole presentation. The footer shows loading progress or why export is unavailable. Moving away closes the hover preview immediately. When the last preview using an export closes, Desktop Hover requests cancellation. The exporter checks for cancellation between slides.

Images and GIFs decode in the background. The session cache holds up to eight still images or TIFF pages (48 MiB of decoded pixels in total) and four slide sets (128 MiB of PNG data in total). A smaller preview can reuse a larger cached image of the same page or a larger slide set. A change to the file’s size or modification time triggers a fresh load. Folder lookups use a separate index that tracks name changes and supports folders with more than 20,000 entries.

PDF rendering runs in a separate helper with a time limit. Leaving the file cancels the hover preview and stops its helper, keeping the app responsive when a PDF cannot be rendered. Pin a PDF to browse its pages.

</details>

<details>
<summary>How to supply a preview for an Adobe project</summary>

### Adobe image and video previews

Illustrator artwork saved with **Create PDF Compatible File** can be rendered directly. Other Adobe readers look for explicitly named PNG/JPEG previews and XMP thumbnails, including ZIP metadata and bounded gzip-compressed Premiere project metadata. The largest usable saved image is selected. EPS files with a DOS binary header can use their embedded TIFF preview.

For a project without a usable embedded preview, export an image or video into the same folder with `.preview` in its name. For example, `Campaign.aep` can use `Campaign.preview.mp4` or `Campaign.preview.png`. `Campaign.aep.preview.mp4` also works and takes priority over the shorter name. These deliberately named preview files take priority over embedded previews; source footage linked inside the project is not played as a substitute for the finished composition.

Preview files support MP4/MOV/WebM/M4V/AVI/WMV video and PNG/JPG/JPEG/WebP/BMP images. Video follows the normal volume setting and stops when the pointer leaves the project. The footer keeps the project's filename and marks the content as a **Preview file**. Export the preview again after changing the project. Images are limited to 64 MiB and 40 million pixels; videos to 512 MiB. A larger project can still use a preview file because its project contents are not parsed.

</details>

<details>
<summary>File size limits and unsupported content</summary>

### Current limits

- Previews work with **locally available files**. Network shares, mapped network drives and online-only cloud files are skipped.
- Text, code and Markdown previews read up to **256 KiB** and **300 source lines**. Each line can show up to **500 columns on hover** or **4,096 when pinned**, counting expanded tabs. The pinned footer shows the line count and, for shortened previews, the loaded size and total file size. Selection and search cover the loaded text. Markdown copies the displayed text, including formatted headings and list markers.
- Syntax coloring is a basic lexer, not a full language service. Code is displayed without being executed or edited.
- HTML is displayed as source. SVG previews support static drawing elements in local files up to 2 MiB. Scripts, external resources, embedded images, filters and stylesheets are omitted.
- Document/project parsing is limited to **512 MiB** per file; Adobe preview files have the separate limits above. ZIP packages also have limits on entries, XML and embedded images; encrypted, malformed or oversized content may be unavailable.
- PDFs show the first page on hover and support page navigation when pinned. Editing and password entry are not provided. Files that require a password, damaged PDFs and unsupported content may not preview.
- Word and Excel content previews are excerpts, not exact print layouts. Pinned Word previews scroll through up to 2,000 content blocks. Excel hover previews show the first visible worksheet's beginning (up to 8 columns/30 rows); pinned previews let you switch visible worksheets and scroll vertically and horizontally, including columns through XFD. Pinned Excel reads up to 5,000 rows and 100,000 cells, subject to the package/XML limits. Shortened previews display a notice. Excel shows cached values or formula text; formulas and macros are never run, and external links are not loaded. Recently read Office parts and parsed content are cached in memory for scrolling, with no source files held open.
- In supported PowerPoint presentations, slides advance at the selected 1–10 second interval; animations and transitions are not played. If a full slide export is unavailable, the saved/Windows preview is used. Native export is limited to 60 seconds, 200 slides and 64 MiB of rendered PNGs.
- Photoshop merged-image decoding is limited to **40 million pixels**, 8-bit RGB/grayscale and raw/RLE compression. Other color modes, depths and ZIP compression require a saved or Windows thumbnail. Layers are not reconstructed and color profiles are not applied. Adobe project recognition does not guarantee an embedded image exists. After Effects/Premiere timelines, Animate animations, 3D scenes and other proprietary projects need a saved preview or an exported preview file; full project rendering is not provided.
- Saved previews and Windows thumbnails can reflect an earlier saved state. Their resolution depends on the source; saving the project with its preview enabled can help.
- Animated GIFs play on hover using their saved frame delays and repeat settings. Moving within the same file icon keeps the animation playing. Multi-page TIFFs show the first page on hover and let you browse the other pages when pinned. Other multi-frame image formats display a single frame.
- Images over **100 MiB** or **100 million pixels** are skipped. GIFs also have a limit of **2,000 frames** and **100 million pixels summed across frame rectangles**. Missing or very short GIF delays (0–10 ms) use 100 ms.
- Hover previews do not take keyboard focus. Pinned previews provide navigation and playback controls; neither mode edits the source file.

</details>

## Build from source

Build on Windows 10 or 11 with .NET Framework 4.8. Run [`.\build.ps1`](build.ps1) from the repository root, then [`.\scripts\test.ps1`](scripts/test.ps1) to run the regression checks.

<details>
<summary>Build instructions, tests and repository layout</summary>

The app uses C#, Windows Forms for its interface, WPF for media playback and image decoding, and Windows Shell/UI Automation to identify hovered files. It has no NuGet package restore step or `.sln`/`.csproj` build entry point.

Build on Windows 10/11 with .NET Framework 4.8. PDF support references the operating system's `System32\WinMetadata` files and the framework's `System.Runtime.dll` / `System.Runtime.WindowsRuntime.dll`; no Windows SDK installation is needed.

```powershell
git clone https://github.com/LaxZo/DesktopHover.git
cd DesktopHover
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\DesktopHover.exe --settings
```

`build.ps1` delegates to [scripts/build.ps1](scripts/build.ps1), which invokes the 64-bit .NET Framework C# compiler:

```text
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
```

Stop a running copy before replacing its executable, or build to a separate location with `-OutputPath`.

Run the regression checks in a Windows desktop session:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
```

The suite checks background loading and cancellation, refresh state, missing-file recovery, video colors, Office navigation and caching, GIF playback, settings scaling and saving, folder indexing, PDF navigation, media pause and shortcuts. Test builds use process-specific application signals, so the shutdown test cannot close the running portable app. Fixtures and screenshots go to the ignored `.verification` folder. `-BuildOnly` compiles the test harness without running it.

The test script warns when the portable executable and the source have different versions. Run `.\build.ps1` to update the copy used by the installer. To run just the stability checks after compiling the tests, use `.\.verification\Regression.exe .\.verification\stability stability`.

To check folder navigation, Markdown resizing and playback continuity separately, run `.\.verification\Regression.exe .\.verification\version17 version17`.

Run `.\.verification\Regression.exe .\.verification\reader reader` to check wrapping, scrolling, selection, copying and search. These checks use a test buffer and leave your clipboard untouched.

Run `.\.verification\Regression.exe .\.verification\rules rules` to check preview rules, pinned window controls and file actions. The tests capture clipboard writes and launch requests in memory.

Run `.\.verification\Regression.exe .\.verification\pickers pickers` to check dropdown animation, keyboard selection, display edges, scrolling and the tray shortcuts for preview rules.

Run `.\.verification\Regression.exe .\.verification\file-picker file-picker` to check filename filtering, number jumps, missing files, live settings changes and a virtual list of 10,000 sample names at 150% scaling.

### Repository layout

```text
DesktopHover/
├── src/
│   ├── App/                 # Entry point, preferences and translations
│   ├── UI/                  # Settings, tray menu and visual style
│   ├── Preview/             # Preview window, images, media and text
│   │   └── Documents/       # PDF/Office/Adobe readers and archive validation
│   └── Windows/             # Explorer integration and document workers
├── assets/                  # Application icon and README logo
├── scripts/                 # Build and installation implementations
├── tests/                   # Regression tests and sample file generators
├── docs/assets/             # Screenshots and their provenance
├── docs/i18n/               # Quick-start guides in 16 additional languages
├── DesktopHover.exe         # Portable application
├── build.ps1                # Shortcut to scripts/build.ps1
├── Install.ps1              # Shortcut to scripts/Install.ps1
├── README.md
└── README.lv.md
```

Start with `src/App/Program.cs` for the application lifecycle or `src/Preview/PreviewWindow.cs` for previews. The build includes C# files under `src` and embeds `assets/DesktopHover.ico`. The root scripts preserve the commands shown above; generated verification files and local Graphify data are ignored by Git.

</details>

<details>
<summary>Source map and useful launch options</summary>

| File | Responsibility |
| --- | --- |
| [scripts/build.ps1](scripts/build.ps1), [scripts/Install.ps1](scripts/Install.ps1) | Build and installation; the root scripts forward their parameters here. |
| [Program.cs](src/App/Program.cs) | App lifecycle, tray icon, hover timing and startup registration. |
| [ReleaseChecker.cs](src/App/ReleaseChecker.cs) and [AppUpdate.cs](src/App/AppUpdate.cs) | GitHub release checks, update progress, verification, installation and restart. |
| [ShellResolver.cs](src/Windows/ShellResolver.cs) | Resolve the file beneath the pointer in Explorer or on the desktop. |
| [ShellInfoTipSuppressor.cs](src/Windows/ShellInfoTipSuppressor.cs), [InfoTipRestoreGuard.cs](src/Windows/InfoTipRestoreGuard.cs) | Hide Windows file tooltips in the active file view, including during a preview pause. Restore them when the pointer leaves the view, the user enables tooltips, or the app exits or terminates unexpectedly. |
| [PreviewWindow.cs](src/Preview/PreviewWindow.cs) | Preview layout, rendering and content switching. |
| [AnimatedGif.cs](src/Preview/AnimatedGif.cs) | GIF frame timing, repeat settings, bounded loading and native frame compositing. |
| [MediaPlayback.cs](src/Preview/MediaPlayback.cs) | Audio/video playback using Windows media support. |
| [TextPreviewContent.cs](src/Preview/TextPreviewContent.cs) | Bounded text loading, encoding detection and syntax tokens. |
| [DocumentPreviewContent.cs](src/Preview/Documents/DocumentPreviewContent.cs), [DocumentArchiveGuard.cs](src/Preview/Documents/DocumentArchiveGuard.cs) | Document routing, limits and bounded ZIP validation. |
| [ArchiveListing.cs](src/Preview/Documents/ArchiveListing.cs), [DocumentPreviewWorker.Archive.cs](src/Windows/DocumentPreviewWorker.Archive.cs) | Archive tables, 7z and RAR directory reads in a separate process, cancellation and output limits. |
| [OfficePreviewReader.cs](src/Preview/Documents/OfficePreviewReader.cs), [AdobePreviewReader.cs](src/Preview/Documents/AdobePreviewReader.cs) | Local document content and embedded project-image readers. |
| [PdfPreviewReader.cs](src/Preview/Documents/PdfPreviewReader.cs) | Render PDF pages with Windows.Data.Pdf. |
| [DocumentPreviewWorker.cs](src/Windows/DocumentPreviewWorker.cs) | Shared PDF/PowerPoint/thumbnail helper process with cancellation, timeout and output limits. |
| [PowerPointPreviewReader.cs](src/Preview/Documents/PowerPointPreviewReader.cs) | Native slide export, style-preserving fallback and cache. |
| [ShellThumbnailProvider.cs](src/Windows/ShellThumbnailProvider.cs) | Windows thumbnail fallback through the shared document worker. |
| [SettingsWindow.cs](src/UI/SettingsWindow.cs), [TrayMenu.cs](src/UI/TrayMenu.cs) | Settings window and quick menu. |
| [Brand.cs](src/UI/Brand.cs), [Localization.cs](src/App/Localization.cs) | Theme palettes, icons and translations. |
| [AppSettings.cs](src/App/AppSettings.cs) | Preference validation and persistence. |

```powershell
.\DesktopHover.exe --settings
.\DesktopHover.exe --enable-startup
.\DesktopHover.exe --disable-startup
```

The startup options register or remove the path of the executable you run. Use the installed copy if that is the one you normally use. Starting a second copy opens the existing app's Settings window.

</details>

## Troubleshooting

If a preview doesn’t appear, check that the tray icon is present, previews are enabled and the file is available offline. For details, select **Open error log** in Settings.

<details>
<summary>Common problems, diagnostics and removal</summary>

The application version appears in the Settings header, tray tooltip and EXE properties. Error details are saved locally to `%LOCALAPPDATA%\DesktopHover\logs\desktop-hover.log`, with two rotated copies and a 1 MiB limit per file. Include the version and relevant log entry when reporting a failure; entries can contain file paths from exceptions. Choose **Open error log** in Settings to read it.

| Problem | What to check |
| --- | --- |
| Nothing happens when hovering | Confirm the app is running, previews are enabled, and the file is local and supported. Use the Windows desktop or File Explorer. |
| A cloud file does not preview | Make it available offline first. Hovering does not download online-only files. |
| Audio or video will not play | Check the volume and the file's codec support in Windows. A recognized extension alone does not guarantee decoding. |
| Text is cut off | Large files and long lines are intentionally shortened. Open the file in an editor to read the rest. |
| A PDF has no preview | Confirm it is a local file no larger than 512 MiB and can be opened without a password. Damaged or unsupported PDFs may be unavailable; no Adobe installation is needed. |
| An Adobe project has no preview | Save Illustrator with PDF compatibility, enable saved preview images in InDesign, or export a matching `.preview.png`/`.preview.mp4` beside the project. See Adobe image and video previews above. |
| An older Office file has no preview | Save it with an embedded preview, or use a compatible Windows thumbnail handler. Recognizing the extension does not guarantee content can be decoded. |
| A document looks different from the editor | The footer marks simplified content. Open the original application for complete formatting, all pages, worksheets and slides. |
| Settings is minimized | Restore it from the Windows taskbar or left-click the tray icon. |
| The app still runs after clicking **×** | This closes Settings and keeps previews running. Right-click the tray icon and choose **Quit app** to quit completely. |

To remove an installed copy, switch off **Start with Windows**, quit the app, and delete `%LOCALAPPDATA%\DesktopHover`. Deleting that folder also removes its saved preferences.

</details>

## Feedback and contributions

[Report a bug or suggest a feature](https://github.com/LaxZo/DesktopHover/issues). For a preview issue, include your Windows version, file type, selected settings and steps to reproduce it. A small non-sensitive sample file helps.

Contributions are welcome. Describe the behavior you changed, build with `build.ps1`, and include screenshots for interface changes.

## License

Desktop Hover is licensed under the [MIT License](LICENSE). Copyright © 2026 LaxZo.

You may use, modify and redistribute it, including commercially and in closed-source projects, provided you retain the copyright and license notices. The software is provided without warranty. Include `LICENSE` and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) when sharing the source code or executable; the installer copies them alongside the app. The GitHub button uses an MIT-licensed GitHub Octicons logo.
