# Enigma.HardCopy Release Notes

## 1.8.0

A release about the desktop app's window. **It has a title bar of its own, with the theme, About and settings at hand, and a
section in the settings to arrange it all.** Backing up and recovering work as in 1.7.0, and the format is untouched: every
backup printed by 1.0 to 1.7 recovers, on the desktop and on the phone alike, for files of up to 256 MiB.

### The window

- **The title bar belongs to the app.** The icon and the title are on its left. On its right, three buttons:
  - **Theme** switches between light and dark, and the choice is kept.
  - **About** opens the About dialog.
  - **Settings** leads to the settings page, which also keeps its place at the foot of the navigation bar.
- **The page that is open stands out more** in the navigation bar, with an accent bar and a tint.
- **On Linux the window has slightly rounded corners**, where the desktop runs it on X11 or XWayland.

### Settings

- **A new section, *Shell*,** for what the window has around the page. Each choice applies at once and is kept:
  - the side the navigation bar is on, and whether its entries are small or large, with or without titles;
  - whether the icon, the title and each of the three buttons are shown;
  - on Linux, how round the corners are, from 0 to 16.

### Recovering a file

- **A long code typed or pasted by hand wraps and scrolls in its box.** Before, a code ran out of sight to the right, and a
  long paste was cut off together with the *Add codes* button.
- **A right click in that box offers cut, copy and paste.**

### Compatibility — the paper is unchanged

- **The backup format is the same EHC1 format.** A PDF printed by 1.8 recovers with 1.0 to 1.7, and the other way round.
- **The settings file gains a part named `shell`.** A file of 1.7.0 keeps its theme. 1.7.0 reads the new file too, but writes
  it without that part when a theme is chosen there.
- **The window opens 40 pixels higher than before**, and can be made no lower than 600 instead of 560: the title bar is now
  part of that height.
- **The MSI upgrades 1.4.0 to 1.7.0 in place.** `Enigma.HardCopy.1.8.0.msi` carries the same upgrade code.
- **HardCopy Recover, the Android app, is unchanged** but for its version. Its `versionCode` is now `10800`, and it installs as
  an update over a release-signed 1.7.0.

### For developers

- The main window is the `ShellWindow` of Enigma.Avalonia.Desktop. Its menu bar, status bar and right panel are not used.
- `CurrentSettings` holds the settings in use. Each part of the app changes its own value there, and the whole is written.
- **The suite grows** from 1,201 to 1,248 tests.

### Dependencies

- `Enigma.Avalonia.Desktop` 1.4.0 → 1.6.0. Every other package is as in 1.7.0.

No package in the solution has a known vulnerability, direct or transitive.

### Known limitations

- **The new window has been run on Linux only**, not yet on Windows.
- On X11 the window opens 40 pixels to the right of and below the centre of the screen.
- **Reading a printed page with a real phone has not been recorded yet**, as in 1.7.0. `docs/android.md` says how to test a
  phone.
- HardCopy Recover reports two codes that claim the same number, but cannot ask which one to keep. The desktop app can.
- A save that fails while replacing an existing file loses that file: the system empties it before the first byte is written.
- The desktop app does not end on a termination signal (`kill`), as in 1.7.0. Closing its window ends it.
- The MSI is a 32-bit Windows Installer package, so it installs under `Program Files (x86)` on 64-bit Windows. The
  application it installs is 64-bit.
- The MSI is not signed.

---

## 1.7.0

A release about one question: does a printed backup always read back? **Every code is now checked before it is printed, every
saved file after it is written, and scans and photographs are read that were not before.** The format is untouched: every
backup printed by 1.0 to 1.6 recovers, on the desktop and on the phone alike, for files of up to 256 MiB as in 1.6.0.

### Backing up a file

- **Every QR code is read back before the PDF is made.** If one does not read as what it should hold, no PDF is made and the
  page says which code it was.
- **A backup has at most 500 pages**, about 6 MB at the default density. A larger one is refused before the work starts, with
  the number of pages it would need. The whole PDF is made in memory, about 2 GB at this limit.
- The page estimate counts in a very long file name. At the *Small* density it could promise too few pages.

### Recovering a file

- **Scanned pages are read at any resolution.** At some resolutions even a perfect scan of a page missed codes, because the
  size of a code was measured slightly wrong.
- **Close-up photographs of a code are read more often**, in the desktop app.
- **A saved file is read back and compared** with what was to be written, in both apps, before it is called saved. That goes
  for the backup PDF too.
- **One image that cannot be read no longer ends an import.** It is named in the activity list, and the import goes on.

### HardCopy Recover (Android)

- **Zoom 2× and Light**, two switches under the camera preview, on a phone whose camera has them. The zoom makes a small code
  larger without going so close that the camera loses its focus.
- **A camera that stops during a scan is noticed.** The app says so, keeps the codes read so far, and can go on scanning.
- **Changing the font size or the language during a scan no longer stops the camera.**
- **Smaller and softer codes are read** from the camera than before.
- A code is read even if the preview cannot show its picture.

### Appearance

- **The navigation is a narrow rail of icons**, and the pages get the width. Hover over an icon to see its name.

