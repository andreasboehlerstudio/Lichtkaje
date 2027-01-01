# Lichtkaje for Windows

[Deutsch](README.md) · [Website, demo and download](https://andreasboehlerstudio.github.io/Lichtkaje/en.html) · [Release notes and checksum](https://github.com/andreasboehlerstudio/Lichtkaje/releases/tag/v0.4.0)

Lichtkaje 0.4.0 imports photos, videos and Live Photos over USB. It checks each saved copy and can send files back to an iPhone over Wi-Fi using LocalSend.

## Getting started

1. Use Windows x64 with the [.NET 10 Desktop Runtime for x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and [Apple Devices for Windows](https://apps.microsoft.com/detail/9np83lwlpz9k).
2. Extract the entire ZIP. Keep the DLLs and subfolders together and open `Lichtkaje.exe`. The app is unsigned. Compare the ZIP checksum with the release notes before opening it.
3. On German-language Windows the app starts in German. Select **Einstellungen → Sprache → English** and restart. Elsewhere English is the default. Change it in **Settings → Language**.
4. Connect your iPhone with a USB data cable, unlock it and tap **Trust**. Select **Keep Originals** in Photos transfer settings. Download any iCloud-only originals to your phone first.
5. In Lichtkaje, choose an archive folder with enough space, including 1 GB in reserve. Click **Scan iPhone**. All files start selected. Click **Deselect all**, choose a few test photos and click **Copy to PC**.

![Month view](docs/assets/monate-en.png)

## What is included

**Apple Originals** is read-only. It searches available originals, edited versions and related files. iOS may also expose hidden items or duplicate versions. **Windows USB** uses the files Windows can see. They may differ or be converted. Review your selection, including hidden results. An edited photo can have an original, an edited image and adjustment data. An AAE file alone cannot reproduce the edited image. A Live Photo pairs a still image with a MOV. Keep the Apple Photos version if you want to adjust your edits later.

The app can only read accessible files. It does not back up your whole phone or restore albums, favorites, edit controls or the Photos database.

## Check your archive before removing anything

Lichtkaje compares SHA-256 checksums of the data read from the source and the saved file. It records file names, paths, sizes and checksums in the archive’s `.lichtkaje` folder. Repeat an interrupted import with the same selection to check existing files again. Conflicting versions stay separate.

Open the destination to inspect the files and make a second independent backup. **Move** is available only in Windows USB mode when the device allows safe identification and write access. Removal requires another check and your explicit confirmation. An interrupted removal may leave a partially changed selection. Review the phone and log before continuing. **With iCloud Photos enabled, deletions sync to iCloud and your other devices.**

## Send files back

![Send to iPhone](docs/assets/senden-en.png)

Open [LocalSend](https://apps.apple.com/us/app/localsend/id1661733229) on your iPhone, allow local network access and keep it open. Connect both devices to the same Wi-Fi. In **Send to iPhone**, drop files, click **Search Wi-Fi** and match the name and address to LocalSend. You can also enter the local IPv4 address manually. Choose the recipient, confirm and accept on the phone. The PC originals stay in place. Apple Photos may keep returned files separate.

Settings and the last 100 events are stored locally under `%LOCALAPPDATA%\Lichtkaje`. The app does not save the LocalSend PIN.
