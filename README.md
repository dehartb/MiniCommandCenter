# MiniCommandCenter V5 Foundation

**Visual Studio solution:** `MiniCommandCenter.sln`  
**Target:** Windows 11, .NET 10 SDK, .NET desktop development workload.

## What changed
- Six projects: App (WPF shell), Core (contracts), Infrastructure (settings, scheduler, logs), Modules (system/weather/location), Widgets (catalog), Tests (console smoke tests).
- Touch navigation: Overview, Systems, Environment, Settings, Launch. No placeholder tabs for unimplemented features.
- Overview widgets are generated from a widget catalog and user-selected visibility settings.
- Independent provider schedulers with cancellation and cached last-good snapshots. Modules can be disabled in Settings.
- V4 JSON migration (flat `ShowSeconds`, `UseZipOverride`, `ZipCode`) to V5 schema 2. Missing, incomplete and corrupt JSON handled.
- Local logging with size rotation and best-effort backup on settings writes.
- Clock uses selected location's time zone, with optional seconds.
- Automatic location is **approximate IP geolocation**, not GPS. ZIP override uses US 5-digit ZIP only.
- Launch shortcuts and fullscreen retained.

## Build
1. Extract ZIP, open `MiniCommandCenter.sln` in Visual Studio.
2. Set `MiniCommandCenter.App` as startup project, press F5.
3. Run `MiniCommandCenter.Tests` separately for configuration smoke tests.

## Settings
`%LOCALAPPDATA%\MiniCommandCenter\settings.json`. Old V4 file is read and migrated on next save. Existing file is backed up to `settings.json.bak` when saving.

## Scope and caveats
- V5 is a modular **foundation**, not a dynamic plugin loader.
- System monitoring is still basic: CPU, RAM, system drive, network connected/disconnected, uptime. Detailed network throughput, NAS, aviation, markets etc. are future modules.
- No third-party NuGet dependencies. Composition root uses explicit constructor injection; a DI container can be added later if useful.
- Clock updates every 30 seconds without seconds or 1 second with seconds. System metrics update every 10 seconds, weather every 15 minutes.
- API failure keeps last successful snapshot (stale state). A full stale-age badge is deferred.
- The app was not compiled in this Linux environment (Windows WPF SDK unavailable). XML and handler references were validated; please build/test on Windows.
- Smart App Control may block locally compiled unsigned DLLs. Do not weaken Windows security merely to test.

## APIs and privacy
- Open-Meteo: https://open-meteo.com/ (weather data attribution, CC BY 4.0; noncommercial free API terms apply).
- Zippopotam.us: https://api.zippopotam.us/ (ZIP lookup).
- ipwho.is: https://ipwho.is/ (approximate public-IP geolocation).
- The JSON settings and logs stay local; automatic location and weather call the services above.
