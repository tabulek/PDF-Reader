# PDF Reader - manual

## Installation

1. Run `PDF_Reader_Setup_1.2.1.exe`. No administrator password is needed. An older version is replaced automatically.
2. Choose a language. The app starts in that language, and you can change it at any time.
3. The installer has no paid digital signature, so Windows may show a blue “Windows protected your PC” screen. Choose **More info**, then **Run anyway**.
4. At the end, leave “Set as the default app” ticked. Windows Settings will open: choose PDF Reader for `.pdf` files there. Windows does not let apps do this themselves.

Requirements: Windows 10 (1809 or later) or Windows 11, 64-bit.

## Language

“⋯” menu in the top right corner > **Language: English** or **Język: polski**. The change takes effect at once. The commands in the Windows right-click menu stay in the language chosen during installation.

## Editing

Turn it on with the pencil on the toolbar or Ctrl+E:

| Tool | How it works |
|---|---|
| Select | Click text, an image or a drawing to select it. Drag to move, pull a corner to resize, press Delete to remove. Arrow keys move by 1 point, with Shift by 10. |
| Text | Click an empty spot and type (Enter = new line), or click existing text to correct it. Click elsewhere or press Ctrl+Enter to finish, Esc to cancel. |
| Highlight, Underline, Strikethrough | Drag across the text. On scans, Highlight draws a box. |
| Draw freehand, Rectangle, Line, Arrow | Drag on the page. Shift gives a square or 45° angles. |
| Cover | A white rectangle. **The content under it stays in the file** and can still be read. To really remove text, select it and press Delete. |
| Image | Inserts a PNG, JPG etc., for example a signature with a transparent background. Ctrl+V pastes an image or text from the clipboard. |

**Pages:** select thumbnails (Ctrl or Shift for several) and drag them to a new place. Rotating, deleting, blank pages, inserting pages from another PDF and saving selected pages to a new file are under “Pages…” and the right-click menu.

**Forms:** click a field and type, without turning editing on. Tab moves to the next text field.

**Saving:** the file changes only after Ctrl+S. “Save as” (Ctrl+Shift+S) creates a new file and leaves the original unchanged. A dot before the name on a tab means unsaved changes.

## Shortcuts

| Keys | Action |
|---|---|
| Ctrl+O | open |
| Ctrl+S, Ctrl+Shift+S | save, save as |
| Ctrl+E | turn editing on or off |
| Ctrl+Z, Ctrl+Y | undo, redo |
| Delete | delete the selected item, or the pages selected in the thumbnails |
| Ctrl+P | print |
| Ctrl+F, F3, Shift+F3 | search, next, previous |
| Ctrl+G | go to page |
| Ctrl + mouse wheel | zoom |
| Ctrl+1, Ctrl+2, Ctrl+0 | fit width, whole page, 100% |
| Ctrl+R | rotate the view only (does not change the file) |
| Ctrl+C, Ctrl+A | copy, select all |
| Ctrl+D | night mode |
| F5 | read aloud, pause |
| F4, F11 | side panel, full screen |
| Ctrl+Tab, Ctrl+W | next tab, close tab |

To print drawings at true scale, choose **Actual size 1:1** and turn off any scaling in the printer's own properties.

## Limits

- No OCR: scanned pages cannot be searched, read aloud or corrected as text.
- Text is corrected one piece at a time, usually a line. The rest of the paragraph does not reflow.
- If the file's font lacks a letter, the corrected text gets a similar Windows font.
- Some unusually built pages cannot be changed safely. The app refuses and leaves them as they were.
- Files over 300 MB or locked by the author cannot be edited.
- Changing a digitally signed document invalidates the signature (the app warns you). It does not create digital signatures.

## Uninstalling

Settings > Apps > Installed apps > PDF Reader > Uninstall.