### Compatibility — the paper is unchanged

- **The backup format is the same EHC1 format.** A PDF printed by 1.7 recovers with 1.0 to 1.6, and the other way round. The
  recovery instructions printed on page 1 are unchanged.
- **The limit of 500 pages is for printing only.** A thicker backup made by an earlier version still recovers.
- **The settings file is unchanged** (`settings.json`, the appearance choice).
- **The MSI upgrades 1.4.0 to 1.6.0 in place.** `Enigma.HardCopy.1.7.0.msi` carries the same upgrade code.
- **HardCopy Recover installs as an update** over a release-signed 1.6.0. Its `versionCode` is now `10700`.

### For developers

- **The PDF is now part of the tests:** it is turned into page pictures, as a printer and a scanner would, and the file is
  recovered from them. The decoder is also tested on pictures like a phone's camera and a scanner deliver.
- **Core reads QR codes with a detector of its own** (`SymbolReader`), built on ZXing's.
- The style classes both apps use are in `Enigma.HardCopy.UI`, and each helper logs under its own name.
- **The signed APK has one command per system**, `packaging/android/android-signed-apk.sh`, `.ps1` or `.bat`, in place of
  `scripts/publish-android.*`. It starts from a cleaned tree, asks for the password, and can sign with the debug key.
- **`packaging/windows/buildmsi.ps1` no longer deletes an Android signing key** kept in the working tree.
- **The suite grows** from 1,093 to 1,201 tests.
- The code review behind this release is `docs/review/2026-12-31-solution.md`, with one record per finding in `docs/done/`.

### Dependencies

Every package is at its latest version, the ones held back in 1.6.0 included:

- `Enigma.Avalonia.Desktop` 1.3.0 → 1.4.0; `Enigma.Icons`, `Enigma.Icons.Phosphor` and `Enigma.Icons.Avalonia` 1.0.0 → 1.1.1.
- The Avalonia set 12.1.4 → 12.2.2.
- `SkiaSharp` and `SkiaSharp.NativeAssets.Linux` 3.119.4 → 4.159.0, with `ZXing.Net.Bindings.SkiaSharp` 0.16.22 → 0.16.25.
  Avalonia 12.2.2 is itself built on SkiaSharp 3.119.4 and asks for that version or later, so running it on 4 is this
  project's own combination. The tests draw every page with it.
- CameraX: `Xamarin.AndroidX.Camera.Camera2` 1.6.1 → 1.7.0.1, `.Core` and `.Lifecycle` 1.6.1 → 1.7.0. It needs AndroidX
  Lifecycle 2.11, so three Lifecycle packages are now pinned to 2.11.1.
- `Microsoft.Extensions.*` 10.0.14 → 11.0.1. The apps still run on .NET 10.
- New, for the tests only and in neither app: `PDFtoImage` 6.1.0.

No package in the solution has a known vulnerability, direct or transitive.

### Known limitations

- **Reading a printed page with a real phone has not been recorded yet.** The phone app was tested on an emulator, and the
  reading of codes on computed pictures. `docs/android.md` says how to test a phone.
- HardCopy Recover reports two codes that claim the same number, but cannot ask which one to keep. The desktop app can.
- A save that fails while replacing an existing file loses that file: the system empties it before the first byte is written.
- The desktop app does not end on a termination signal (`kill`), as in 1.6.0. Closing its window ends it.
- The MSI is a 32-bit Windows Installer package, so it installs under `Program Files (x86)` on 64-bit Windows. The
  application it installs is 64-bit.
- The MSI is not signed.

---

## 1.6.0

A release about what happens when something goes wrong: a mistyped code, a save that fails, a camera that will not start.
**The format is untouched: every backup printed by 1.0 to 1.5 recovers, on the desktop and on the phone alike**, with one
exception for files above 256 MiB, see *Compatibility*.

### Recovering a file

- **A mistyped number no longer costs the recovery.** A code's own number and the total are not covered by its checksum.
  - When two different codes claim the same number, the desktop's recovery page asks which of the two to keep.
  - When codes disagree on the total, the one most codes agree on counts, on the desktop and on the phone.
- **Images dropped between the cards of the recovery page are accepted.** They were ignored there before.
- **An import of scans can be cancelled.** What was read until then stays.
- **The recorded file name is made a plain file name** before it is shown and suggested: no folders, no control characters.
- The missing codes are listed as ranges on the desktop too, and an image with many codes no longer slows the activity list.

### Backing up and saving

- **A save that fails or is cancelled leaves no truncated file behind**, in both apps.
- **Reading a large file can be cancelled.** The file chosen before stays chosen.
- **What went wrong is said in plain words:** access denied, disk full, file gone, or in use by another program. The system's
  own message is in the log.

### HardCopy Recover (Android)

- **A camera or a save dialog that fails no longer strands the app.** The error is shown, the codes read so far stay, and it
  can be tried again.
- **An unexpected error is shown instead of closing the app without a word**, wherever Android leaves that possible.
- A code that was refused is reported again after the camera was paused.

### Limits

What is too large to handle is now refused with a message, instead of running out of memory:

