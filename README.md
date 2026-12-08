# Mini PowerPoint (C# / WPF)

A PowerPoint-style presentation editor built with .NET 8, WPF, the Open XML SDK and Fluent.Ribbon. It saves and opens standard `.pptx` files, has an Office-style ribbon in PowerPoint's tab order, light and dark themes, and a complete English / ಕನ್ನಡ (Kannada) interface.

## Screenshots

Light theme, English:

![Main window, light theme](docs/screenshots/main.png)

Dark theme:

![Main window, dark theme](docs/screenshots/dark.png)

Kannada interface:

![Kannada UI](docs/screenshots/kannada.png)

## Features

### Assignment requirements
- **R1 New presentation** (`MainViewModel.New`, Ctrl+N, File › New) — starts, like PowerPoint, with one Title Slide.
- **R2 Add slides** (`AddSlide`, Ctrl+M, Home › New Slide with a layout gallery).
- **R3 Text boxes** (`AddTextBox`, Insert › Text Box) — move, resize from 8 handles, double-click to edit.
- **R4 Pictures** (`AddImage`, Insert › Pictures; Ctrl+V pastes images from other apps) — PNG, JPEG, GIF, fitted within 400 × 300 pt.
- **R5 Save .pptx** (`PptxExportService`, Ctrl+S / Ctrl+Shift+S) — validator-clean files that PowerPoint opens without repair.
- **R6 Open .pptx** (`PptxImportService`, Ctrl+O, File › Open with the 10 most recent files) — unsupported content is skipped and reported.

### Optional features
- **Layouts and placeholders** (`LayoutFactory`) — Title Slide, Title and Content, Blank at PowerPoint's default positions. Empty placeholders show a dashed outline and "Click to add title" (editor only; never exported or shown in the slideshow). Home › Reset restores them.
- **Text formatting** — font, size, Increase/Decrease Font Size, Clear All Formatting, bold, italic, underline, strikethrough, font colour, Align Left/Center/Right/Justify, vertical anchor; applies to every selected text box.
- **Clipboard** — Cut, Copy, Paste within and across slides; Select All; Arrange (z-order).
- **Find and Replace** across all slides (Ctrl+F / Ctrl+H).
- **Transitions** — None, Fade, Push, Wipe; Preview on the canvas; Apply To All.
- **Slide Show** — From Beginning (F5) or From Current Slide (Shift+F5), with animated transitions.
- **Speaker notes** — collapsible notes pane, saved in the `.pptx` notes pages.
- **Views** — Normal and Slide Sorter (drag to reorder, double-click to open); thumbnails can also be dragged.
- **Zoom** — View › Zoom, status-bar slider (10–400 %), Fit to Window; gridlines.
- **Undo / Redo** (Ctrl+Z / Ctrl+Y) for every edit.
- **English ↔ Kannada** — File › Options or click the language in the status bar; instant, remembered between runs. Kannada text in slides and notes is exported with `kn-IN` and the Nirmala UI font.
- **Themes** — follows the Windows light/dark setting, or force Light/Dark in File › Options; PowerPoint-style accent `#C43E1C`.
- **Command search** — the title-bar search box (Alt+Q) finds and runs any implemented command by name.

PowerPoint features this version does not implement (Draw, Animations, Record, Review, Tables, Shapes, …) still appear in their PowerPoint position, disabled, with the tooltip "Not available in this version".

## Run

Requires Windows 10/11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
dotnet run --project src/slidecraft
```

Publish a single-file executable:

```powershell
dotnet publish src/slidecraft -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

## Tests

```powershell
dotnet test
```

