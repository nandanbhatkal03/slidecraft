# Manual Test Checklist

Click-by-click checks for every requirement, run once in English and once in Kannada.
Tick each box. If something fails, note the step number and what you saw.

## Before you start

1. Build and start the app:
   ```powershell
   dotnet run --project src/slidecraft -c Release
   ```
2. Have these ready in a folder, for example `C:\slidecraft-test\`:
   - `photo.png` (any PNG, ideally wider than 400 px)
   - `photo.jpg` (any JPEG)
   - `corrupt.pptx`: any text file renamed to `.pptx`
   - `empty.pptx`: a 0-byte file (in PowerShell: `New-Item C:\slidecraft-test\empty.pptx`)
   - `external.pptx`: a deck made in PowerPoint or LibreOffice, ideally with a chart or SmartArt
3. To start from English, delete `%LOCALAPPDATA%\slidecraft\language.txt` if it exists.

### Label reference (English → Kannada)

| English | ಕನ್ನಡ | | English | ಕನ್ನಡ |
|---|---|---|---|---|
| File | ಕಡತ | | Undo / Redo | ರದ್ದುಮಾಡಿ / ಮರಳಿ ಮಾಡಿ |
| Insert | ಸೇರಿಸಿ | | Slideshow | ಸ್ಲೈಡ್‌ಶೋ |
| Slide | ಸ್ಲೈಡ್ | | Font Size | ಅಕ್ಷರ ಗಾತ್ರ |
| View | ವೀಕ್ಷಣೆ | | Color | ಬಣ್ಣ |
| Language | ಭಾಷೆ | | Layout | ವಿನ್ಯಾಸ |
| New / Open | ಹೊಸದು / ತೆರೆಯಿರಿ | | Transition | ಪರಿವರ್ತನೆ |
| Save / Save As | ಉಳಿಸಿ / ಹೀಗೆ ಉಳಿಸಿ | | Title Slide | ಶೀರ್ಷಿಕೆ ಸ್ಲೈಡ್ |
| New Slide | ಹೊಸ ಸ್ಲೈಡ್ | | Title and Content | ಶೀರ್ಷಿಕೆ ಮತ್ತು ವಿಷಯ |
| Duplicate Slide | ಸ್ಲೈಡ್ ನಕಲಿಸಿ | | Blank | ಖಾಲಿ |
| Delete Slide | ಸ್ಲೈಡ್ ಅಳಿಸಿ | | Fade / Push / Wipe | ಮಸುಕಾಗಿಸು / ತಳ್ಳು / ಒರೆಸು |
| Move Up / Down | ಮೇಲೆ ಸರಿಸಿ / ಕೆಳಗೆ ಸರಿಸಿ | | Text Box / Image | ಪಠ್ಯ ಪೆಟ್ಟಿಗೆ / ಚಿತ್ರ |

---

## Part 1: English UI

### R1: New presentation
1. [ ] Start the app. **Expect:** title `Mini PowerPoint`, one blank slide, thumbnail `1`, status bar `Slide 1 of 1`, no "Unsaved changes".
2. [ ] Press **Ctrl+M**, then **File → New**. **Expect:** prompt *Save changes before closing?* with Yes / No / Cancel.
3. [ ] Click **Cancel**. **Expect:** still 2 slides.
4. [ ] **File → New** again, click **No**. **Expect:** back to one blank slide, title has no `*`.

### R2: Add slides
5. [ ] Click **New Slide** on the toolbar twice. **Expect:** thumbnails `1 2 3`, status `Slide 3 of 3`, title starts with `*`, status shows *Unsaved changes*.
6. [ ] **Slide → New Slide** and **Ctrl+M** each add one more slide.

### R3: Text boxes
7. [ ] Select slide 1, click **T** (Text Box). **Expect:** a box reading *Click to add text* appears selected, with corner handles.
8. [ ] Double-click it, type `Hello world`, click empty canvas. **Expect:** text is kept.
9. [ ] Drag the box. **Expect:** it moves and stays inside the slide.
10. [ ] Drag a corner handle. **Expect:** it resizes; text wraps.
11. [ ] Select it and press **Delete**. **Expect:** it disappears. **Ctrl+Z** brings it back.

### R4: Images
12. [ ] **Insert → Image**, choose `photo.png`. **Expect:** image appears no larger than 400×300 pt, aspect ratio kept.
13. [ ] Move, resize, and **Delete** it as in steps 9–11.
14. [ ] Insert `photo.jpg`. **Expect:** works the same.
15. [ ] In the image dialog, click **Cancel**. **Expect:** nothing happens, no error.
16. [ ] Insert a text file renamed to `.png`. **Expect:** error *Could not open the file.*, no crash.

### O1: Layouts
17. [ ] On a slide, set **Layout → Title Slide**. **Expect:** large bold *Click to add title* plus a subtitle.
18. [ ] **Layout → Title and Content**. **Expect:** title at top, body box below.
19. [ ] **Layout → Blank**. **Expect:** slide is emptied. **Ctrl+Z** restores the previous layout.

### O2: Text formatting
20. [ ] Select a text box, click **B** (or **Ctrl+B**). **Expect:** bold. Click again: normal.
21. [ ] Click **I** (or **Ctrl+I**). **Expect:** italic.
22. [ ] **Font Size → 44**. **Expect:** text grows. Type `13` in the box and press Enter. **Expect:** size 13.
23. [ ] **Color → Red**, then **Blue**. **Expect:** text colour changes each time.
24. [ ] Click another text box. **Expect:** Font Size and Color show *that* box's values.

### O3: Transitions
25. [ ] Slide 1: **Transition → Fade**; slide 2: **Push**; slide 3: **Wipe**.
26. [ ] Click between slides. **Expect:** the dropdown shows each slide's own transition, and just switching slides does not add `*` to the title.

### O4: Slideshow
27. [ ] Select slide 1, press **F5**. **Expect:** full-screen, black surround, no cursor.
28. [ ] Press **→**, **Space**, **Page Down** to advance and **←** to go back. **Expect:** each transition animates (fade / push / wipe).
29. [ ] Press **Esc**. **Expect:** back in the editor on the same deck.
30. [ ] **View → Slideshow** also starts it.

### O5: Slide operations and undo/redo
31. [ ] Right-click thumbnail 2 → **Duplicate Slide**. **Expect:** a copy appears after it with the same content.
32. [ ] Right-click → **Move Up**, then **Move Down**. **Expect:** order changes; numbers re-sequence.
33. [ ] Right-click → **Delete Slide**. **Expect:** slide removed. With only one slide left, Delete does nothing.
34. [ ] Press **Ctrl+Z** several times, then **Ctrl+Y**. **Expect:** each step is undone, then redone.

### R5: Save
35. [ ] **Ctrl+S** on a never-saved deck. **Expect:** Save dialog with file name `Presentation.pptx`.
36. [ ] Click **Cancel**. **Expect:** no error; title keeps `*`.
37. [ ] **Ctrl+S**, save as `C:\slidecraft-test\test-en.pptx`. **Expect:** *Presentation saved successfully.*, title `Mini PowerPoint — test-en.pptx`, no `*`.
38. [ ] Open `test-en.pptx` in PowerPoint (keep it open). Back in the app, make a change and press **Ctrl+S**. **Expect:** error *Could not save the file.*, no crash, title keeps `*`. Close PowerPoint and save again: it succeeds.

### R6: Open
39. [ ] **File → New** (answer **No**), then **Ctrl+O** → `test-en.pptx`. **Expect:** all slides, text, formatting, images, positions and transitions are as saved.
40. [ ] **Ctrl+O** → `external.pptx`. **Expect:** opens; if it has charts, SmartArt or tables you see *Some unsupported elements were skipped.*
41. [ ] **Ctrl+O** → `corrupt.pptx`. **Expect:** *Could not open the file.* plus details; the previous deck is still shown.
42. [ ] **Ctrl+O** → `empty.pptx`. **Expect:** the same error, no crash.
43. [ ] **Ctrl+O** → **Cancel**. **Expect:** nothing changes.

### Exit
44. [ ] Make a change, click the window **X**. **Expect:** *Save changes before closing?* — **Cancel** keeps the app open; **No** closes it.

---

## Part 2: Language switching and Kannada UI

### O6: Toggle and persistence
45. [ ] Start the app (English). The toolbar's right end shows **ಕನ್ನಡ**; hover over it. **Expect:** tooltip *Switch the interface to Kannada*.
46. [ ] Click **ಕನ್ನಡ**. **Expect:** instantly, with no restart, menus, toolbar, format bar, Layout/Transition dropdowns, status bar (`ಸ್ಲೈಡ್ 1 / 1`) and title (`ಮಿನಿ ಪವರ್‌ಪಾಯಿಂಟ್`) are Kannada. The button now reads **English**.
47. [ ] Open **ಭಾಷೆ** (Language). **Expect:** check mark on **ಕನ್ನಡ**, none on **English**.
48. [ ] Click **ಭಾಷೆ → English**, then **ಭಾಷೆ → ಕನ್ನಡ**. **Expect:** switches each way; the check mark moves.
49. [ ] With Kannada active, close the app (**ಕಡತ → ನಿರ್ಗಮಿಸಿ**) and start it again. **Expect:** it starts in Kannada.
50. [ ] Switch to English, restart. **Expect:** it starts in English. Switch back to Kannada for Part 2.

### No clipped Kannada text (check every item; nothing cut off at top, bottom or side; no overlap)
51. [ ] Each top-level menu: **ಕಡತ, ಸೇರಿಸಿ, ಸ್ಲೈಡ್, ವೀಕ್ಷಣೆ, ಭಾಷೆ**. Open each and read every item.
52. [ ] Every toolbar button, including **ರದ್ದುಮಾಡಿ** and **ಸ್ಲೈಡ್‌ಶೋ**. Shrink the window: buttons that don't fit move into the toolbar's overflow arrow instead of being cut.
53. [ ] Format bar: **ಅಕ್ಷರ ಗಾತ್ರ** label and **ಬಣ್ಣ** dropdown. Open the colour list: **ಕಪ್ಪು, ಕೆಂಪು, ನೀಲಿ, ಹಸಿರು, ಕಿತ್ತಳೆ, ನೇರಳೆ, ಬೂದು, ಬಿಳಿ**.
54. [ ] Bottom bar: **ವಿನ್ಯಾಸ** and **ಪರಿವರ್ತನೆ** dropdowns, open and closed (for example **ಶೀರ್ಷಿಕೆ ಮತ್ತು ವಿಷಯ**, **ಯಾವುದೂ ಇಲ್ಲ**).
55. [ ] Right-click a thumbnail: context menu items.
56. [ ] Hover each toolbar button: tooltips are Kannada and readable.
57. [ ] Status bar after an edit: **ಉಳಿಸದ ಬದಲಾವಣೆಗಳಿವೆ**.

### Kannada dialogs and messages
58. [ ] **ಕಡತ → ಹೀಗೆ ಉಳಿಸಿ**. **Expect:** file-type filter *PowerPoint ಕಡತಗಳು (\*.pptx)*, default name `ಪ್ರಸ್ತುತಿ.pptx`. Cancel.
59. [ ] **ಸೇರಿಸಿ → ಚಿತ್ರ**. **Expect:** title *ಚಿತ್ರ ಆಯ್ಕೆಮಾಡಿ*, filter *ಚಿತ್ರ ಕಡತಗಳು*. Cancel.
60. [ ] Open `corrupt.pptx`. **Expect:** *ಕಡತವನ್ನು ತೆರೆಯಲು ಸಾಧ್ಯವಾಗಲಿಲ್ಲ.* (fully visible; the detail line below may be English — it comes from Windows).
61. [ ] Open `external.pptx` with unsupported content. **Expect:** *ಕೆಲವು ಬೆಂಬಲಿಸದ ಅಂಶಗಳನ್ನು ಬಿಡಲಾಗಿದೆ.*
62. [ ] Make a change, **ಕಡತ → ಹೊಸದು**. **Expect:** *ಮುಚ್ಚುವ ಮೊದಲು ಬದಲಾವಣೆಗಳನ್ನು ಉಳಿಸಬೇಕೇ?*, dialog title *ದೃಢೀಕರಿಸಿ*. Yes/No/Cancel buttons follow the Windows language (normal).
63. [ ] Save successfully. **Expect:** *ಪ್ರಸ್ತುತಿಯನ್ನು ಯಶಸ್ವಿಯಾಗಿ ಉಳಿಸಲಾಗಿದೆ.*

### Repeat the feature checks in Kannada
64. [ ] Repeat steps **1–44** using the Kannada labels from the table above. **Expect:** identical behaviour. New layouts and text boxes get Kannada placeholders (*ಶೀರ್ಷಿಕೆ ಸೇರಿಸಲು ಕ್ಲಿಕ್ ಮಾಡಿ*, *ಪಠ್ಯ ಸೇರಿಸಲು ಕ್ಲಿಕ್ ಮಾಡಿ*). Text already on slides does **not** change when switching language.

### Kannada slide content survives save → reopen
65. [ ] New deck. Add a text box and type (or paste) `ನಮಸ್ಕಾರ, Hello ಕನ್ನಡ`. Make it bold, 36 pt, blue. Add a **ಶೀರ್ಷಿಕೆ ಸ್ಲೈಡ್** layout slide.
66. [ ] Save as `C:\slidecraft-test\test-kn.pptx`. **New**, then open it again. **Expect:** text identical, with correct conjuncts (ಸ್ಕಾ, ನ್ನ); formatting kept.
67. [ ] **F5**: Kannada renders correctly in the slideshow.

---

## Part 3: Compatibility with PowerPoint and LibreOffice

68. [ ] Open `test-en.pptx` in **Microsoft PowerPoint**. **Expect:** opens with **no** "PowerPoint found a problem with content… Repair" prompt. Slides, text, bold/italic/colours, images, positions as in the app; **Transitions** tab shows Fade / Push / Wipe on the right slides.
69. [ ] Open `test-kn.pptx` in PowerPoint. **Expect:** no repair prompt; Kannada is shaped correctly (not boxes or broken conjuncts). Click into the Kannada text: **Review → Language** shows *Kannada*.
70. [ ] Open `test-en.pptx` in **LibreOffice Impress**. **Expect:** no repair or "corrupt file" dialog; content and transitions present.
71. [ ] Open `test-kn.pptx` in LibreOffice Impress. **Expect:** no dialog; Kannada renders correctly.
72. [ ] In PowerPoint, save `test-en.pptx` under a new name, then open that copy in the app. **Expect:** opens; text and images come through.

---

## Result

| Area | Steps | Pass / Fail | Notes |
|---|---|---|---|
| R1–R6 (English) | 1–16, 35–44 | | |
| O1–O5 (English) | 17–34 | | |
| O6 toggle and persistence | 45–50 | | |
| No clipped Kannada text | 51–57 | | |
| Kannada dialogs | 58–63 | | |
| Features in Kannada | 64 | | |
| Kannada save/reopen | 65–67 | | |
| PowerPoint / LibreOffice | 68–72 | | |