- a file to back up, a recovered file, or an image file of more than 256 MiB;
- an image of more than 150 megapixels;
- a backup of more than 99,999 data codes.

### Appearance

- **Hashes and codes use a fixed-pitch font on more systems.** On a Linux system without one of the fonts the app asked for,
  and on Android, they were drawn in a proportional one.
- All icons in the pages share one grid, so they no longer differ in size from each other.

### Compatibility — the paper is unchanged

- **The backup format is the same EHC1 format.** A PDF printed by 1.6 recovers with 1.0 to 1.5, and the other way round. The
  recovery instructions printed on page 1 are unchanged.
- **The exception:** a backup of a file above 256 MiB, which earlier versions could print if it compressed very well, is no
  longer read. Neither is one of more than 99,999 data codes. 1.5.0 still reads both.
- **The settings file is unchanged** (`settings.json`, the appearance choice).
- **The MSI upgrades 1.4.0 and 1.5.0 in place.** `Enigma.HardCopy.1.6.0.msi` carries the same upgrade code.
- **HardCopy Recover installs as an update** over a release-signed 1.5.0. Its `versionCode` is now `10600`.

### For developers

- **`src/Enigma.HardCopy.UI/`** is new: what the two apps' user interfaces had in two copies.
- **The console log tells what the app did**, one line each for the start, a backup written and a file rebuilt. These lines
  hold counts only.
- **Every view of both apps is drawn by a test**, which fails if a binding in it does not work.
- **The suite grows** from 886 to 1,093 tests.
- The code review behind this release is `docs/review/2026-12-26-solution.md`, with one record per finding in `docs/done/`.

### Dependencies

**Updated:** `QuestPDF` 2026.9.1 → 2026.9.2, `QRCoder` 1.8.1 → 1.10.0, and for the tests `xunit.v3` 4.0.2 → 4.0.4. The printed
codes and pages are the same as before, pixel for pixel.

**Deliberately held back:**

- The Avalonia set (`Avalonia`, `Avalonia.Android`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`,
  `Avalonia.Fonts.Inter`) stays at 12.1.4 (12.2.2 is out). `Enigma.Avalonia.Desktop` 1.3.0, the newest, is built
  on 12.1.4, and the set moves only with it.
- `SkiaSharp` / `SkiaSharp.NativeAssets.Linux` stay at 3.119.4 (4.159.0 is out), and with them
  `ZXing.Net.Bindings.SkiaSharp` at 0.16.22 (0.16.25 needs SkiaSharp 4). Avalonia is built on SkiaSharp
  3.119.4, and the app needs one Skia runtime.
- CameraX (`Xamarin.AndroidX.Camera.Camera2` / `.Core` / `.Lifecycle`) stays at 1.6.1 (1.7.0 is out). 1.7.0 needs
  AndroidX Lifecycle 2.11, while `Avalonia.Android` 12.1.4 still pins 2.10.
- `Microsoft.Extensions.*` stays at 10.0.14 (11.0.1 is out). The apps run on .NET 10, the long-term support version.

No package in the solution has a known vulnerability, direct or transitive.

### Known limitations

- HardCopy Recover reports two codes that claim the same number, but cannot ask which one to keep. The desktop app can.
- A save that fails while replacing an existing file loses that file: the system empties it before the first byte is written.
- The desktop app does not end on a termination signal (`kill`), as in 1.5.0. Closing its window ends it.
- The MSI is a 32-bit Windows Installer package, so it installs under `Program Files (x86)` on 64-bit Windows. The
  application it installs is 64-bit.
- The MSI is not signed.

---

## 1.5.0

A release about the icon: **it now fills its frame**, so it reads at the same size as the icons around it. **The
format is untouched: every backup printed by 1.0 to 1.4 recovers, on the desktop and on the phone alike.**

### A larger icon

- **The icon fills its frame.** It is the same tile-free QR code as 1.4, in the same soft blue with one green
  module. In 1.4 it sat in the middle of a wide transparent margin; now it spans nearly the whole square. The change
  shows everywhere the icon appears:
  - the taskbar and the title bar;
  - the About dialog;
  - the desktop and Start-menu shortcuts and the *Installed apps* entry the MSI creates;
  - the Linux launcher.
- **The small sizes are redrawn for the larger code.** The 16 to 32 px frames, which the title bar and the taskbar
  use, still come from a simplified drawing with heavier marks, now drawn edge to edge.
- **HardCopy Recover's launcher icon is unchanged.** Android masks every launcher icon into its own shape, and that
  mask would cut the corners off a drawing that filled the square.

### Compatibility — the paper is unchanged

- **The backup format is the same EHC1 format.** A PDF printed by 1.5 recovers with 1.0 to 1.4, and the other way
  round. The recovery instructions printed on page 1 are unchanged.
- **The settings file is unchanged** (`settings.json`, the appearance choice).
- **The MSI upgrades 1.4.0 in place.** `Enigma.HardCopy.1.5.0.msi` carries the same upgrade code as 1.4.0's, so it
  replaces the installed version instead of installing beside it.
- **HardCopy Recover has no visible change.** It is built and signed exactly as 1.4.0, so it installs as an update
  over a release-signed 1.4.0. Its `versionCode` is now `10500`.

### For developers

- **`packaging/windows/buildmsi.ps1` is unchanged.** It reads the version from `Directory.Build.props`, so it builds
  `artifacts/Enigma.HardCopy.1.5.0.msi` with no edit of its own. Two new tests keep it that way: the script takes
  its version from `Directory.Build.props`, and it contains no version number of its own.
- **The suite grows** from 884 to 886 tests.

### Dependencies

**Updated:** none. The packages that have newer versions all belong to sets that move together, and none of those
sets can move yet. Nothing has changed since 1.4.0.

**Deliberately held back:**

- The Avalonia set (`Avalonia`, `Avalonia.Android`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`,
  `Avalonia.Fonts.Inter`) stays at 12.1.4 (12.1.5 is out). `Enigma.Avalonia.Desktop` 1.3.0, the newest, is built
  on 12.1.4, and the set moves only with it.
