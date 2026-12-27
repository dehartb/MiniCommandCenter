# MiniCommandCenter V6.1 Modular Restoration

This is a **separate, six-project** C#/.NET 10 WPF solution. It restores the V5 modular layout and integrates network traffic, interface/address data, optional latency checks, and display-awake behavior.

## Projects
- App: WPF shell, views, view models and navigation
- Core: contracts and settings models
- Infrastructure: JSON settings migration, scheduling, display-awake
- Modules: system, network, latency, weather and location providers
- Widgets: dashboard widget catalog
- Tests: basic configuration smoke test

## Install
1. Extract into a NEW directory; do not overwrite your working V5 installation.
2. Open `MiniCommandCenter.sln` in Visual Studio with the .NET 10 SDK and .NET desktop development workload.
3. Select `MiniCommandCenter.App` as startup project, build, run.
4. Configure network, latency, ZIP override, widget visibility and display-awake in Settings.

Settings live at `%LOCALAPPDATA%\MiniCommandCenter\settings.json`; the loader supports legacy flat settings and nested V5 settings. Back up that file before testing migration.

## Notes
- Download/upload are local adapter throughput, not internet speed tests.
- Wi-Fi signal is best effort and may show unavailable.
- Display-awake prevents idle display sleep, but does not disable a separately configured screensaver or security lock.
- API/network errors should leave the shell running and retain last successful readings.
- The solution has been checked for XML syntax and packaging, **not compiled or executed on Windows** in this environment.

## V6.2 Core organization
Core/Configuration contains AppSettings and each options type. Core/Interfaces contains IDataProvider. Core/Models contains the snapshot, status and data records. The namespace remains MiniCommandCenter.Core to preserve existing callers. No duplicate declarations remain.

If upgrading an existing solution, use this entire clean solution rather than copying files over an older folder. Back up `%LOCALAPPDATA%\MiniCommandCenter\settings.json` before running.
