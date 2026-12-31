# Building and running HardCopy Recover (Android)

This guide gets the Android recovery app from the repository onto an Android screen: an emulator, your own phone
over USB, or a standalone APK — and builds the signed APK a release ships. What the app does is described in the
README's [Recovering on Android](../README.md#recovering-on-android).

All commands run from the repository root, in PowerShell or Git Bash. The paths are the ones of the development
machine (an Android SDK installed by Visual Studio); [section 7](#7-what-was-verified) lists what was actually run.

## 1. Prerequisites

| What | Version | Check |
|---|---|---|
| .NET SDK | 10.0 (`global.json` rolls forward within 10.0) | `dotnet --version` |
| `android` workload | matching the SDK (36.x) | `dotnet workload list` |
| Android SDK | platform API 36, build-tools, platform-tools | comes with Visual Studio's *.NET MAUI* workload or Android Studio |
| JDK | 17 or later | comes with the same |

Install the workload once with `dotnet workload install android`. The whole solution needs it — `dotnet build
Enigma.HardCopy.slnx` builds the Android head too.

## 2. Build

```
dotnet build src/Enigma.HardCopy.Recover.Android -f net10.0-android
```

The app's own logic lives in `src/Enigma.HardCopy.Recover` and is tested on the desktop:
`dotnet test --solution Enigma.HardCopy.slnx` runs its suite with everything else, no device needed.

## 3. Run on an emulator

Create an x86_64 virtual device with **API 36** and a *Google APIs* image (Visual Studio: *Tools → Android → Android
Device Manager*; Android Studio: *Device Manager*). Set its **back camera to "Emulated"** or "VirtualScene" so the
app has a camera to open.

Start it. If the emulator reports *Cannot find AVD system path*, point it at the SDK that holds the system image —
with Visual Studio's SDK that is:

```powershell
$env:ANDROID_SDK_ROOT = "C:\Program Files (x86)\Android\android-sdk"
& "$env:LOCALAPPDATA\Android\Sdk\emulator\emulator.exe" -avd Pixel6_API36
```

Then build, install and keep the debugger-friendly Debug build in sync with:

```
dotnet build src/Enigma.HardCopy.Recover.Android -t:Install -f net10.0-android
```

and open **HardCopy Recover** from the emulator's launcher. Its simulated camera shows no printed code; it proves the
app starts, asks for the camera and shows the preview. Started with `-camera-back imagefile:<picture.png>`, the emulator
shows the camera a picture instead, and the app reads the codes on it. That tests everything but the lens and the paper.

## 4. Install on your phone

### Over USB (development)

1. On the phone: *Settings → About phone*, tap *Build number* seven times; then *Settings → System → Developer
   options → USB debugging* on.
2. Connect it, accept the debugging prompt, and check it is listed: `adb devices` (adb is in the SDK's
   `platform-tools` folder).
3. Run the same `-t:Install` command as above. With both an emulator and a phone connected, add
   `-p:AdbTarget=-d` to pick the phone.

### As a standalone APK (for testing)

```
dotnet publish src/Enigma.HardCopy.Recover.Android -c Release -f net10.0-android -p:AndroidPackageFormat=apk
```

The APK is `src/Enigma.HardCopy.Recover.Android/bin/Release/net10.0-android/publish/io.github.enigmalibs.hardcopy.recover-Signed.apk`
(about 38 MB, for 64-bit ARM phones and x86_64 emulators). Install it with
`adb install <path-to-apk>`, or copy it to the phone and open it there — Android asks you to allow installing apps
from that source.

It is signed with the .NET SDK's local debug key: fine for your own phones, **not for publishing** — a release APK
is built as described in the next section. `packaging/android/android-signed-apk.sh --debug-key` makes the same APK from
a cleaned tree, as `artifacts/Enigma.HardCopy.Recover-<version>-debug-key.apk`.

## 5. Release APK

A released APK ends up on phones that will later be offered the next release, and Android accepts an update only
when it is signed with the same key as the app already installed. So every release is signed with one **release
key**, created once and kept by the maintainer — never with the debug key above, which differs from machine to
machine.

### Create the release key — once

```
keytool -genkeypair -v -keystore hardcopy-recover.keystore -storetype PKCS12 -alias hardcopy-recover -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=HardCopy Recover, O=EnigmaLibs"
```

`keytool` comes with the JDK. It asks for a password, which PKCS12 uses for the key as well. The key is valid for
10,000 days, beyond the 25 years Android recommends.

- **Keep the file outside the repository**, in `~/keystores/`, where the scripts look for it — `*.keystore` and `*.jks` are ignored, as a safety net only.
- **Back up the file and its password** somewhere as safe as the paper backups this app recovers. Lose them and no
  later release can update the installed app: every user has to uninstall and reinstall. Leak them and someone
  else can sign an "update".

### Build it

One command cleans the working tree, asks for the keystore's password without showing it, and writes the signed APK to
`artifacts/Enigma.HardCopy.Recover-<version>.apk`:

```bash
packaging/android/android-signed-apk.sh
```

```powershell
.\packaging\android\android-signed-apk.ps1
```

From a `cmd` prompt, `packaging\android\android-signed-apk.bat` runs the PowerShell script past the execution policy and
passes its arguments on. The scripts take the key from `~/keystores/hardcopy-recover.keystore`, unless these environment
variables say otherwise:

| Variable | Value | When it is not set |
|---|---|---|
| `HARDCOPY_ANDROID_KEYSTORE` | the keystore file | `~/keystores/hardcopy-recover.keystore` |
| `HARDCOPY_ANDROID_KEYSTORE_PASSWORD` | its password | the script asks for it |
| `HARDCOPY_ANDROID_KEY_ALIAS` | the key's alias | `hardcopy-recover` |

Without the keystore, they stop before they delete or build anything; they never fall back to the debug key. The password
reaches the build as an `env:` reference, so it appears neither on the command line nor in the build log.

The cleaning is `git clean -dxf`: a signing that fails leaves an unsigned `-Signed.apk` behind, which the next build would
take as up to date. It deletes every file git does not track — `bin/`, `obj/`, IDE folders — except keystores
(`*.keystore`, `*.jks`) and `artifacts/`, where only an APK of the same name is replaced. A new file you have not added yet
stops the script; `--force` (`-Force`) deletes it too. Close the IDE first.

The version comes from `<Version>` in `Directory.Build.props`, like every other artifact's. It becomes the APK's
`versionName`, and also its `versionCode` — the number Android compares to decide what is an upgrade — as
major × 10000 + minor × 100 + patch, so 1.2.0 is `10200`.

### Check it before publishing

```
apksigner verify --print-certs artifacts/Enigma.HardCopy.Recover-<version>.apk
aapt2 dump badging artifacts/Enigma.HardCopy.Recover-<version>.apk
```

Both tools are in the SDK's `build-tools/<version>/` folder.

- `apksigner` must show the release key's certificate — never `CN=Android Debug`. Its SHA-256 digest is the same
  for every release, so it is worth publishing alongside the APK for anyone who wants to check what they install.
- The first line of `aapt2`'s output must carry the release's `versionName` and `versionCode`.

### Phones that have a development build

A phone with a debug-signed build of the app — anything installed with `-t:Install` or the standalone build
above — refuses the release APK as an update, because the signatures differ. Uninstall the app first; it stores
nothing, so nothing is lost. The same is true the other way round, to go back to development builds.

## 6. Troubleshooting

| Symptom | Cause and fix |
|---|---|
| The app closes instantly after `adb install` of a **Debug** APK; logcat says *No assemblies found … Assuming this is part of Fast Deployment* | Debug builds keep their assemblies out of the APK and push them separately. Install Debug builds with `-t:Install`, or use the Release APK. |
| `adb install` of a release APK fails with *INSTALL_FAILED_UPDATE_INCOMPATIBLE: … signatures do not match newer version*, or the phone refuses to install it | A build signed with a different key — a debug-signed development build — is already installed. Uninstall it first; the app stores nothing, so nothing is lost. See [Phones that have a development build](#phones-that-have-a-development-build). |
| `dotnet publish` fails with `MSB6006: "java" exited with code 2` | The signing failed: usually a wrong password or alias. Run the script again with the right one; `keytool -list -keystore <file>` lists the aliases. |
| A screenshot or screen recording of the app is black | Deliberate: the app blocks screen capture, because the screen shows the secret being recovered. |
| *The camera permission was refused* and no prompt appears any more | Android stops asking after the permission was refused twice. Allow the camera in *Settings → Apps → HardCopy Recover → Permissions*. |
| On an emulator, the first *Start scanning* takes up to a minute | CameraX waits for every camera the device claims, and an AVD without a front camera makes it retry its enumeration. Emulator-specific. |
| A code does not read | Hold the phone still, 15 to 20 cm above the paper, and switch on **Zoom 2×**. Going closer enlarges the code too, but many cameras no longer focus there. In poor light, switch on **Light**, and tilt the paper if it glares. Dense codes (*Medium* and *Large*) need this more than *Small* ones. |
| There is no *Zoom 2×* or *Light* button | The camera has no such function. The buttons appear only for a camera that does. |
| *Code N belongs to backup ABCD, but this session is recovering backup WXYZ* | A page from another backup is in the pile — or the first code scanned was the stray one. Tap **New session** and start with a page of the right backup. |

## 7. What was verified

On the development machine (Windows 11, .NET SDK 10.0.402, `android` workload 36.1.118, Visual Studio's Android SDK,
emulator 36.5 with a `Pixel6_API36` x86_64 AVD whose back camera is *Emulated*):

- **Run:** `dotnet build src/Enigma.HardCopy.Recover.Android` (0 warnings);
  `dotnet build src/Enigma.HardCopy.Recover.Android -t:Install -f net10.0-android`; starting the emulator
  with `ANDROID_SDK_ROOT` set as above (headless, from Git Bash); `adb devices`; `adb install` of the Release APK;
  `dotnet publish … -c Release … -p:AndroidPackageFormat=apk` (0 warnings).
- **Observed:** the app starts on the emulator, asks for the camera on *Start scanning*, shows the preview once it
  is allowed and the refusal message when it is not; the Release APK requests the camera permission only.
- **Release APK** (Arch Linux, .NET SDK 10.0.103, `android` workload 36.1.118, build-tools 36.0.0, emulator with a
  `Pixel_6_API_36` x86_64 AVD):
  - **Run at 1.7.0:** `android-signed-apk.sh`, and `android-signed-apk.ps1` under PowerShell 7.6 on Linux, in clones of
    this repository and from another directory, with a throwaway key and with the debug key, then `aapt2 dump badging` and
    `apksigner verify --print-certs` on the results.
  - **Observed:** both scripts stop, and delete nothing, without the keystore, without a password, or with a new file in
    the tree. Otherwise each produces its APK with `versionCode='10700'` and `versionName='1.7.0'`, signed with the
    throwaway certificate or, with the debug key, with the debug one. Keystores and the other files in `artifacts/` are
    still there afterwards.
  - **At 1.2.0:** the release APK reports `versionCode='10200'` and `versionName='1.2.0'`, is signed with APK
    Signature Schemes v2 and v3, and requests the camera permission only. Installed over a debug-signed
    development build, it is refused with `INSTALL_FAILED_UPDATE_INCOMPATIBLE: … signatures do not match newer
    version`. Once that build is uninstalled, it installs and starts.
  - **Not run:** `android-signed-apk.ps1` and `android-signed-apk.bat` on Windows.
- **How large a code has to be**, on computed 1920×1080 frames: a page of nine codes, turned, tilted, unevenly lit, noisy
  and slightly out of focus, the phone pointed at the middle one. `ImageDecoderFrameTests` holds the decoder to it.
  - **Observed:** at all three densities the code is read from 2.5 pixels per module when the frame is slightly soft (a
    blur of 0.8 pixels), and from 3 when it is softer (1.2 pixels). *Read* means in some of the frames of a hand that
    moves a little, not in each. At 2.5 pixels per module, the softer frames read nothing.
  - **What that means on paper:** a module is printed 0.41 mm wide at *Medium* and 0.35 mm at *Small* and *Large*. A
    camera that sees 20 cm of paper across its 1920 pixels, as a typical phone does from about 15 cm, gives them 4 and
    3.4 pixels. That is enough for a sharp picture and leaves little to spare for a soft one.
- **Zoom and light** (Android 16 emulator, its *Emulated* back camera, which has both): switching them changes the
  camera's requests to a zoom of 2 and a burning light, they survive leaving the app and coming back, and both are off
  after a pause. A camera without them shows no button.
- **Not run here:** `dotnet workload install android` (already installed), the emulator with a window, USB
  deployment to a physical phone (`-p:AdbTarget=-d`), and installing the APK by opening it on a phone. **Decoding
  printed codes with a real phone camera has not been observed yet** — the decoder is covered by unit tests on
  camera-style frames, but a first real-phone recovery of a printed backup is the test that matters.

## 8. The test that is still to be done

**No printed code has been read with a real phone yet.** Everything above is computed frames and emulated cameras. Before
relying on the phone app, do this once and fill in the table:

1. In the desktop app, make a backup of the same 10 KB file at each density, and print the three of them, once on a laser
   and once on an inkjet printer, at 100 % (*Actual size*).
2. On each phone, in ordinary room light, scan each printout from about 15 cm: first without *Zoom 2×*, then, in a new
   session, with it.
3. Note how many codes were read within a minute, and whether the saved file's SHA-256 is the one on the paper.

| Phone | Printer | Density | Codes read, no zoom | Codes read, *Zoom 2×* | SHA-256 matches |
|---|---|---|---|---|---|
| | laser | *Small* | | | |
| | laser | *Medium* | | | |
| | laser | *Large* | | | |
| | inkjet | *Small* | | | |
| | inkjet | *Medium* | | | |
| | inkjet | *Large* | | | |

Repeat the six rows for a second phone. A density that is not read with the zoom either is a limit to document here and in
the README, or a reason to raise the analysis resolution in `CameraXScanner`.