- `SkiaSharp` / `SkiaSharp.NativeAssets.Linux` stay at 3.119.4 (4.154.0 is out), and with them
  `ZXing.Net.Bindings.SkiaSharp` at 0.16.22 (0.16.25 needs SkiaSharp 4). Avalonia 12.1.4 is built on SkiaSharp
  3.119.4, and the app needs one Skia runtime.
- CameraX (`Xamarin.AndroidX.Camera.Camera2` / `.Core` / `.Lifecycle`) stays at 1.6.1 (1.6.2 is out). 1.6.2 moves
  AndroidX Lifecycle to 2.11, while `Avalonia.Android` 12.1.4 still pins 2.10.

No package in the solution has a known vulnerability, direct or transitive.

### Known limitations

- The MSI is a 32-bit Windows Installer package, so it installs under `Program Files (x86)` on 64-bit Windows. The
  application it installs is 64-bit.
- The MSI is not signed.

---

## 1.4.0

A release about installing: **a Windows installer**, built in one command, and the icon redrawn **without its tile**,
the way the other Enigma apps now draw theirs. **The format is untouched: every backup printed by 1.0 to 1.3
recovers, on the desktop and on the phone alike.**

### A Windows installer

- **`packaging/windows/buildmsi.ps1`** (or `buildmsi.bat` from a `cmd` prompt) builds
  `artifacts/Enigma.HardCopy.1.4.0.msi` in one step. It cleans the repository with `git clean -dxf` (every file git
  does not track is deleted), publishes with `packaging/windows/publish.ps1`, then packages the result with
  Enigma.Msi, the tool every Enigma app's installer is built with. A copy of its worker is in
  `packaging/windows/Enigma.Msi.Worker/`.
- **The MSI installs *Enigma HardCopy*** for all users in `%ProgramFiles%\Enigma HardCopy`, with a shortcut on the
  desktop and one in the Start menu. It appears in *Installed apps* with the icon.
- **It upgrades in place from now on.** Every MSI of Enigma HardCopy carries the same upgrade code, so the next
  version's installer replaces this one instead of installing beside it.
- **The installed app needs the .NET 10 runtime**, which the MSI does not install. The release archives are
  unchanged: self-contained, with nothing to install.
- Building the MSI needs Windows, the .NET 10 SDK and the WiX CLI (`dotnet tool install --global wix`). The README's
  *Building the Windows installer* has the details.

### A new icon

- **The icon loses its dark rounded tile.** The same QR code, in the same soft blue with one green module, now sits
  on a transparent background, so the taskbar, the title bar, the About dialog and the Linux launcher show it on
  their own background.
- **HardCopy Recover's launcher icon is unchanged.** Android masks every launcher icon into its own shape, and the
  tile's colour fills that shape.

### Compatibility — the paper is unchanged

- **The backup format is the same EHC1 format.** A PDF printed by 1.4 recovers with 1.0 to 1.3, and the other way
  round; the recovery instructions printed on page 1 are unchanged.
- **The settings file is unchanged** (`settings.json`, the appearance choice).
- **HardCopy Recover has no visible change.** It is built and signed exactly as 1.3.0, so it installs as an update
  over a release-signed 1.3.0; its `versionCode` is now `10400`.

### For developers

- **New in `packaging/windows/`:** `buildmsi.ps1`, `buildmsi.bat` and the vendored Enigma.Msi 1.7.0 worker (its
  README gives its source, its licences and how to refresh it).
- **The suite grows** from 875 to 884 tests. They pin the installer's upgrade code, its product name and the
  executable its shortcuts start, and they require every copy of the icon to be the `.ico`'s own frame, byte for
  byte.

### Dependencies

**Updated:** none. The packages that have newer versions all belong to sets that move together, and none of those
sets can move yet.

**Deliberately held back:**

