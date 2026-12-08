# Manual Test Checklist

Click-by-click checks for the PowerPoint-style interface, run once in English and once in Kannada.
Tick each box; if something fails, note the step number and what you saw.

## Before you start

1. Start the app:
   ```powershell
   dotnet run --project src/slidecraft -c Release
   ```
2. Prepare a folder, e.g. `C:\slidecraft-test\`, with `photo.png`, `photo.jpg`, `corrupt.pptx` (a text file renamed), `empty.pptx` (0 bytes) and `external.pptx` (a deck made in PowerPoint, ideally with a chart or SmartArt).
3. For a clean start, delete `%LOCALAPPDATA%\slidecraft\language.txt` and `%LOCALAPPDATA%\slidecraft\settings.json`.
4. Every disabled ribbon control mentioned below must show the tooltip **"Not available in this version"** (ಕನ್ನಡ: **"ಈ ಆವೃತ್ತಿಯಲ್ಲಿ ಲಭ್ಯವಿಲ್ಲ"**) when you hover it.

### Label reference (English → ಕನ್ನಡ)

| English | ಕನ್ನಡ | | English | ಕನ್ನಡ |
|---|---|---|---|---|
| File / Home / Insert | ಕಡತ / ಮುಖಪುಟ / ಸೇರಿಸಿ | | Paste / Cut / Copy | ಅಂಟಿಸಿ / ಕತ್ತರಿಸಿ / ನಕಲಿಸಿ |
| Draw / Design | ಚಿತ್ರಿಸಿ / ರೂಪಕಲ್ಪನೆ | | New Slide / Layout / Reset | ಹೊಸ ಸ್ಲೈಡ್ / ವಿನ್ಯಾಸ / ಮರುಹೊಂದಿಸಿ |
| Transitions / Animations | ಪರಿವರ್ತನೆಗಳು / ಅನಿಮೇಷನ್‌ಗಳು | | Find / Replace / Select | ಹುಡುಕು / ಬದಲಾಯಿಸಿ / ಆಯ್ಕೆ |
| Slide Show / Record | ಸ್ಲೈಡ್ ಶೋ / ರೆಕಾರ್ಡ್ | | Arrange | ಜೋಡಣೆ |
| Review / View / Help | ಪರಿಶೀಲನೆ / ವೀಕ್ಷಣೆ / ಸಹಾಯ | | Pictures / Text Box | ಚಿತ್ರಗಳನ್ನು ಸೇರಿಸಿ / ಪಠ್ಯ ಪೆಟ್ಟಿಗೆ |
| Options | ಆಯ್ಕೆಗಳು | | Preview / Apply To All | ಮುನ್ನೋಟ ನೋಡಿ / ಎಲ್ಲಕ್ಕೂ ಅನ್ವಯಿಸಿ |
| From Beginning / From Current Slide | ಆರಂಭದಿಂದ / ಪ್ರಸ್ತುತ ಸ್ಲೈಡ್‌ನಿಂದ | | Normal / Slide Sorter | ಸಾಮಾನ್ಯ / ಸ್ಲೈಡ್ ವಿಂಗಡಣೆ |
| Notes / Gridlines | ಟಿಪ್ಪಣಿಗಳು / ಗ್ರಿಡ್‌ಲೈನ್‌ಗಳು | | Zoom / Fit to Window | ಜೂಮ್ ಮಾಡಿ / ಕಿಟಕಿಗೆ ಹೊಂದಿಸಿ |
| Keyboard Shortcuts / About | ಕೀಬೋರ್ಡ್ ಶಾರ್ಟ್‌ಕಟ್‌ಗಳು / ಕುರಿತು | | Title Slide / Title and Content / Blank | ಶೀರ್ಷಿಕೆ ಸ್ಲೈಡ್ / ಶೀರ್ಷಿಕೆ ಮತ್ತು ವಿಷಯ / ಖಾಲಿ |

---

## Part 1 — English UI

### A. Window shell
1. [ ] Start the app. **Expect:** title bar shows the Quick Access Toolbar (Save, Undo, Redo, Start From Beginning) at the left, **Presentation1 - Mini PowerPoint** centred, a **Search** box centre-right, and minimise/maximise/close at the far right.
2. [ ] **Expect:** one slide using the Title Slide layout: dashed boxes with **Click to add title** (large, centred, near the bottom of its box) and **Click to add subtitle**. The thumbnail on the left shows `1` and an orange-red frame; it does **not** show the prompts.
3. [ ] Status bar: **Slide 1 of 1**, **English (United States)**, Accessibility (greyed), and on the right Notes, Comments (greyed), four view buttons, the zoom slider with a percentage, and Fit to Window.
4. [ ] Type in the notes pane (**Click to add notes**). **Expect:** the title bar shows **Presentation1* - Mini PowerPoint**. Drag the splitter above the notes to resize it.
5. [ ] Press **Alt+Q** and type `slide`. **Expect:** a list of matching commands (New Slide, Duplicate Slide, …). Press ↓ then Enter. **Expect:** the command runs and the search box empties. Type `zzzz`: **Expect:** "No matching commands". Press Esc.

### B. Theme
6. [ ] **File › Options › Office Theme**: choose **Dark**. **Expect:** ribbon, panes and status bar turn dark immediately; the slide stays white; the selected tab underline and thumbnail frame stay orange-red.
7. [ ] Choose **Light**, then **Use system setting**. **Expect:** light, then the Windows setting (Settings › Personalization › Colors › Choose your mode).
8. [ ] With **Use system setting**, switch Windows between Light and Dark. **Expect:** the app follows within a second.
9. [ ] Choose **Dark**, close and restart the app. **Expect:** it starts dark.

### C. File (Backstage)
10. [ ] Click **File**. **Expect:** a full-window page with a left rail: Home, New, Open, Save, Save As, Print, Share, Export (these three greyed), Close, Options; a back arrow at the top.
11. [ ] **Save As** → `C:\slidecraft-test\test-en.pptx`. **Expect:** *Presentation saved successfully.*; title **test-en - Mini PowerPoint**.
12. [ ] **File › Open**: **Expect:** **Browse** plus a **Recent** list containing `test-en.pptx` (newest first, at most 10). Click it: **Expect:** it opens.
13. [ ] **File › Close** with unsaved changes: **Expect:** *Save changes before closing?* — Cancel keeps everything.
14. [ ] **File › Print / Share / Export**: greyed, tooltip "Not available in this version".

### D. Home tab
15. [ ] Groups left to right: **Clipboard, Slides, Font, Paragraph, Drawing, Editing** — no add-in group.
16. [ ] Click into the title placeholder once. **Expect:** a caret appears immediately (single click). Type `Quarterly review`, click the empty canvas. **Expect:** the dashed outline disappears; the thumbnail now shows the title.
17. [ ] Select the title box. **Expect:** a thin orange-red border with **8** round handles (4 corners, 4 sides). Drag each side handle: only that dimension changes. Drag a corner: both change. **Ctrl+Z** undoes each resize.
18. [ ] **Clipboard:** Cut (Ctrl+X) the title, go to another slide, **Paste** (Ctrl+V): it appears at the same position. **Copy** + **Paste** on the same slide: the copy is offset down-right. Copy an image in Paint or a browser and Paste: it becomes a picture. **Format Painter** is greyed.
19. [ ] **Slides:** **New Slide** (big button) adds a Title and Content slide; its arrow opens a gallery of Title Slide / Title and Content / Blank. **Layout** applies a layout to the current slide. Move/resize a placeholder then **Reset**: it returns to its default position; a deleted placeholder comes back. **Section** greyed.
20. [ ] **Font:** with a text box selected — pick a font (e.g. Georgia), type `30` in the size box + Enter, **Increase/Decrease Font Size** step through 28, 32…, **Clear All Formatting** removes bold/italic/underline/strike/colour. **Bold / Italic / Underline / Strikethrough** toggle and show as pressed. **Font Color**: the arrow opens 8 colours; the button applies the last colour. **Character Spacing, Change Case, Text Highlight Color** greyed.
21. [ ] **Paragraph:** **Align Left / Center / Right / Justify** change the text and the pressed button follows the selection. Bullets, Numbering, Decrease/Increase List Level, Line Spacing, Text Direction, Align Text, Convert to SmartArt, Columns greyed.
22. [ ] **Drawing:** **Arrange ▾** → Bring to Front / Send to Back / Bring Forward / Send Backward on overlapping boxes change which one is on top. Shapes, Quick Styles, Shape Fill, Shape Outline, Shape Effects greyed.
23. [ ] **Editing:** **Find** (Ctrl+F) — type a word on another slide, **Find Next**: that slide opens and the box is selected; a missing word shows "We couldn't find what you were looking for." **Replace** (Ctrl+H) — **Replace All** reports "Replaced N occurrence(s)." and one **Ctrl+Z** undoes all. **Select ▾ › Select All** (Ctrl+A) selects every element; Delete removes them; Ctrl+Z restores.
24. [ ] Ctrl+click two boxes: both selected; Bold applies to both.

### E. Insert tab
25. [ ] Groups: Slides, Tables, Images, Illustrations, Links, Comments, Text, Symbols, Media.
26. [ ] **Pictures** inserts `photo.png` (fits 400 × 300 pt, aspect kept) and `photo.jpg`. Cancelling the dialog does nothing.
27. [ ] **Text Box** adds a text box. **New Slide** works as on Home.
28. [ ] Greyed: Table, Screenshot, Photo Album, Shapes, Icons, 3D Models, SmartArt, Chart, Link, Action, Comment, Header & Footer, WordArt, Date & Time, Slide Number, Object, Equation, Symbol, Video, Audio, Screen Recording.

### F. Draw, Design, Animations, Record, Review tabs
29. [ ] **Draw:** Pen, Pencil, Highlighter, Eraser, Ink to Shape, Ink to Math, Ink Replay — all greyed.
30. [ ] **Design:** Office Theme, Variants, Format Background greyed. **Slide Size ▾** shows **Widescreen (16:9)** checked; Standard (4:3) and Custom Slide Size greyed.
31. [ ] **Animations:** Preview, Animation Styles, Effect Options, Add Animation, Animation Pane, Trigger, Animation Painter, Start, Duration, Delay, Move Earlier, Move Later — all greyed.
32. [ ] **Record:** Record, From Current Slide, From Beginning, Screen Recording, Export to Video — all greyed.
33. [ ] **Review:** Spelling, Thesaurus, Translate, Language, New Comment, Show Comments, Compare — all greyed.

### G. Transitions tab
34. [ ] The gallery shows None, Fade, Push, Wipe with the current one highlighted. Pick **Fade** on slide 1, **Push** on 2, **Wipe** on 3; switching slides moves the highlight.
35. [ ] **Preview** plays the transition on the canvas.
36. [ ] **Apply To All** gives every slide the current transition (Ctrl+Z undoes). Effect Options, Sound, Duration, On Mouse Click, After greyed.

### H. Slide Show tab
37. [ ] **From Beginning** (F5) starts at slide 1; **From Current Slide** (Shift+F5) at the selected slide. Arrows/Space/Page Down advance, Esc ends; transitions animate; empty placeholders are not shown.
38. [ ] Present Online, Custom Slide Show, Set Up Slide Show, Hide Slide, Rehearse Timings, Record, the three check boxes, Monitor and Use Presenter View greyed.

### I. View tab
39. [ ] **Slide Sorter**: all slides in a grid; drag a slide to a new position; double-click a slide to return to **Normal** with it selected.
40. [ ] In Normal view, drag a thumbnail to a new position. Right-click a thumbnail: New Slide, Duplicate Slide, Delete Slide, Move Up, Move Down all work.
41. [ ] **Gridlines** draws a grid over the slide (not in the slideshow, not in the saved file). **Notes** hides/shows the notes pane.
42. [ ] **Zoom** opens a dialog: choose 200 % → the slide is twice as large with scrollbars; typing 5 or 500 is refused. **Fit to Window** fits the slide again.
43. [ ] Notes Page, Reading View, Ruler, Guides, Color, Grayscale, Black and White, New Window, Arrange All, Cascade, Switch Windows greyed.

### J. Help tab
44. [ ] **Help** greyed. **Keyboard Shortcuts** lists every shortcut. **About** shows the app name, version, the libraries (DocumentFormat.OpenXml, Fluent.Ribbon, ControlzEx, CommunityToolkit.Mvvm, .NET/WPF) and their MIT licences.

### K. Status bar
45. [ ] Slide counter updates when switching slides (**Slide 2 of 3**).
46. [ ] **Notes** toggles the notes pane. **Normal / Slide Sorter** switch views (the active one is underlined). **Reading View** greyed. The **Slide Show** icon starts from the current slide.
47. [ ] Drag the zoom slider: the slide scales from 10 % to 400 %; **−** and **+** step by 10 %; clicking the percentage opens the Zoom dialog; **Fit to Window** fits again.
48. [ ] Make the window narrow: the Accessibility text shortens with "…"; Notes and the other items stay readable.

### L. Ribbon on narrow windows
49. [ ] Make the window about 900 px wide. **Expect:** groups shrink to smaller buttons, then collapse into drop-down buttons (Font, Paragraph); nothing is cut off; the tab strip scrolls if needed.

### M. Notes and placeholders in the saved file
50. [ ] Add notes on slides 1 and 3, save as `test-notes.pptx`, **File › Close**, reopen: notes are back on the right slides.
51. [ ] Leave a subtitle placeholder empty, save, reopen: the empty subtitle shows its prompt again (it was not saved as text).

---

## Part 2 — Kannada UI

52. [ ] Click **English (United States)** in the status bar. **Expect:** instantly the title (**ಪ್ರಸ್ತುತಿ1 - ಮಿನಿ ಪವರ್‌ಪಾಯಿಂಟ್**), all tabs, group names, buttons, tooltips, Backstage, status bar (**ಸ್ಲೈಡ್ 1 / 1**, **ಕನ್ನಡ (ಭಾರತ)**) and placeholder prompts (**ಶೀರ್ಷಿಕೆ ಸೇರಿಸಲು ಕ್ಲಿಕ್ ಮಾಡಿ**) are Kannada.
53. [ ] Restart the app. **Expect:** it starts in Kannada. Switch back via **ಕಡತ › ಆಯ್ಕೆಗಳು › ಭಾಷೆ › English** and back again.
54. [ ] **No clipped Kannada text** — check each, at full width and at ~900 px: all 12 tab names; every group name; every large and small button label on Home, Insert, Transitions, Slide Show, View, Help; the Backstage rail and Options page; the status bar; the right-click thumbnail menu; tooltips (hover several, including greyed ones); the Find/Replace, Zoom, Keyboard Shortcuts and About dialogs; message boxes (save prompt, open error). Look especially at letters with parts below the line (e.g. ಬಣ್ಣ, ಸ್ಲೈಡ್, ಆಯ್ಕೆ).
55. [ ] Repeat steps **15–51** using the Kannada labels. **Expect:** identical behaviour. Text already typed on slides does **not** change language.
56. [ ] Title-bar search in Kannada: type `ಸ್ಲೈಡ್` and also `slide` — both find the slide commands.
57. [ ] Type Kannada on a slide (`ನಮಸ್ಕಾರ`) and in the notes; save as `test-kn.pptx`; reopen: both unchanged.

## Part 3 — Display scaling

58. [ ] Windows Settings › System › Display › Scale = **125 %**, sign out/in if asked, start the app. Repeat steps 1–3, 15, 52 and 54 in both languages: no clipped or overlapping labels. Set scaling back afterwards.

## Part 4 — PowerPoint and LibreOffice

59. [ ] Open `test-en.pptx`, `test-notes.pptx` and `test-kn.pptx` in **Microsoft PowerPoint**. **Expect:** no "PowerPoint found a problem with content… Repair" prompt; title placeholders behave as titles (Outline view shows them); Transitions tab shows Fade/Push/Wipe; View › Notes Page shows the notes; Kannada is shaped correctly and Review › Language shows Kannada for it.
60. [ ] Open the same files in **LibreOffice Impress**. **Expect:** no repair or "corrupt file" dialog; text, pictures, transitions and notes present.

## Part 5 — Typing English and Kannada

Needs the Windows Kannada keyboard (see README › Troubleshooting). Run the whole part once in the **Light** theme and once in the **Dark** theme (File › Options › Theme), then once more at **125 %** display scaling (Windows Settings › System › Display › Scale).

61. [ ] New presentation. Single-click **Click to add title** and type `Hello World`. **Expect:** a caret appears at once; the text appears as you type in black on the white slide (also in the Dark theme); the dashed outline and prompt disappear; the thumbnail updates while you type; the window title gets a `*`.
62. [ ] Still in the title: press Left arrow ×3, Backspace, Delete, Home, End, Enter, then type `line 2`. **Expect:** the caret moves and edits inside the text; Enter starts a new line; **no** slide is deleted and the slide does not change.
63. [ ] Ctrl+A, Ctrl+C, End, Ctrl+V, Ctrl+Z, Ctrl+Y inside the title. **Expect:** they select, copy, paste, undo and redo **text in the box**; no element is copied, pasted or deleted. With nothing selected, Ctrl+X does not cut the whole box.
64. [ ] Press Esc. **Expect:** editing ends, the box stays selected with its handles. Click empty slide space: the selection clears.
65. [ ] Insert › Text Box, double-click the new box. **Expect:** edit mode with all existing text selected. Type `Text box`. Click outside: the text stays.
66. [ ] Click the notes pane and type `English notes`. **Expect:** text appears in the notes pane.
67. [ ] Press Alt+Q and type `bold`. **Expect:** text appears in the title-bar search box and a **Bold** result is listed. Press Esc.
68. [ ] Switch to the Kannada keyboard (Win+Space). Click **Click to add subtitle** and type `ನಮಸ್ಕಾರ ಜಗತ್ತು` (with the **Kannada Phonetic** keyboard type `namaskaara jagattu` and pick the suggestions; or use the InScript **Kannada** keyboard). **Expect:** each character appears as typed; conjuncts such as ಸ್ಕಾ and ತ್ತು are joined, not shown as separate letters with a visible ್; nothing is clipped at the top or bottom. Repeat in a text box and the notes pane.
69. [ ] Copy `ನಮಸ್ಕಾರ ಜಗತ್ತು Hello` from Notepad or a browser and paste it into a text box with Ctrl+V. **Expect:** pasted exactly, Kannada and English both shaped correctly.
70. [ ] Select a text box (not editing) and click **Bold**, **Italic**, **Underline**, then **Increase Font Size** twice. **Expect:** the whole box changes, including Kannada. Then double-click the box and press Ctrl+B / Ctrl+I / Ctrl+U and the ribbon buttons while the caret is in the text. **Expect:** the whole box toggles formatting (range formatting is not supported) and you **stay in edit mode** — keep typing and the characters still appear. Also check the title (font Calibri Light): Bold and Italic must visibly apply.
71. [ ] Save as `test-typing.pptx`, close the app, reopen it and open the file. **Expect:** every text box, placeholder and the notes have exactly the text typed (compare with steps 61–70), including formatting.
72. [ ] Open `test-typing.pptx` in **PowerPoint**. **Expect:** Kannada is shaped correctly in Nirmala UI; Review › Language on the Kannada text shows Kannada; English text shows English (United States).

---

## Result

| Area | Steps | Pass / Fail | Notes |
|---|---|---|---|
| Shell, search | 1–5 | | |
| Theme | 6–9 | | |
| Backstage | 10–14 | | |
| Home | 15–24 | | |
| Insert | 25–28 | | |
| Draw / Design / Animations / Record / Review | 29–33 | | |
| Transitions / Slide Show | 34–38 | | |
| View / Help | 39–44 | | |
| Status bar / narrow window | 45–49 | | |
| Notes and placeholders in files | 50–51 | | |
| Kannada | 52–57 | | |
| 125 % scaling | 58 | | |
| PowerPoint / LibreOffice | 59–60 | | |
| Typing English and Kannada (light, dark, 125 %) | 61–72 | | |
