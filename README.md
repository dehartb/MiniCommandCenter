# Mini Command Center

A C# WPF dashboard for a compact Windows 11 touchscreen mini PC. No external NuGet packages or web APIs.

## Build and run

1. Install Visual Studio 2022 (with .NET 10 SDK support) or a newer compatible Visual Studio, plus the **.NET desktop development** workload and **.NET 10 SDK**.
2. Open `MiniCommandCenter.sln`.
3. Set `MiniCommandCenter` as startup project, then press F5.

Alternatively, in the project folder run `dotnet run` using the .NET 10 SDK on Windows.

## Features
- Clock and date; CPU load via Windows GetSystemTimes; physical RAM via GlobalMemoryStatusEx.
- System drive usage, active network adapter status, uptime.
- Touch-sized launcher buttons and full-screen toggle.
- Refresh every 2 seconds; all telemetry is local.

## Notes
- Network status means an adapter is up, not that internet access is verified.
- CPU usage is sampled after the first timer interval. No temperature sensor reading is included.
- Full-screen can be exited using the button. The layout is scrollable on short screens.
- This project was generated but not compiled here because this environment does not have Windows WPF tooling.