- The Avalonia set (`Avalonia`, `Avalonia.Android`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`,
  `Avalonia.Fonts.Inter`) stays at 12.1.4 (12.1.5 is out): `Enigma.Avalonia.Desktop` 1.3.0, the newest, is built
  on 12.1.4, and the set moves only with it.
- `SkiaSharp` / `SkiaSharp.NativeAssets.Linux` stay at 3.119.4 (4.154.0 is out), and with them
  `ZXing.Net.Bindings.SkiaSharp` at 0.16.22 (0.16.25 needs SkiaSharp 4). Avalonia 12.1.4 is built on SkiaSharp
  3.119.4, and the app needs one Skia runtime.
- CameraX (`Xamarin.AndroidX.Camera.Camera2` / `.Core` / `.Lifecycle`) stays at 1.6.1 (1.6.2 is out): 1.6.2 moves
  AndroidX Lifecycle to 2.11, while `Avalonia.Android` 12.1.4 still pins 2.10.

No package in the solution has a known vulnerability, direct or transitive.

### Known limitations

- The MSI is a 32-bit Windows Installer package, so it installs under `Program Files (x86)` on 64-bit Windows. The
  application it installs is 64-bit.
- The MSI is not signed.

---

## 1.3.0

A release that brings the desktop app in line with the other Enigma apps — the same About dialog, the same safety
net for unexpected failures, the same packaging — under a new icon, with every dependency on its latest coherent
version. **The format is untouched: every backup printed by 1.0, 1.1 or 1.2 recovers, on the desktop and on the
phone alike.**

### About Enigma HardCopy

- **A new About row on the Settings page** names the running version. Its *About Enigma HardCopy* button opens the
  About dialog every Enigma app shares: the icon, the name, the version, the build's short commit — selectable, to
  paste into a bug report, and absent for a build made outside the repository — and the copyright.

### When something unexpected fails

- **A safety net catches what nothing else handles** — an exception from a button, from work running in the
  background, or from work nobody waits for.
- **It says so in a *Something went wrong* dialog**, and the application keeps running. The dialog gives the error,
  counts any that followed it ("2 more errors occurred."), and keeps the details — type, message and stack, nothing
  else — collapsed, with *Copy details* for a bug report.
- **It never covers a question on screen**: it waits for the question to be answered. A burst of failures opens one
  dialog, and the same failure is not shown again for a minute after its dialog was closed.
- **Every such error is logged** in full. The failures the application already knows about — a file it cannot read
  or write, a code it rejects — are reported where they happen, exactly as before.

### A new icon

- **The new Enigma.HardCopy icon** — a QR code in soft blue with one green module, on a dark rounded tile — replaces
  the old one in the desktop app (window, taskbar, executable) and on the phone's launcher. The Android icon also
  has a themed (monochrome) layer for launchers that tint icons.
- **`app.ico` now sits beside the executable** in every build and publish folder, release archives included, for
  shortcuts and installers to point at.

### Installing and publishing

- **A Linux installer.** `packaging/linux/install.sh` installs the app for the current user into the XDG
  directories, with a launcher entry, the icon in eight sizes and an `enigma-hardcopy` command — no root, nothing
  outside your home. It builds from the repository (bundling the .NET runtime, or `--framework-dependent`) or
  installs an already-published folder (`--from`). `packaging/linux/uninstall.sh` removes exactly that and never
  touches your settings.
- **One-command publish scripts.** `packaging/windows/publish.ps1`, `packaging/windows/publish.bat` and
  `packaging/linux/publish.sh` publish the desktop app Release, ReadyToRun, for win-x64 or linux-x64, from any
  directory. The release archives are still produced by `scripts/publish.ps1` / `scripts/publish.sh`, unchanged.

### Compatibility — the paper is unchanged

- **The backup format is the same EHC1 format.** A PDF printed by 1.3 recovers with 1.0, 1.1 and 1.2, and the other
  way round; the recovery instructions printed on page 1 are unchanged.
- **The settings file is unchanged** (`settings.json`, the appearance choice).
- **HardCopy Recover's only visible change is its icon.** It is built and signed exactly as 1.2.0
  (`scripts/publish-android.*`, the project's release key), so it installs as an update over a release-signed 1.2.0;
  its `versionCode` is now `10300`.

### For developers

- **The tests run on xunit.v3 4** (Microsoft Testing Platform v2), and coverage comes from
  `Microsoft.Testing.Extensions.CodeCoverage`: `dotnet test --solution Enigma.HardCopy.slnx --coverage`.
  `coverlet.collector` is gone.
- **New `packaging/` folder:** the icon's SVG masters, the publish scripts and the Linux installer.
- **The suite grows** from 796 to 875 tests.

### Dependencies

**Updated:**

- The Avalonia set (`Avalonia`, `Avalonia.Android`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`,
  `Avalonia.Fonts.Inter`) 12.1.1 → 12.1.4, with `Enigma.Avalonia.Desktop` 1.0.0 → 1.3.0
- `QuestPDF` 2026.7.2 → 2026.9.1 — the PDF composer uses the renamed glyph setting; a printed backup is laid out
  exactly as before
- `Microsoft.Extensions.Hosting`, `.Logging.Console`, `.Logging.Debug` 10.0.13 → 10.0.14
- `xunit.v3` 3.2.2 → 4.0.2 (tests only)
- `coverlet.collector` 10.1.0 → replaced by `Microsoft.Testing.Extensions.CodeCoverage` 18.12.0 (tests only)

