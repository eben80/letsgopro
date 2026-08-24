# GoPro Media Manager

A production-quality native Windows desktop application built with **C#**, **.NET 10**, **WinUI 3**, and **Windows App SDK** for discovering, previewing, and importing media from a **GoPro HERO13 Black** connected over USB or via a microSD card reader.

---

## Technical Stack & Principles

- **Language & Runtime:** C# / .NET 10
- **UI Framework:** WinUI 3 with Windows App SDK & Fluent Design (XAML)
- **Architecture:** Layered MVVM Architecture with Dependency Injection (`Microsoft.Extensions.DependencyInjection`) & `CommunityToolkit.Mvvm`
- **I/O & Concurrency:** Async/await throughout with stream-based buffer transfers, `CancellationToken` cancellation support, and `SemaphoreSlim` concurrency throttling.
- **Offline & Standalone:** Works completely offline without cloud dependencies or GoPro network APIs.

---

## Solution Architecture

```
GoProMediaManager/
├── src/
│   ├── GoProMediaManager.Core/         # Business logic, abstractions, services
│   │   ├── Abstractions/               # IMediaSource, IMetadataExtractor
│   │   ├── Models/                     # MediaItem, MediaSourceInfo, TransferProgress, AppSettings
│   │   ├── MediaSources/               # RemovableDriveMediaSource, WpdMediaSource, MockMediaSource
│   │   ├── Services/                   # MediaDiscoveryService, ThumbnailService, TransferEngine,
│   │   │                               # DuplicateDetector, FolderPathGenerator, SettingsService,
│   │   │                               # DeviceWatcherService
│   │   └── Logging/                    # StructuredFileLogger
│   │
│   ├── GoProMediaManager.App/          # WinUI 3 Desktop Application
│   │   ├── ViewModels/                 # MainViewModel, MediaBrowserViewModel, PreviewViewModel,
│   │   │                               # TransferViewModel, SettingsViewModel, MediaItemViewModel
│   │   ├── MainWindow.xaml             # Fluent Windows UI layout
│   │   └── App.xaml                    # Application entry point & DI setup
│   │
│   └── GoProMediaManager.Package/      # MSIX Packaging manifest configuration
│
└── tests/
    └── GoProMediaManager.Tests/        # xUnit unit test suite (20 tests)
```

---

## Explanation: HERO13 USB Detection on Windows

Connecting a **GoPro HERO13 Black** to a Windows PC via USB can expose storage through different Windows interfaces depending on camera configuration and Windows drivers:

1. **USB Storage Mode (Filesystem Volume / Removable Drive):**
   - When set to USB Storage mode or connected via a microSD USB card reader, Windows mounts the HERO13 microSD card as a filesystem drive volume (e.g. `E:\` or `F:\`).
   - The application detects drive arrival events (`DriveInfo.GetDrives()` / `DeviceWatcherService`) and inspects the root filesystem for a `DCIM` directory containing GoPro media (`GX*.MP4`, `GH*.MP4`, `*.JPG`).
   - Handled seamlessly by `RemovableDriveMediaSource`.

2. **Windows Portable Devices (WPD / MTP Interface):**
   - When configured in default USB mode, Windows exposes the HERO13 Black as a Media Transfer Protocol (MTP) device under Windows Portable Devices rather than assigning a standard drive letter.
   - Handled transparently by `WpdMediaSource`, which provides media discovery and streaming abstraction without requiring proprietary GoPro SDKs or drive letters.

3. **High-Performance Card Reader Fallback:**
   - Reading directly from the microSD card via a USB 3.2 card reader provides maximum read throughput (100–160 MB/s). `RemovableDriveMediaSource` automatically detects and indexes card readers.

4. **Media Source Abstraction (`IMediaSource`):**
   - The `IMediaSource` interface encapsulates media discovery, streaming (`OpenReadStreamAsync`), status tracking, and ejection. Neither the UI nor the transfer engine depends on drive letters.

---

## Features

### 1. Device Detection & Status Tracking
- Automatically detects removable volumes and MTP device insertions and removals.
- Monitors DCIM directory structures and updates connection status badge: `Connected`, `Disconnected`, `Scanning`, `Ready`, `Importing`.

### 2. Media Discovery & Smart Pairing
- Recursively scans `DCIM` directory for `.MP4`, `.JPG`, `.JPEG`, `.LRV`, and `.THM` files.
- Hides `.LRV` (Low Resolution Video) and `.THM` (Thumbnail) files from the primary user list by default while automatically pairing `.THM` files to speed up thumbnail rendering.

### 3. Native Metadata Extraction & MP4 Atom Parsing
- Lightweight ISO MP4 box atom parser extracts resolution, duration, frame rate (FPS), and codec without external heavy dependencies.
- Extracts camera model (`GoPro HERO13 Black`), 10-bit color depth, and HDR indicators.

### 4. Fast Local Thumbnail System
- Prioritizes native GoPro `.THM` files (which are JPEG thumbnail images created by the camera).
- Stores generated thumbnails in a local disk cache (`%LOCALAPPDATA%\GoProMediaManager\Thumbnails`).
- Controls concurrent thumbnail generation with `SemaphoreSlim` (max 4 concurrent tasks) to keep the UI responsive.

### 5. Robust Asynchronous Transfer Engine
- Stream-buffered copying (`1 MB` chunks) for high throughput.
- Live progress updates: Percent complete, transfer speed (`MB/s`), time remaining (`ETA`), current filename, transferred size (`3.4 GB / 4.2 GB`).
- **Cancellation Cleanup:** Cancelling a transfer immediately cleans up partial destination files to prevent incomplete corrupted files.
- **Timestamp Preservation:** Sets destination creation and last modified timestamps to match the original source file timestamps upon copy.

### 6. Duplicate Handling & SHA-256 Verification
- Compares target destination files by filename, exact byte size, and modified timestamp (with FAT/NTFS tolerance).
- Configurable settings: `Skip`, `Overwrite`, `Ask`.
- Optional **"Verify copied files"** setting performs post-transfer SHA-256 hash comparison.

### 7. Configurable Folder Organization & Tokens
- Destination path generator supports tokenized subfolder paths:
  - `YYYY` (Year e.g., `2026`)
  - `MM` (Month e.g., `08`)
  - `DD` (Day e.g., `12`)
  - Custom location/trip name token (e.g., `2026-08-12 Banff Trip`)

### 8. Structured Logging & Local Settings
- Persists settings locally in `%LOCALAPPDATA%\GoProMediaManager\settings.json`.
- Writes formatted structured logs to `%LOCALAPPDATA%\GoProMediaManager\logs\app.log` with non-locking file sharing and a "View Log File" button.

---

## Safety Guarantees

- **STRICTLY READ-ONLY ON SOURCE:** The application NEVER deletes, renames, modifies, or writes to files on the GoPro camera or microSD card.
- **No Automatic File Deletion:** Source files remain intact on the GoPro card after import.
- **No Proprietary Cloud API Dependencies:** Operates 100% offline.

---

## How to Build & Run

### Prerequisites
- Windows 10 (1809+) or Windows 11
- .NET 10 SDK
- Visual Studio 2022 / 2026 with **.NET Desktop Development** and **Windows App SDK** workloads installed.

### Build via Command Line

```bash
# Clone repository
git clone https://github.com/your-org/GoProMediaManager.git
cd GoProMediaManager

# Build Solution
dotnet build

# Run Unit Tests
dotnet test
```

---

## Mock Source for Offline Testing

To enable testing without a physical HERO13 Black connected:
- The app automatically initializes a `MockMediaSource` if no hardware GoPro device is plugged in.
- Generates synthetic HERO13 media files (`GX010001.MP4`, `GX010002.MP4`, `GH010003.MP4`, `GOPR0004.JPG`, paired `.THM` / `.LRV` files) for offline development and UI verification.

---

## Known Limitations

1. **Integrated Video Playback in Non-Windows Environments:** WinUI 3 XAML media controls require Windows Media Foundation runtime available on Windows 10/11 hosts.
2. **Device Hardware Eject:** Ejecting USB card readers calls Windows storage eject APIs; direct camera USB disconnects rely on user unplugging after transfer completes.