| File | Covers |
|---|---|
| `RoundTripTests.cs` | Save → open round trip (text, bold, italic, colour, size, image, transition, positions within 1 pt), Kannada and mixed-script text, `OpenXmlValidator` reports zero errors, unsupported shapes skipped, undo/redo |
| `PlaceholderAndNotesTests.cs` | Layout geometry, empty placeholders not exported, placeholder roles kept, underline / strikethrough / font / alignment / vertical anchor round trips, speaker notes round trip |
| `EndToEndTests.cs` | Builds a 3-slide deck through the real commands, saves, reopens and compares; PowerPoint-style and sample decks; corrupt, empty, missing and locked files; cancelled dialogs |
| `RibbonCommandTests.cs` | Clipboard, Select All, font and paragraph commands, Arrange, Find/Replace, Reset, slide moves, transitions, zoom, views, Help |
| `ShellTests.cs` | Title-bar command search, window title, theme persistence, recent files, slideshow start, notes |
| `LocalizationTests.cs` | English/Kannada key parity, every Kannada value translated, `{0}` placeholders match, switching and persistence |
| `ResourceKeyUsageTests.cs` | Every string key used in code exists in both languages; no unused keys; no literal text in XAML |
| `TextEditingAndFontTests.cs` | Typed text commits to the model and marks the deck dirty; one undo step per edit; editing keys never reach window shortcuts; Kannada + English save/open round trip; per-script runs tagged `en-US` / `kn-IN`; `SlideFontFamily` / `AppFontFamily` resources and the bundled Noto Sans Kannada resolve; "Calibri Light" bold/italic |
| `UiSmokeTests.cs` | **Opt-in** (FlaUI): starts the app, clicks the empty title placeholder, types `Hello`, checks the editor, the rendered slide text and the `*` in the title. It moves the real mouse and keyboard, so it is skipped unless `SLIDECRAFT_UI_TESTS=1` |

To run the UI smoke test too (do not touch the mouse or keyboard while it runs):

```powershell
$env:SLIDECRAFT_UI_TESTS = "1"; dotnet test --filter UiSmokeTests; Remove-Item Env:SLIDECRAFT_UI_TESTS
```

Set `SLIDECRAFT_E2E_OUTPUT` to a folder before `dotnet test` to keep the generated decks for opening in PowerPoint or LibreOffice. The click-by-click manual test script is [docs/ManualTestChecklist.md](docs/ManualTestChecklist.md).

## Libraries

| Library | Purpose | Why |
|---|---|---|
| **DocumentFormat.OpenXml (3.5.1)** | Read and write `.pptx` presentations | Official Microsoft Open XML SDK, MIT licence, assignment-recommended for C#; produces valid PresentationML without Office installed. |
| **Fluent.Ribbon (11.0.2)** | Office-style ribbon, Backstage (File tab), Quick Access Toolbar, ribbon window and light/dark theming (via its ControlzEx `ThemeManager`) | MIT licence, maintained, targets `net8.0-windows`; the mature open-source WPF ribbon that reproduces Office behaviour (groups that shrink and collapse on narrow windows, KeyTips, Backstage) without depending on Office. Icons are glyphs from the Windows "Segoe Fluent Icons" / "Segoe MDL2 Assets" fonts, so no Microsoft image assets are copied. |
| **CommunityToolkit.Mvvm (8.4.2)** | MVVM helpers | Source generators for `[ObservableProperty]` and `[RelayCommand]` keep the view models small. |
| **FlaUI.UIA3 (5.0.0)** — tests only | UI Automation for the opt-in smoke test | MIT licence; drives the real app through Windows UI Automation. |

## Keyboard shortcuts

| Keys | Action | Keys | Action |
|---|---|---|---|
| Ctrl+N / Ctrl+O | New / Open | Ctrl+B / I / U | Bold / Italic / Underline |
| Ctrl+S / Ctrl+Shift+S | Save / Save As | Ctrl+Shift+> / < | Increase / Decrease Font Size |
| Ctrl+M | New Slide | Ctrl+Space | Clear All Formatting |
| Ctrl+Z / Ctrl+Y | Undo / Redo | Ctrl+L / E / R / J | Align Left / Center / Right / Justify |
| Ctrl+X / C / V | Cut / Copy / Paste | Ctrl+F / Ctrl+H | Find / Replace |
| Ctrl+A | Select All on the slide | Alt+Q | Command search |
| Delete | Delete selected elements | F5 / Shift+F5 | Slide show from beginning / current slide |
| Ctrl+click | Add to selection | Esc, arrows, Space | End / navigate the slide show |