**Deliberately held back:**

- `SkiaSharp` / `SkiaSharp.NativeAssets.Linux` stay at 3.119.4 (4.154.0 is out), and with them
  `ZXing.Net.Bindings.SkiaSharp` at 0.16.22 (0.16.25 needs SkiaSharp 4). Avalonia 12.1.4, the newest, is built on
  SkiaSharp 3.119.4, and the app needs one Skia runtime.
- CameraX (`Xamarin.AndroidX.Camera.Camera2` / `.Core` / `.Lifecycle`) stays at 1.6.1 (1.6.2 is out): 1.6.2 moves
  AndroidX Lifecycle to 2.11, while `Avalonia.Android` 12.1.4 still pins 2.10.

No package in the solution has a known vulnerability, direct or transitive.

### Known limitations

- The About dialog and the safety net are the desktop app's; HardCopy Recover has neither yet.
- The Linux installer installs for the current user only; there is no distribution package (`.deb`, `.rpm`,
  Flatpak, AppImage).

---

## 1.2.0

The first release with **HardCopy Recover**, an Android app that recovers a backup with the phone's camera —
and that can also check a freshly printed backup before it is filed away. **The format is untouched: every
backup printed by 1.0 or 1.1 recovers, on the phone and on the desktop alike.** The desktop app works exactly
as it did in 1.1.0.

### HardCopy Recover for Android

- **Recover with the camera.** Point the phone at the printed pages: every code in view is read, in any order,
  a code held in view is read once, and a tick in your hand confirms each new one.
- **Codes from another backup are refused**, with a warning naming both backup IDs. Damaged codes and QR codes
  that are not Enigma.HardCopy codes are refused too, each with a different tick.
- **Progress as on the desktop:** *N of T data codes*, whether the metadata code is in, a bar that counts it,
  the indexes still missing as ranges, and the file name, size and expected SHA-256 once known. The camera
  stops by itself when the last code arrives.
- **Save anywhere Android can.** *Save the recovered file* opens Android's own save dialog — the phone's
  storage, Google Drive, or any other document provider. The file is reported as recovered only when its
  SHA-256 matches. On a mismatch nothing is written, and *Save anyway* asks first, naming both hashes.
- **Check a printed backup.** A second way in: scan a printout exactly as for a recovery. Once every code is in,
  the app rebuilds the file in memory, compares it with the recorded SHA-256 and shows *Check passed* or *Check
  failed*. Then it lets the bytes go: nothing is saved. A code that will not scan keeps the check from
  finishing, and the missing list names it.
- **Nothing stays on the phone.**
  - The codes and the rebuilt file live in memory only, until a new session or the app is closed.
  - There are no settings, no log and no cache, and the app opts out of Android's app-data backup.
  - Screenshots and screen recordings of the app are blocked.
  - Its only permission is the camera; it has no network access.
- **It looks like the desktop app** — the same theme, light or dark as the phone is set.

### Installing it

- **Android 7.0 or later, 64-bit.** The APK carries `arm64-v8a` for phones and `x86_64` for emulators and
  Chromebooks.
- **It is not in any store.** Download `Enigma.HardCopy.Recover-1.2.0.apk` from the release, open it on the
  phone, and allow installing apps from that source — or `adb install` it.
- **It is signed with the project's release key.** The release page gives the signing certificate's SHA-256
  digest, which `apksigner verify --print-certs` shows for the downloaded file. Later releases are signed with
  the same key and install over this one as updates.
- **A phone with a build made from source before this release must uninstall it first.** That build carries a
  different signature, and Android refuses the update (`INSTALL_FAILED_UPDATE_INCOMPATIBLE`). Nothing is lost:
  the app stores nothing.

### Compatibility — the paper is unchanged

- The `EHC1` code grammar, the metadata grammar, the recovery instructions printed on page 1, the A4 layout and
  the SHA-256 verification are exactly those of 1.0 and 1.1.
- **A backup printed by any of 1.0, 1.1 and 1.2 recovers in all three**, and on the phone.
- The desktop app's source is untouched since 1.1.0; it moves to 1.2.0 so that every artifact of the release
  carries one number, and with the dependency patches below.
- `Enigma.HardCopy.Core` gains one public method, nothing else:
  `ImageDecoder.ReadCodes(byte[] luminance, int width, int height, int rowStride)`. It reads every QR code in
  an 8-bit luminance frame, such as a camera's Y plane.

### For developers

- **Three new projects:**
  - `src/Enigma.HardCopy.Recover` (net10.0) — the app's UI, ViewModels and seams, tested on the desktop;
  - `src/Enigma.HardCopy.Recover.Android` (net10.0-android) — the Android head;
  - `tests/Enigma.HardCopy.Recover.UnitTests`.
- **A full solution build now needs** the .NET `android` workload, an Android SDK and a JDK.
- **The release APK is built by** `scripts/publish-android.sh` or `scripts/publish-android.ps1`.
  - They sign it with the release key, read from environment variables, and refuse to build without it.
  - The APK's `versionCode` derives from `<Version>` (major × 10000 + minor × 100 + patch — `10200` here).
  - `docs/android.md` covers the key, the variables and the checks.
