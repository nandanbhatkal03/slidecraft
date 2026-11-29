# Text editing bug: diagnosis (Stage 1)

**Symptom:** typing on the slide canvas (English or Kannada) does nothing, both in
empty placeholders and in normal text boxes.

## Root cause

**The slide elements never receive the mouse click, so edit mode never starts.**

`DraggableElement` is a `ContentControl` that sets `Background = Brushes.Transparent`
(`src/slidecraft/Controls/DraggableElement.cs:80`) with the comment "hit-testable
everywhere inside the box". But a `ContentControl`'s default template is only a
`ContentPresenter`: nothing in it paints `Background`, so the property has no effect
on hit testing. Everything the control does contain is deliberately invisible to hit
testing:

- the dashed placeholder outline (`DraggableElement.cs:36`, `IsHitTestVisible = false`),
- the `TextBlock` that shows the text or prompt (`DraggableElement.cs:125`, `IsHitTestVisible = false`),
- the `Grid` root has no background.

So the element is completely transparent to the mouse. A click "on" a placeholder or
text box falls through to `SlideCanvas`. `MainWindow.OnCanvasMouseDown`
(`Views/MainWindow.xaml.cs:84-89`) sees `OriginalSource == SlideCanvas`, clears the
selection and calls `SlideCanvas.Focus()`. Every keystroke then goes to the canvas,
which has no text handling, and is dropped.

This was introduced in commit `3a165fd` ("fluent stage 3"), which removed the
element's own background.

It is **not** a font problem: fonts only affect how text is drawn, and no text
editor ever existed to receive keys.

### Evidence from the running app (temporary `Debug.WriteLine` logging)

Single click on "Click to add title", then typing `Hello`:

```
[focus] MainWindow -> Canvas#SlideCanvas
[previewtext] 'H' src=Canvas#SlideCanvas
[text@window] 'H' handled=False
...
```

Double-click on "Click to add subtitle", then typing `World`: same result, focus goes
to `Canvas#SlideCanvas`, every character is unhandled. `[edit] begin` (logged in
`BeginTextEdit`) is never printed, which proves `OnMouseLeftButtonDown` on the element
never runs.

Clicking the notes pane and typing: `[focus] Canvas#SlideCanvas -> TextBox#NotesBox`,
characters `handled=True`, and the text appears. Other text inputs work.

## Checklist findings

### 1. Editing flow
- Double-click / single-click on an empty placeholder is handled in
  `DraggableElement.OnMouseLeftButtonDown` (`DraggableElement.cs:176-196`), which calls
  `BeginTextEdit` (`:245-273`). That method creates a `TextBox`, adds it to the root
  grid, and calls `_editBox.Focus()` synchronously.
- **This code is never reached** because of the hit-testing problem above.
- Secondary weaknesses (fixed in Stage 2):
  - `Focus()` is called synchronously inside the mouse-down handler, before layout. It
    should use `Keyboard.Focus` via `Dispatcher.BeginInvoke(DispatcherPriority.Input)`
    so the click's own focus handling cannot steal it back.
  - The focusable chain is fine: `DraggableElement.Focusable = true` (`:79`);
    `CanvasScroller` is `Focusable="False"` (`MainWindow.xaml:281`), but that is only a
    `ScrollViewer` and does not block focus of descendants.

### 2. Input swallowing
- `Window.InputBindings` (`MainWindow.xaml:23-50`): all bindings use Ctrl/Shift
  modifiers except `F5` and **`Delete`** (`:49`). No single printable-letter gestures.
  When a `TextBox` has focus its own class command bindings (Delete, Ctrl+A/C/V/X/Z/Y)
  are found first, so these do not steal keys from a focused editor. Ctrl+B/I/U are
  not handled by a plain `TextBox` and bubble to the window, which applies formatting
  to the whole element (that is the wanted behaviour).
- `MainWindow.OnWindowPreviewKeyDown` (`MainWindow.xaml.cs:136-143`): only handles
  Alt+Q. Does not swallow other keys.
- `MainWindow.OnSearchKeyDown` (`:146-170`): attached only to the search box.
- `DraggableElement.OnKeyDown` (`DraggableElement.cs:226-239`): Escape (when editing) and
  Delete (only when not editing). Bubbling `KeyDown`, so the editor handles keys first.
- `ResizeAdorner` (`:74`, `:118`) handles only mouse events.
- Fluent.Ribbon key tips activate only on Alt / F10; the log shows no key events
  swallowed by the ribbon.
- No `PreviewTextInput` / `TextInput` handlers exist outside `ZoomWindow`.

### 3. Editor properties (`DraggableElement.cs:249-265`)
- `IsReadOnly` false (default), `IsEnabled` true, `IsHitTestVisible` true (defaults).
- `AcceptsReturn = true`, `AcceptsTab` false, `TextWrapping = Wrap`.
- `InputMethod.IsInputMethodEnabled` not set (defaults to true for `TextBox`); Stage 2
  sets it explicitly.
- Text is **not bound**: it is copied in at start and written back to
  `ElementViewModel.Text` only on commit (`:289`). Stage 2 commits on every change.

### 4. Visibility of typed text
- Editor `Foreground` comes from the element's `ColorHex` (default `000000`, black),
  `CaretBrush` is black, `Background` transparent, `BorderThickness` 0. Local values,
  so the light/dark theme cannot override them. Text would be visible on the white
  slide.
- No zero size: the editor fills the element's grid.
- `FontFamily` is `"<font>, Nirmala UI"` (`ElementViewModel.FontFamilyValue`), valid.

### 5. Model refresh
- `ElementViewModel.Text` is an `[ObservableProperty]`; `OnTextChanged` writes
  `TextElement.Text`, and `PropertyChanged` triggers `DraggableElement.RefreshVisual`
  and `SlidePreview.QueueRender` (thumbnail, `Controls/SlidePreview.cs:89-91`).
- `Modified` sets `MainViewModel.IsDirty` (`MainWindow.xaml.cs:74`).

### 6. Other text inputs
- Notes pane: works (log above).
- Find and Replace dialog: separate window with ordinary `TextBox`es, unaffected.
- Title-bar search box: works via Alt+Q. In my run the maximised window's title bar
  sat above the top of the screen, so it could not be clicked there; not related to
  this bug.

**Conclusion:** the problem is isolated to the slide editor and is a hit-testing bug,
not a keyboard, focus-chain, theme or font bug.

## Resolution

Fixed in Stage 2 (`DraggableElement` root gets a transparent background; inline editor rebuilt) and
Stage 3 (font fallback chains). See the commit history and `TextEditingAndFontTests.cs` /
`UiSmokeTests.cs`.
