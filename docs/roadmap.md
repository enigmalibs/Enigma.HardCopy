# Roadmap

| ID               | Title                                        | Status      | Plan                          |
|------------------|----------------------------------------------|-------------|-------------------------------|
| FEATURE-79FF     | Enigma.HardCopy v1 — paper backup & recovery | DONE        | docs/plan/FEATURE-79FF.md     |
| - PHASE01        | Repo & solution scaffolding                  | DONE        | (in FEATURE-79FF.md)          |
| - PHASE02        | Core encoding pipeline                       | DONE        | (in FEATURE-79FF.md)          |
| - PHASE03        | QR generation & PDF composition              | DONE        | (in FEATURE-79FF.md)          |
| - PHASE04        | Core recovery pipeline                       | DONE        | (in FEATURE-79FF.md)          |
| - PHASE05        | Avalonia desktop app                         | DONE        | (in FEATURE-79FF.md)          |
| - PHASE06        | Release readiness                            | DONE        | (in FEATURE-79FF.md)          |
| FEATURE-5CBC     | Enigma.Avalonia.Desktop adoption & 1.1.0     | DONE        | docs/plan/FEATURE-5CBC.md     |
| - PHASE01        | Package, theme & icon foundation             | DONE        | (in FEATURE-5CBC.md)          |
| - PHASE02        | NavigationView shell, hosts & pickers        | DONE        | (in FEATURE-5CBC.md)          |
| - PHASE03        | Page restyle, overlay, InfoBar & confirms    | DONE        | (in FEATURE-5CBC.md)          |
| - PHASE04        | Settings page & theme preference             | DONE        | (in FEATURE-5CBC.md)          |
| - PHASE05        | Release readiness: 1.1.0                     | DONE        | (in FEATURE-5CBC.md)          |
| FEATURE-E931     | Android recovery app                         | DONE        | docs/plan/FEATURE-E931.md     |
| - PHASE01        | Core camera-frame decoding                   | DONE        | (in FEATURE-E931.md)          |
| - PHASE02        | Recover app & Android head scaffold          | DONE        | (in FEATURE-E931.md)          |
| - PHASE03        | Scan session page & save flow                | DONE        | (in FEATURE-E931.md)          |
| - PHASE04        | CameraX scanner & live preview               | DONE        | (in FEATURE-E931.md)          |
| - PHASE05        | README & Android guide                       | DONE        | (in FEATURE-E931.md)          |
| FEATURE-3941     | Android: check a printed backup              | DONE        | docs/plan/FEATURE-3941.md     |
| FEATURE-DFCB     | Android app release 1.2.0                    | DONE        | docs/plan/FEATURE-DFCB.md     |
| - PHASE01        | Signed release APK build                     | DONE        | (in FEATURE-DFCB.md)          |
| - PHASE02        | Dependency refresh                           | DONE        | (in FEATURE-DFCB.md)          |
| - PHASE03        | Release 1.2.0: version, notes, runbook       | DONE        | (in FEATURE-DFCB.md)          |
| FEATURE-E291     | Update NuGet packages                        | DONE        | docs/plan/FEATURE-E291.md     |
| - PHASE01        | Runtime packages to latest                   | DONE        | (in FEATURE-E291.md)          |
| - PHASE02        | xunit.v3 4 and MTP code coverage             | DONE        | (in FEATURE-E291.md)          |
| FEATURE-1148     | New application icons                        | DONE        | docs/plan/FEATURE-1148.md     |
| FEATURE-C5C6     | App icon in the output directory             | DONE        | docs/plan/FEATURE-C5C6.md     |
| FEATURE-7B95     | Uniform About dialog                         | DONE        | docs/plan/FEATURE-7B95.md     |
| FEATURE-555A     | Catch unhandled exceptions                   | DONE        | docs/plan/FEATURE-555A.md     |
| - PHASE01        | Error policy and process hooks               | DONE        | (in FEATURE-555A.md)          |
| - PHASE02        | Error dialog and wiring                      | DONE        | (in FEATURE-555A.md)          |
| FEATURE-3D14     | Linux install and uninstall scripts          | DONE        | docs/plan/FEATURE-3D14.md     |
| FEATURE-92E2     | Publish scripts for Windows and Linux        | DONE        | docs/plan/FEATURE-92E2.md     |
| FEATURE-407E     | Release 1.3.0                                | DONE        | docs/plan/FEATURE-407E.md     |
| FEATURE-BA6C     | New icon set without the tile                | DONE        | docs/plan/FEATURE-BA6C.md     |
| FEATURE-4ED9     | Windows MSI build script                     | DONE        | docs/plan/FEATURE-4ED9.md     |
| - PHASE01        | Vendor the Enigma.Msi worker CLI             | DONE        | (in FEATURE-4ED9.md)          |
| - PHASE02        | The buildmsi script                          | DONE        | (in FEATURE-4ED9.md)          |
| FEATURE-C1D1     | Release 1.4.0                                | DONE        | docs/plan/FEATURE-C1D1.md     |
| FEATURE-3642     | Icon set that fills the frame                | DONE        | docs/plan/FEATURE-3642.md     |
| FEATURE-DA65     | Release 1.5.0                                | DONE        | docs/plan/FEATURE-DA65.md     |
| CODE-REVIEW-0C84 | [High] Cap the claimed chunk count           | DONE        | docs/plan/CODE-REVIEW-0C84.md |
| CODE-REVIEW-2376 | [High] Contain camera & picker failures      | DONE        | docs/plan/CODE-REVIEW-2376.md |
| CODE-REVIEW-3159 | [Medium] One shared UI library               | DONE        | docs/plan/CODE-REVIEW-3159.md |
| - PHASE01        | Library, save target and safety net          | DONE        | (in CODE-REVIEW-3159.md)      |
| - PHASE02        | Notifications and confirmations              | DONE        | (in CODE-REVIEW-3159.md)      |
| CODE-REVIEW-3206 | [Medium] Delete partial files on failure     | DONE        | docs/plan/CODE-REVIEW-3206.md |
| CODE-REVIEW-320C | [Medium] Last-resort handlers in Recover     | DONE        | docs/plan/CODE-REVIEW-320C.md |
| CODE-REVIEW-3A19 | [Medium] Size limits on external input       | DONE        | docs/plan/CODE-REVIEW-3A19.md |
| CODE-REVIEW-3B15 | [Medium] Undo a mistyped index or total      | DONE        | docs/plan/CODE-REVIEW-3B15.md |
| CODE-REVIEW-3C44 | [Medium] Cancel the import and the read      | DONE        | docs/plan/CODE-REVIEW-3C44.md |
| CODE-REVIEW-432B | [Medium] Desktop host root and disposal      | DONE        | docs/plan/CODE-REVIEW-432B.md |
| CODE-REVIEW-49CD | [Medium] Split the three ViewModels          | DONE        | docs/plan/CODE-REVIEW-49CD.md |
| - PHASE01        | Shared recovery presentation                 | DONE        | (in CODE-REVIEW-49CD.md)      |
| - PHASE02        | One interaction facade                       | DONE        | (in CODE-REVIEW-49CD.md)      |
| CODE-REVIEW-4BC6 | [Medium] Styles for repeated setters         | DONE        | docs/plan/CODE-REVIEW-4BC6.md |
| CODE-REVIEW-4E76 | [Medium] Test the adapters and the views     | DONE        | docs/plan/CODE-REVIEW-4E76.md |
| - PHASE01        | Adapter tests                                | DONE        | (in CODE-REVIEW-4E76.md)      |
| - PHASE02        | Headless view tests                          | DONE        | (in CODE-REVIEW-4E76.md)      |
| CODE-REVIEW-605D | [Low] Pass the test token in fixtures        | DONE        | docs/plan/CODE-REVIEW-605D.md |
| CODE-REVIEW-7620 | [Low] One test-support project               | DONE        | docs/plan/CODE-REVIEW-7620.md |
| CODE-REVIEW-7866 | [Low] Normalise the recovered file name      | DONE        | docs/plan/CODE-REVIEW-7866.md |
| CODE-REVIEW-7C8D | [Low] Friendly failure messages              | DONE        | docs/plan/CODE-REVIEW-7C8D.md |
| CODE-REVIEW-81BE | [Low] Log levels that match the event        | DONE        | docs/plan/CODE-REVIEW-81BE.md |
| CODE-REVIEW-957A | [Low] Information log trail                  | DONE        | docs/plan/CODE-REVIEW-957A.md |
| CODE-REVIEW-977E | [Low] Tokens on UI-service interfaces        | DONE        | docs/plan/CODE-REVIEW-977E.md |
| CODE-REVIEW-9DD5 | [Low] Field-based SelectedTheme              | DONE        | docs/plan/CODE-REVIEW-9DD5.md |
| CODE-REVIEW-A133 | [Low] Batch the activity entries             | DONE        | docs/plan/CODE-REVIEW-A133.md |
| CODE-REVIEW-CD3E | [Low] Bound the two growing caches           | DONE        | docs/plan/CODE-REVIEW-CD3E.md |
| CODE-REVIEW-DAA0 | [Low] ei:Icon in content slots               | DONE        | docs/plan/CODE-REVIEW-DAA0.md |
| CODE-REVIEW-E441 | [Low] One monospace font resource            | DONE        | docs/plan/CODE-REVIEW-E441.md |
| CODE-REVIEW-E867 | [Low] Drop unused xmlns declarations         | DONE        | docs/plan/CODE-REVIEW-E867.md |
| CODE-REVIEW-E97F | [Low] Named spacing resources                | DONE        | docs/plan/CODE-REVIEW-E97F.md |
| CODE-REVIEW-F096 | [Low] Assert.All fails on empty              | DONE        | docs/plan/CODE-REVIEW-F096.md |
| CODE-REVIEW-F8A0 | [Low] Rename four static fields              | DONE        | docs/plan/CODE-REVIEW-F8A0.md |
| CODE-REVIEW-F9BB | [Low] Drop two null-forgiving operators      | DONE        | docs/plan/CODE-REVIEW-F9BB.md |
| CODE-REVIEW-FFAB | [Low] Split three oversized test files       | DONE        | docs/plan/CODE-REVIEW-FFAB.md |
| FEATURE-1F24     | Release 1.6.0                                | DONE        | docs/plan/FEATURE-1F24.md     |
| - PHASE01        | Refresh the packages                         | DONE        | (in FEATURE-1F24.md)          |
| - PHASE02        | Version, notes and README                    | DONE        | (in FEATURE-1F24.md)          |
| FEATURE-4825     | Enigma.Avalonia.Desktop 1.4.0                | DONE        | docs/plan/FEATURE-4825.md     |
| FEATURE-A80A     | All other packages to latest                 | DONE        | docs/plan/FEATURE-A80A.md     |
| - PHASE01        | Icons and Microsoft.Extensions               | DONE        | (in FEATURE-A80A.md)          |
| - PHASE02        | Avalonia 12.2.2 and SkiaSharp 4              | DONE        | (in FEATURE-A80A.md)          |
| - PHASE03        | CameraX 1.7                                  | DONE        | (in FEATURE-A80A.md)          |
| CODE-REVIEW-7C14 | [High] Check what a save wrote               | DONE        | docs/plan/CODE-REVIEW-7C14.md |
| CODE-REVIEW-E63A | [High] Read camera-like frames               | DONE        | docs/plan/CODE-REVIEW-E63A.md |
| - PHASE01        | What a camera-like frame needs               | DONE        | (in CODE-REVIEW-E63A.md)      |
| - PHASE02        | Zoom and light on the phone                  | DONE        | (in CODE-REVIEW-E63A.md)      |
| CODE-REVIEW-2E5A | [Medium] Log a failed clean-up               | DONE        | docs/plan/CODE-REVIEW-2E5A.md |
| CODE-REVIEW-6F45 | [Medium] One bad image, not the import       | DONE        | docs/plan/CODE-REVIEW-6F45.md |
| CODE-REVIEW-80B9 | [Medium] Read a frame before showing it      | DONE        | docs/plan/CODE-REVIEW-80B9.md |
| CODE-REVIEW-D78C | [Medium] Notice a lost camera                | DONE        | docs/plan/CODE-REVIEW-D78C.md |
| CODE-REVIEW-AD01 | [Medium] Decode what is printed              | DONE        | docs/plan/CODE-REVIEW-AD01.md |
| - PHASE01        | Read each symbol back                        | DONE        | (in CODE-REVIEW-AD01.md)      |
| - PHASE02        | Recover a file from the PDF                  | DONE        | (in CODE-REVIEW-AD01.md)      |
| - PHASE03        | Read a page at any resolution                | DONE        | (in CODE-REVIEW-AD01.md)      |
| CODE-REVIEW-D28D | [Medium] Read a close-up photograph          | DONE        | docs/plan/CODE-REVIEW-D28D.md |
| CODE-REVIEW-2696 | [Low] One file of shared styles              | DONE        | docs/plan/CODE-REVIEW-2696.md |
| CODE-REVIEW-1A08 | [Low] Helpers log under their own name       | DONE        | docs/plan/CODE-REVIEW-1A08.md |
| CODE-REVIEW-AED4 | [Low] A token for AssembleAsync              | DONE        | docs/plan/CODE-REVIEW-AED4.md |
| CODE-REVIEW-F963 | [Low] Metadata code in the estimate          | DONE        | docs/plan/CODE-REVIEW-F963.md |
| CODE-REVIEW-22F0 | [Low] A limit of printed pages               | DONE        | docs/plan/CODE-REVIEW-22F0.md |
| FEATURE-9C5A     | Small icon navigation rail                   | DONE        | docs/plan/FEATURE-9C5A.md     |
| FEATURE-DD13     | Release 1.7.0                                | DONE        | docs/plan/FEATURE-DD13.md     |
| FEATURE-5F73     | Android packaging folder                     | DONE        | docs/plan/FEATURE-5F73.md     |
| BUG-B4C8         | MSI build deletes signing keys               | DONE        | docs/plan/BUG-B4C8.md         |
| FEATURE-E7C3     | Enigma shell window                          | IN PROGRESS | docs/plan/FEATURE-E7C3.md     |
| - PHASE01        | Enigma.Avalonia.Desktop 1.6.0                | DONE        | (in FEATURE-E7C3.md)          |
| - PHASE02        | Shell window and navigation bar              | DONE        | (in FEATURE-E7C3.md)          |
| - PHASE03        | Title bar buttons                            | DONE        | (in FEATURE-E7C3.md)          |
| - PHASE04        | Shell settings, stored and applied           | DONE        | (in FEATURE-E7C3.md)          |
| - PHASE05        | Shell section on the settings page           | TODO        | (in FEATURE-E7C3.md)          |
| FEATURE-ADDB     | Text fields as Enigma editors                | TODO        | docs/plan/FEATURE-ADDB.md     |
| FEATURE-5A52     | Release 1.8.0                                | TODO        | docs/plan/FEATURE-5A52.md     |
