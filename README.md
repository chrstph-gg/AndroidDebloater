<div align="center">

# AndroidDebloater

![License](https://img.shields.io/github/license/chrstph-gg/AndroidDebloater)
![Issues](https://img.shields.io/github/issues/chrstph-gg/AndroidDebloater)
![Forks](https://img.shields.io/github/forks/chrstph-gg/AndroidDebloater)
![Stars](https://img.shields.io/github/stars/chrstph-gg/AndroidDebloater)
![Last Commit](https://img.shields.io/github/last-commit/chrstph-gg/AndroidDebloater)
![GitHub release (latest by date including pre-releases)](https://img.shields.io/github/v/release/chrstph-gg/AndroidDebloater?include_prereleases)
![GitHub Downloads (all assets, all releases)](https://img.shields.io/github/downloads/chrstph-gg/AndroidDebloater/total?label=Total%20Users)


</div>

## 🚀 Overview

AndroidDebloater is a simple tool written in C#, that enables you to debloat your Android Device with a GUI using ADB.

## 🎯 Features

- **EasyDebloat:** curated lists for Google bloat, Android system bloat, third-party bloat and manufacturer apps (Google, Huawei, OnePlus, Oppo, Realme, Samsung, Vivo, Xiaomi)
- **ProDebloat:** search all installed packages and pick exactly what to remove
- **Restore:** bring back system apps you removed
- Review every package before it is removed. Risky packages are marked and never selected by default
- Your device is detected automatically
- No installation of ADB tools needed
- Compatible with Windows, macOS (Intel & Apple Silicon) & Linux

## 🛠️ Installation

Download the latest version for your OS from the [Releases](https://github.com/chrstph-gg/AndroidDebloater/releases/latest) page.

| OS | File | |
| --- | --- | --- |
| Windows | `AndroidDebloater-<version>-win-x64.exe` | Just run it, no installation needed. |
| macOS (Apple Silicon) | `AndroidDebloater-<version>-macos-arm64.dmg` | Drag the app into Applications. |
| macOS (Intel) | `AndroidDebloater-<version>-macos-x64.dmg` | Drag the app into Applications. |
| Debian / Ubuntu | `androiddebloater_<version>_amd64.deb` | `sudo apt install ./androiddebloater_<version>_amd64.deb` |
| Arch Linux | `androiddebloater-<version>-1-x86_64.pkg.tar.zst` | `sudo pacman -U androiddebloater-<version>-1-x86_64.pkg.tar.zst` |
| Other Linux | `AndroidDebloater-<version>-linux-x64.tar.gz` | Extract and run `AndroidDebloater`. |

**macOS:** The app is not notarized by Apple. On first launch, right-click the app and choose *Open*. If macOS says the app is damaged, run `xattr -cr /Applications/AndroidDebloater.app` once.

**Linux:** To access your phone without root you need the Android udev rules (`android-sdk-platform-tools-common` on Debian/Ubuntu, `android-udev` on Arch).

## 💻 Usage

### Preparations
To use this tool with your Android device, you have to enable "Developer options" and "USB debugging".

Open the Settings app, go to "About phone" and tap "Build number" 7 times.

When you see "You are now a developer", go back, open "Developer options" and enable "USB debugging".

Now connect your phone. It will ask whether you want to allow USB debugging from this computer. Tap "Allow".

### Using the tool
AndroidDebloater detects your phone automatically. Once it shows up at the top, pick EasyDebloat or ProDebloat, review the packages and confirm.

Preinstalled system apps are only removed for the current user and stay on the system partition. You can bring them back at any time in Restore, and a factory reset restores them too.

Android 17 and newer no longer allow removing system apps without root. On these devices AndroidDebloater disables them instead: they disappear from your phone and stop running, but still use storage. Restore turns them back on.

Apps that are not part of the system (marked *Not restorable*) are deleted completely. To get them back, reinstall them from the Play Store.

## 🏗️ Building

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and PowerShell 7.

```
pwsh ./build.ps1
```

The release files end up in `dist/`. On macOS this builds every package (needs `brew install zstd` for the Arch package). On Windows it only builds the Windows `.exe`.

The debloat lists live in [`Components/packages.json`](Components/packages.json).

## 🚧 AndroidDebloater 3.0 Roadmap

- [x] Better UI & Help
- [x] Rework Scripts

Check out the [open issues](https://github.com/chrstph-gg/AndroidDebloater/issues) for more.

## 🤝 Contributing

Contributions, issues, and feature requests are welcome!  
Feel free to check the [issues page](https://github.com/chrstph-gg/AndroidDebloater/issues).

1. Fork the project.
2. Create your feature branch (`git checkout -b feature/AmazingFeature`).
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`).
4. Push to the branch (`git push origin feature/AmazingFeature`).
5. Open a pull request.

## 📜 License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.

## 📊 Repository Metrics

![Repo Size](https://img.shields.io/github/repo-size/chrstph-gg/AndroidDebloater)
![Contributors](https://img.shields.io/github/contributors/chrstph-gg/AndroidDebloater)
![Commit Activity](https://img.shields.io/github/commit-activity/m/chrstph-gg/AndroidDebloater)