- **The suite grows** from 682 to 796 tests.

### Dependencies

**New, Android app only:**

| Package | Version | What it is |
|---|---|---|
| `Avalonia.Android` | 12.1.1 | Avalonia's Android platform, in the same coupled set as the rest of Avalonia (MIT) |
| `Xamarin.AndroidX.Camera.Camera2` / `.Core` / `.Lifecycle` | 1.6.1 | AndroidX CameraX — frames only, decoded in-process by ZXing; no barcode SDK and no Play Services (MIT bindings over Apache-2.0) |

**Updated:**

- `QRCoder` 1.8.0 → 1.8.1
- `Microsoft.Extensions.Hosting`, `.Logging.Console`, `.Logging.Debug` 10.0.10 → 10.0.13
- `coverlet.collector` 10.0.1 → 10.1.0 (tests only)

**Deliberately held back:**

- `QuestPDF` stays at 2026.7.2 (2026.9.1 is out). 2026.9 renames a setting the PDF composer relies on, and the
  engine that lays out the paper gets its own release and its own look at the printed PDF.
- `ZXing.Net.Bindings.SkiaSharp` stays at 0.16.22. 0.16.24 needs SkiaSharp 4, which is coupled to Avalonia.
- The Avalonia set stays at 12.1.1 (12.1.4 is out). It moves as a unit, with `Enigma.Avalonia.Desktop`
  (1.0.0; 1.2.0 is out), SkiaSharp (3.119.4; 4.153.1 is out) and CameraX (1.6.1; 1.6.2 moves AndroidX
  Lifecycle past what `Avalonia.Android` 12.1.1 pins).
- `xunit.v3` stays at 3.2.2. 4.0.2 is a migration, not a bump.

No package in the solution has a known vulnerability, direct or transitive.

### What the APK weighs and what it ships

- **The APK is 42.2 MB** (42,231,208 bytes) for both ABIs.
- **License audit.** Its runtime dependency graph holds 135 packages, all redistributable:
  - MIT — Avalonia, Microsoft.Extensions, QRCoder, the house `Enigma.*` packages and others;
  - Apache-2.0 — ZXing.Net and Google's AndroidX/CameraX libraries;
  - one BSD-3-Clause component, inside CameraX Core;
  - QuestPDF's managed assembly, under the Community license the desktop app has used since 1.0. The phone never
    composes a PDF, so it is dead weight; its native libraries are already excluded, and dropping the assembly
    too is a known follow-up.

### Known limitations

- The phone reads codes with the camera only. A code cannot be typed in and photos cannot be imported — the
  desktop app does both.
- Very dense codes (the *Large* density) need the phone closer; a backup printed at *Small* density reads most
  easily.
- English only; portrait only; sideloaded, not in a store.

---

## 1.1.0

A redrawn application on the same format. **Every backup printed by 1.0 still recovers, byte for byte** —
nothing about the paper, the codes or the PDF changed. What changed is the program you feed them into.

### The application is now built on Enigma.Avalonia.Desktop

The user interface is rebuilt on the house control library and its Fluent theme, so this application and the
rest of the family look and behave alike, and so the app inherits the library's controls and services instead
of maintaining private equivalents of them.

- **A navigation rail instead of tabs.** *Backup* and *Recover* sit on a vertical rail down the left edge,
  each with an icon; *Settings* sits in the rail's footer. Leaving a page and coming back does not disturb it:
  a chosen file, a half-fed recovery session and typed-in text are all still there.
- **A new Settings page**, reached from the rail's footer.
- **An appearance preference — *Follow the system* / *Light* / *Dark*.** It applies the moment it is chosen,
  repainting the whole window, and it is remembered between runs. The default is to follow the operating
  system, which is what every 1.0 build did. The barcode density is deliberately *not* remembered: it stays a
  per-session choice, so every backup starts from the density the page layout is tuned for.
- **Long operations now run behind a progress overlay** carrying the operation's name and its live stage text
  — generating a backup, importing scanned pages, rebuilding a file and saving one alike. Generating a backup
  can still be cancelled from the card; the other three have no cancel button, because they never had
  cancellation to offer.
- **Outcomes are announced in an information bar** at the top of the window, at the severity that fits.
  The detail stays on the page that owns it: the recovery activity log, the list of still-missing indexes,
  the large-input warning and the metadata-missing warning are all exactly where they were.
- **Two in-window confirmations.**
  - *Save bytes that failed their check?* — asked before writing a recovered file whose SHA-256 does not
    match the one the backup recorded. It shows both hashes and requires **Save unverified**. In 1.0 this
    irreversible action was guarded only by a button standing next to a warning.
  - *Discard this recovery?* — asked when starting over on a session that already holds codes.

  Neither dialog carries any code text: hashes and prose only.

### Compatibility — the paper is unchanged

This release touches no part of the format. Specifically, all of the following are byte-for-byte identical
to 1.0:

