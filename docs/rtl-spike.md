# AntdUI RTL spike (slice 0)

> Historical findings. The experimental RTL form and debug switches were removed in #15. The [redesign](ui-redesign-spec.md) supersedes the provisional control choices. See [redesign checks](rtl-smoke-results.md#redesign--shell-15) for the current shell.

Status: first pass. Only what was seen in screenshots is recorded; nothing here was tested by a human typing or clicking. Every decision below is **provisional** until the human checks at the end are done. The screenshots were not committed, so these observations cannot be re-checked from the repository; re-run `RepairDesk.Presentation.exe --spike` (Debug build) to reproduce them.

Update 2026-12-12: the project owner reported the manual RTL checks (Arabic typing, caret, DPI, real login flow) as good. Provisional decisions above are confirmed on that blanket report; no per-item notes were given.

## Method

- AntdUI 2.4.24 on .NET 10 WinForms, Windows 11, 100% display scaling, Debug build.
- `RtlSpikeForm` (DEBUG only; reachable from `MainForm` via a bottom button in the navigation panel, or `RepairDesk.Presentation.exe --spike`) hosts each AntdUI control next to its native WinForms equivalent. The form and every control have `RightToLeft = Yes`; the form has `RightToLeftLayout = true`. Sample text is Arabic and mixed Arabic/Latin (`R-000123`, `SN-9F2K-001`, `HP LaserJet 1020 - SN: ABC-12345`).
- The app was launched by script, its window was captured with `System.Drawing` `CopyFromScreen`, and the capture was viewed. Dropdowns and the modal were opened programmatically (`ExpandDrop`, `Modal.open`), not by mouse.
- Screenshots are not committed (they were taken in a scratch folder).

## Results per control

| Control | Observed (screenshot) | Decision |
|---|---|---|
| Input | Arabic text is right-aligned. A mixed string set from code (`طابعة HP LaserJet 1020 - SN: ABC-12345`) was drawn with the Latin part character-reversed: `54321-CBA :NS - 0201 teJresaL PH طابعة`. Text injected with SendKeys (`Ahmed 123 SKU-88`) also appeared reversed (`88-UKS 321 demhA`); the Arabic part of that injection did not arrive, so that attempt says nothing about Arabic typing. The native `TextBox` drew the same mixed string correctly. | **Native `TextBox`** (mixed Arabic/Latin identifiers are core to the app). |
| Select | Closed: Arabic placeholder right-aligned, arrow at the right edge. Opened: Arabic and mixed items shown, item text left-aligned inside the list. The native `ComboBox` was only seen closed and empty (arrow on the left). | **Native `ComboBox`** (provisional): the AntdUI list was not right-aligned in the capture. Whether it also mangles mixed text when typing or selecting was not tested. Revisit after a human test. |
| DatePicker | Closed: a date of 2026-12-12 was shown as `21-21-6202` (digits reversed). Popup: left-to-right calendar, English month `Dec 2026`, Mon-Sun headers, and a Chinese "today" button (`今天`). Native `DateTimePicker` shows English `Saturday , December 12, 2026` (the process culture is English); its dropdown was not opened. | **Native `DateTimePicker`**. Arabic culture and date format to be decided when the first date field is built. |
| Checkbox | Box on the right, Arabic text plus `R-000123` in correct visual order, same as the native `CheckBox`. Toggling was not exercised. | **AntdUI `Checkbox` acceptable** on appearance; no checkbox is used yet. |
| Button | Primary AntdUI button renders Arabic text centered, no visible problem. The native button also renders correctly. Click, hover and the `Loading` state were not observed. | **AntdUI `Button`, provisional** (used by the setup, login, startup and logout buttons). Reflection shows `AntdUI.Button` implements `IButtonControl`, so `AcceptButton = submitButton` is valid; Enter-to-submit itself was not exercised. |
| Table | Column order is right-to-left (first column rightmost) for both AntdUI `Table` and native `DataGridView`. AntdUI cells show Arabic, `R-000123` and `SN-9F2K-001` correctly. Cell alignment is mixed (some Arabic cells are not flush right) and the horizontal scroll bar overlapped the last row in the 170 px host. The native grid truncated header text at the chosen widths. Scrolling, selection and resizing were not exercised. | **AntdUI `Table` provisional** for read-only lists; **native `DataGridView` is the fallback** if the human checks below fail. |
| Menu | Items are drawn left-aligned inside the right-to-left control, so the menu does not follow RTL. The native `ListBox` right-aligns its items. | **Native owner-drawn `ListBox`** for the right-side navigation. In the shell it was observed on the right edge with right-aligned Arabic text and a selection highlight. |
| Message (toast) | Triggered from code twice; no toast was visible in either capture. | **Not observed.** Use inline error labels; do not rely on it. |
| Modal | `Modal.open(form, title, content)` showed an Arabic title and message. The text block is left-aligned (not RTL) and the default buttons are labeled in Chinese (`取消`, `确定`). | **Native `MessageBox`** with `RtlReading | RightAlign` when a dialog is needed. |

Layout facts seen in the shell and spike:

- With `RightToLeftLayout = true` the whole window is mirrored: the title-bar buttons are on the left, `TableLayoutPanel` columns run right to left, and a panel docked `Left` appears on the right-hand side.
- The startup error state, setup form, login form and main shell (right-side navigation, "قريباً" empty state) appeared right-aligned in screenshots; input, caret, tab order and Enter were not exercised. The startup error state was seen for a missing connection string and for an unreachable database.

## NOT verified, needs a human on Windows

- Arabic keyboard input: typing Arabic, mixed Arabic/Latin typing and paste, in AntdUI and native inputs (the automated attempt delivered no Arabic characters).
- Cursor movement, selection and caret placement in mixed-direction text.
- DPI 125% and 150% (only 100% was seen).
- Dropdown and date-picker interaction by mouse and keyboard; native `ComboBox` and `DateTimePicker` popups.
- AntdUI `Table`: scrolling, selection, column resizing, sorting; native `DataGridView` equivalents.
- Button click, hover and `Loading` visuals; Enter-to-submit via `AcceptButton` on the setup and login forms; whether setting `ControlBox = false` while a request is in flight (done to stop the user closing mid-request) flickers or recreates the window badly; Checkbox toggling; Message toast appearance; native `MessageBox` with RTL flags.
- Tab order and Enter-to-submit on the setup and login forms.
- Visual Studio designer: that each form (`StartupForm`, `FirstRunSetupForm`, `LoginForm`, `MainForm`, `ComingSoonPage`) opens. The designer files are hand-written and the forms build, but they were never opened in the designer.
- Window resize behavior of the shell; high-contrast and dark mode.
- The login-then-main-shell path with real credentials (the shell was only seen through a debug preview; the real flow was seen reaching the setup form and the login form).