Help › Keyboard Shortcuts shows the same list inside the app.

## Language

- **File › Options › Language**, or click **English (United States)** / **ಕನ್ನಡ (ಭಾರತ)** in the status bar.
- The interface switches instantly and starts in the same language next time (`%LOCALAPPDATA%\slidecraft\language.txt`).
- Only the interface is translated; text you type on slides is never changed.
- Kannada renders with the Nirmala UI font (included with Windows 10/11).

## Fonts

Both font chains are defined once, in `src/slidecraft/Helpers/SlideFonts.cs`. WPF falls back per character, so mixed English and Kannada text renders without any setting.

| Resource | Used for | Chain |
|---|---|---|
| `SlideFontFamily` | Slide text and the inline text editor | the text box's font (default Calibri) → Nirmala UI → Noto Sans Kannada (bundled) |
| `AppFontFamily` | Ribbon, panes, dialogs | Segoe UI Variable Text → Segoe UI → Nirmala UI → Noto Sans Kannada (bundled) |

- **Noto Sans Kannada** (Regular and Bold, v2.006 from [notofonts/kannada](https://github.com/notofonts/kannada)) is bundled as a WPF resource in `src/slidecraft/Assets/Fonts/` under the SIL Open Font License 1.1 ([LICENSES/NotoSansKannada-OFL.txt](LICENSES/NotoSansKannada-OFL.txt)). It is only a safeguard: Nirmala UI is used first.
- **Saved .pptx files do not embed fonts.** Kannada runs are written with `lang="kn-IN"` and Nirmala UI as the complex-script font, so PowerPoint on Windows 10/11 shows them correctly. On a computer without Nirmala UI (for example macOS), PowerPoint substitutes another Kannada font.
- Fonts named after a face, such as the title font "Calibri Light", are drawn with the real family at that weight, so Bold and Italic work on them as in PowerPoint.

## Troubleshooting

### Typing Kannada

1. Open Windows **Settings › Time & language › Language & region**.
2. Under **Preferred languages** choose **Add a language**, search for **Kannada (ಕನ್ನಡ)**, and install it.
3. Select Kannada › **⋯ › Language options › Add a keyboard**: **Kannada Phonetic** (type the sound in English letters, e.g. `namaskaara`, and pick the suggestion) or **Kannada** (InScript layout).
4. In the app, click into a text box and press **Win+Space** (or click the language indicator on the taskbar) to switch between English and Kannada.

Pasting Kannada text (Ctrl+V) works without installing anything.

### Which fonts are used

Slide text uses the text box's font, then **Nirmala UI**, then the bundled **Noto Sans Kannada**; the interface uses **Segoe UI Variable Text / Segoe UI**, then the same Kannada fonts. Nirmala UI ships with Windows 10 and 11, so nothing needs installing (see [Fonts](#fonts)). If Kannada shows as boxes, check that Nirmala UI is present in **Settings › Personalization › Fonts**; the bundled Noto Sans Kannada is used if it is not.

### Typing does nothing on the slide

Single-click an empty placeholder (**Click to add title**) or double-click a text box: a caret appears and the box enters edit mode. A single click on a text box that already has text only selects it (so it can be moved). Esc or a click outside ends editing; the text is already saved to the slide.

## Limitations

- Charts, SmartArt, tables, groups and animations from other decks are not imported (they are skipped and reported).
- Formatting is per text box, not per character: Bold, Italic, Underline, size, font, colour and alignment apply to the whole box, also while editing with only part of the text selected. On import, the first run's formatting applies to the whole box.
- One slide size (Widescreen 16:9); no themes, shapes, bullets or animations (their ribbon buttons are disabled).
- The title-bar search box is not reachable through UI Automation tree navigation (a Fluent.Ribbon limitation); use Alt+Q to focus it.