- the `EHC1:<BID>:<IDX>/<TOT>:<CRC>:<PAYLOAD>` code grammar and its Base32 payload encoding;
- the metadata code's key/value grammar and its two escapes;
- the recovery instructions printed on page 1 of every backup, which therefore remain true;
- the A4 page layout, the page furniture and the QR rendering;
- the SHA-256 verification at both ends.

**A backup printed by 1.0 recovers in 1.1.0, and a backup printed by 1.1.0 recovers in 1.0.** No re-printing
is required or useful. `Enigma.HardCopy.Core` — the encoder, the PDF composer and the recovery pipeline — is
unchanged in this release.

### Settings file

The appearance preference is stored in a small JSON file, written only when a choice is made:

| Platform | Path |
|---|---|
| Windows | `%APPDATA%\Enigma.HardCopy\settings.json` |
| Linux | `~/.config/Enigma.HardCopy/settings.json` |

It is purely additive — **its absence is normal** and is what a first run looks like. A file that is missing,
unreadable, malformed, naming an appearance this version does not have, or written by a later version all
resolve to the same thing: the defaults, a line in the log, and an application that opens. Nothing in this
file can prevent the application from starting, and deleting it returns the application to following the
operating system.

### New dependencies, and what they cost

| Package | Version | What it is |
|---|---|---|
| `Enigma.Avalonia.Desktop` | 1.0.0 | the control library: theme, navigation rail, dialogs, overlay, information bar, settings cards, editors |
| `Enigma.Icons` | 1.0.0 | icon core |
| `Enigma.Icons.Phosphor` | 1.0.0 | the Phosphor glyph set ([Phosphor Icons](https://phosphoricons.com), MIT) |
| `Enigma.Icons.Avalonia` | 1.0.0 | the Avalonia `Icon` control and its XAML markup extensions |

They bring `Enigma.Core` and `BouncyCastle.Cryptography` in transitively. Nothing in this application calls
either — they back the control library's binary editors — and there is no way to opt out short of not
referencing the library.

**The artifacts grow by about 9 MB per platform, roughly 7 %:** the linux-x64 stage measures 129 MB unpacked
against 1.0.0's 120 MB, and 55 MB zipped against 52 MB. That is Phosphor's glyph data (~3.9 MB), BouncyCastle
(~4.7 MB) and the library plus the two icon assemblies (~0.3 MB).

The Avalonia set does **not** move in this release: the control library pins Avalonia 12.1.1, the Fluent theme
12.1.1 and CommunityToolkit.Mvvm 8.4.2 — exactly the versions 1.0.0 already carried. No package in the
solution has a known vulnerability, direct or transitive.

### Unchanged

Everything the application is *for* works as it did: hashing and estimating before generating, cancelling a
long backup, mixing scanned images with hand-typed codes in one session, rejecting duplicates and codes from a
foreign backup, catching damaged chunks by CRC and naming the indexes to re-scan, and refusing to write a file
whose hash does not match. One file per backup, no encryption, A4 only, English only.

---

## 1.0.0

The first release of **Enigma.HardCopy** — a desktop application that backs up a small critical file to
paper as a PDF of QR codes, and recovers it later from scans or from typed-in code text, with SHA-256
verification at both ends. The format is deliberately self-describing: every backup prints a complete
account of its own encoding, so the file can be rebuilt with a Base32 decoder, a CRC-32 routine and
`gunzip` if this program is ever unavailable.

### Feature overview

- **Backup** — any file becomes a printable A4 PDF: gzip applied only when it actually helps, chunked
  at a chosen density (512 / 1024 / 1536 bytes per code), each chunk carrying its own CRC-32, plus a
  metadata code holding the file name, size, SHA-256, compression flag and date. Page furniture on
  every sheet (file name, hash, date, backup ID, page *n* of *m*) and an index caption under every
  symbol. Page and code estimates before you commit, with a warning on large inputs.
- **Recovery** — scanned images and hand-typed codes feed one session, in any order, mixed freely.
  Every QR code on a page is read at once; duplicates are ignored, chunks from a different backup are
  rejected by backup ID, damaged ones are caught by CRC and reported with the index to re-scan. Live
  progress names exactly which indexes are still missing.
- **Verification** — a recovery is only reported as successful when the rebuilt file's SHA-256 matches
  the one recorded at backup time. On a mismatch nothing is written: both hashes are shown and an
  explicit *Save anyway* is required.
- **Self-describing paper** — page 1 of every backup prints the full format specification, including
  the metadata grammar and its escapes.
- **Cross-cutting** — long operations run in the background and can be cancelled; every user-facing
  string is read from a `.resx`.

### Compatibility

- Targets **net10.0**.
- Ships self-contained for **win-x64** and **linux-x64** — no .NET installation is needed on the
  machine that runs an artifact.
- Built on **Avalonia 12.1.1**, **QuestPDF 2026.7.2**, **QRCoder 1.8.0**, **ZXing.Net 0.16.11** and
  **SkiaSharp 3.119.4**.

### Known limitations

- One file per backup; no encryption in version 1 (the format reserves the flag and refuses any backup
  that sets it).
- A4 output only, English UI only.
- Roughly 12 KB per printed sheet at the default density — intended for the few kilobytes that unlock
  everything else.
