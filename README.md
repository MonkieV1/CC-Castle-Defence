<div align="center">

<img width="1774" height="887" alt="CC Build Editor_ Moonlit voxel castle (1)" src="https://github.com/user-attachments/assets/b2668c18-55e5-4609-aed0-044fa0a3e340" />


# 🏰 CC Castle Defence Build Scanner

**Scan smarter. Optimise your builds. Maximise your damage.**

[![Launch Website](https://img.shields.io/badge/🌐_Launch_Website-8957E5?style=for-the-badge)](https://monkiev1.github.io/CC-Castle-Defence/)
[![Download](https://img.shields.io/badge/⬇_Download_for_Windows-8957E5?style=for-the-badge)](https://github.com/MonkieV1/CC-Castle-Defence/releases/latest/download/CC-Scanner.zip)

**📱 Available on Mobile, Tablet & PC — No installation required for the web version.**

![Version](https://img.shields.io/github/v/release/MonkieV1/CC-Castle-Defence?style=for-the-badge&color=8957E5)
![Downloads](https://img.shields.io/github/downloads/MonkieV1/CC-Castle-Defence/total?style=for-the-badge&color=8957E5)

Free • Windows • No Roblox login required

</div>

## 📸 App Preview
<img width="2328" height="2298" alt="01-Scanner" src="https://github.com/user-attachments/assets/b5e47df1-a6a1-42d9-9680-7da32ca66711" />
<img width="2328" height="1392" alt="02-Builds" src="https://github.com/user-attachments/assets/1617b445-9d91-4a98-8284-1b20fd8f2ab4" />
<img width="2328" height="1582" alt="03-Editor" src="https://github.com/user-attachments/assets/c1284ab5-c07b-47f3-92fc-61269ca79ec1" />
<img width="1008" height="550" alt="05-Share" src="https://github.com/user-attachments/assets/a3d1370a-f079-423b-a017-e259f474295d" />
<img width="820" height="1287" alt="06-Overlay" src="https://github.com/user-attachments/assets/2337fa44-375d-4e02-a84a-3cd59be23761" />
<img width="2559" height="1439" alt="CC-Scanner-In-Game" src="https://github.com/user-attachments/assets/434c5a46-f78e-4bce-a81c-57fe7cac1df5" />


# cc Castle Defence Build Scanner

A Windows companion for comparing Castle Defence screenshots with saved trait builds. This repository contains source and resources only. You can read the code and compile the app yourself.

## Build it yourself

1. Extract the source ZIP on a 64-bit Windows PC with .NET Framework 4.8.
2. Read [Build.ps1](Source/Build.ps1). It invokes the Windows C# compiler with the three source files and embedded resources. It downloads no packages.
3. Open PowerShell in the folder containing this README and run the command below.

```powershell
.\Source\Build.ps1
```

The executable appears beside this README. If scripts are restricted, review the build file and run its compiler command from the Source directory with the framework path defined as shown in the file. You do not need to turn off security software.

## What the app accesses

| Area | What happens | Where to check |
| --- | --- | --- |
| Screenshots | The app reads images you paste, select or drop. It compares pixels locally. | [Vision.cs](Source/Vision.cs) and ReadImage in [App.cs](Source/App.cs) |
| Clipboard | Paste reads an image or a build code. Copy code writes a code. | ReadClipboard in App.cs and [Share.cs](Source/Share.cs) |
| Overlay | The floating window shows your last scan. The app registers F8 or Ctrl + Shift + F8 as a shortcut. | RegisterHotKey and RefreshOverlay in App.cs |
| Saved data | The app saves builds and the last recognised traits in `%LOCALAPPDATA%\CastleCompanion\profile-1.5.txt`. It can read older profiles. | Save and the Castle constructor in App.cs |
| Sharing | The code contains the build name, icon, trait choices and farming mode. The name is readable by anyone with the code. | ShareCode and Decode in Share.cs |
| Files | Import and export use the files you choose. Developer test mode writes a preview image. | Import, Export and Main in App.cs |

The scanner does not require a Roblox login. It contains no automatic gameplay controls or screen recording. The overlay updates when you supply a screenshot. Check the detected traits before spending in-game currency.

## What is patterns.bin?

[patterns.bin](Source/patterns.bin) stores numerical samples for matching icons and card labels. Vision.Load reads named groups of length-prefixed byte arrays. Sample and Match compare these values with areas of your screenshot. The PNG files and App.ico supply the artwork.

## Checking a published build

The [Windows workflow](.github/workflows/windows.yml) compiles the source on GitHub and records the commit and SHA-256 of that run’s EXE. For a download from that run, extract the ZIP, open PowerShell in the extracted folder and run

```powershell
Get-FileHash -LiteralPath '.\cc Castle Defence Build Scanner.exe' -Algorithm SHA256
```

Compare the entire hash with the executable hash in the corresponding Actions run summary. A mismatch means the files differ. Stop and check the download. A matching hash establishes file identity only. It does not certify safety. Independent local builds may have different hashes.

## Artwork

This is an unofficial community project. Game imagery, branding and third-party assets remain subject to their respective owners’ rights.
