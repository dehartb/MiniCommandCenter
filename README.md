# MiniCommandCenter

## V9.1 Weather Icons

- Offline weather symbols on the Overview weather widget, current conditions, hourly forecast, and seven-day forecast.
- Current and hourly symbols distinguish day/night where Open-Meteo provides `is_day`.
- Open-Meteo WMO weather codes determine icons; missing/unknown codes show a diamond.
- Uses Windows Segoe UI Symbol font rather than a third-party asset pack. No icon downloads or added licensing requirements.
- All V9 features and the six-project architecture remain.
- Windows compilation and live API responses have not been verified here.


## V9: Traffic & Local Intelligence

Six-project Windows WPF/.NET solution. Open `MiniCommandCenter.sln`, select `MiniCommandCenter.App`, and rebuild.

### New in V9
- LOCAL tab: FL511 reported incidents within 40 miles (Florida only); NWS active weather alerts; USGS past-day earthquakes within 250 miles.
- Three optional Overview widgets: Local traffic, Weather alerts, Earthquakes. All are off by default.
- Refresh interval: 15 minutes. Feeds fail independently and display unavailable states.
- Data is informational, not for emergency navigation or safety decisions. Availability and provider schemas may change.

### Architecture
- App: WPF navigation and presentation
- Core: configuration, contracts and models
- Infrastructure: persistence, scheduling, power management
- Modules: weather, telemetry, tracking and local data providers
- Widgets: dashboard catalog
- Tests: project smoke tests

### Known limitations
- Windows compilation and live API calls have not been verified in this environment.
- Display-awake and screensaver behaviors are unchanged from V8 and require further device testing.
- FL511 is Florida-specific. No nationwide traffic coverage is claimed.
- Retain your working V8 backup until this version builds and runs successfully.

## Previous release notes

### README-V7.1.md
# MiniCommandCenter V7.1 Weather UI Polish

- Environment navigation and page heading renamed to Weather.
- Hourly forecast ISO timestamps displayed as `3 AM`, `4 AM` etc.
- Seven-day dates displayed as `Sun, Dec 27`.
- Sunrise and sunset displayed as `7:20 AM`.
- Forecast temperatures display the degree symbol.
- All other V7 features, optional widget defaults and six-project architecture retained.

Open-Meteo is queried with `timezone=auto`. Its ISO forecast timestamps represent local time at the selected forecast location, so V7.1 parses and formats them **without converting through the PC time zone**. Unexpected date strings are displayed unchanged rather than causing a crash.

Extract to a fresh directory, open `MiniCommandCenter.sln`, set App as startup, rebuild. XAML and ZIP checked; Windows compilation is not available in this environment.


### README-V7.md
# MiniCommandCenter V7 Weather & Environment

This is a six-project .NET 10 WPF solution based on the last uploaded committed source, with V6.3 card and screensaver features carried forward. Extract into a NEW directory; do not merge over an existing tree.

V7 adds current humidity, dew point, wind, pressure, sunrise/sunset, next 12 forecast hours, 7-day highs/lows/UV, US AQI and PM2.5. Overview optional widgets Humidity, Wind, UV, AQI default OFF and can be enabled in Settings > Overview Widgets. Existing Clock/Weather/CPU/Memory/Network widgets remain.

Open-Meteo forecast and air quality are model-based estimates, not official warnings. Pollen and official alerts are not included. Open-Meteo free access has non-commercial usage conditions; check its terms for your use case. Location is the existing IP approximation or five-digit US ZIP override.

Settings JSON remains at `%LOCALAPPDATA%\MiniCommandCenter\settings.json`. Missing optional widget IDs remain off. Missing PreventScreensaver defaults on. The screensaver setting is restored on normal shutdown, not guaranteed on crashes or forced termination.

Open `MiniCommandCenter.sln`, select `MiniCommandCenter.App`, Rebuild Solution. Source structure and XML validated; Windows compile/runtime and API responses have not been verified here.

Sources: https://open-meteo.com/en/docs ; https://open-meteo.com/en/docs/air-quality-api


### README-V8.md
# MiniCommandCenter V8 Aviation & Space

Based on working V7.1 source. Six projects preserved. Adds TRACKING tab with nearby aircraft (OpenSky Network anonymous state vectors) and ISS position (Where the ISS at?).

Settings: Enable aircraft, Enable ISS, and aircraft radius 25/50/100 miles (default 50). Optional Overview widgets Aircraft and ISS default OFF; enable in Settings. Location uses existing approximate IP location or US ZIP override.

Aircraft polls every 5 minutes to conserve API credits; ISS every 60 seconds. OpenSky may rate-limit or deny requests; the Tracking page displays an error and retains any previous successful reading. No aircraft in a returned snapshot does not prove the sky is empty. Ground-track ISS distance is not a visual pass prediction. Launch schedule, ISS pass forecasts and other satellites deferred.

Build: extract into a NEW folder, open MiniCommandCenter.sln, set App startup, Rebuild Solution. Source XML, handler names and ZIP checked; Windows compilation and live API testing unavailable in this environment.

Sources: https://openskynetwork.github.io/opensky-api/rest.html ; https://docs.wheretheiss.at/w/developer


### README.md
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

