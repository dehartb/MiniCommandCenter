# MiniCommandCenter

## V10.1.1 Dropdown Contrast Correction

- Explicitly overrides inherited white TextBlock foreground inside all three dropdowns, including selected display and popup content.
- Sets dark text and white backgrounds directly on ComboBoxItem instances.
- Retains expanded airline lookup and all existing features.


## V10.1 Dropdown Contrast and Airline Lookup

- Shared high-contrast ComboBox style for Tracking and Settings, with dark text on light backgrounds and highlighted popup items.
- Extended offline airline-prefix lookup with more international, US, and cargo operators, using FAA/ICAO designator references.
- Names are inferred from callsigns and not verified aircraft operators. Unknown remains the fallback.
- No changes to the six-project architecture, polling intervals, or saved settings.
- Windows compilation and runtime appearance still require testing.


## V10 Aviation Enhancements

- Local callsign-prefix lookup for a curated set of airlines. Labels are inferred and may be incorrect; unknown callsigns remain visible.
- Tracking aircraft list now shows operator (when inferred), callsign, distance, altitude, speed, and heading.
- Sort by nearest, highest altitude, or fastest; filter by recognized operator or other/unknown.
- No airline logos or commercial/private classification in this release. Interactive map remains on backlog.
- No extra network requests for airline identification. Six-project architecture and V9.2 widgets preserved.
- Windows compilation and live API behavior not verified in this environment.


## V9.2 Overview Layout

- Edit Layout button on Overview enables touch-friendly left/right reordering.
- Save Layout persists widget order in existing JSON settings.
- Preserves V9.1 offline weather symbols and V9 LOCAL features.
- Drag and drop and resizing remain future enhancements.
- Windows compilation and runtime not verified in this environment.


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


## V10.1.2
- Removed the implicit global TextBlock foreground override that forced ComboBox display text white; window content inherits white while dropdowns use dark text.
- Settings displays version 10.1.2. JSON writes LastSavedByVersion on each save; SchemaVersion remains independent.

## V11.0 Interactive aircraft map (preview)
The Tracking tab includes an interactive Leaflet/OpenStreetMap map with heading-oriented aircraft markers, hover/tap popups, selected-aircraft detail text, zoom and pan, and the original list below. It requires internet access for Leaflet assets and map tiles. OpenStreetMap attribution is displayed on the map. Map markers use the same 5-minute OpenSky snapshots as the list. Map/list synchronized highlighting is not yet implemented. Map visibility is a session toggle. The legacy WPF WebBrowser engine may not support modern Leaflet JavaScript on every Windows configuration; this preview is untested on Windows. WebView2 is recommended for the production implementation.

## V11.0.2
Guards legacy WebBrowser navigation against COMException 0x800700AA (resource in use), schedules navigation on dispatcher, and avoids duplicate HTML navigation. This prevents the observed crash but does not guarantee that Leaflet renders in the legacy browser; migration to WebView2 is still required.

## V11.0.3: WebView2 migration
Replaced the legacy WPF WebBrowser with Microsoft Edge WebView2. NuGet restore requires internet access; Microsoft Edge WebView2 Runtime is required on the target Windows machine. Markers communicate selection using WebView2 postMessage. The map still loads Leaflet from a CDN and OpenStreetMap tiles online. The map/list selection synchronization remains future work.

## V11.0.4: Compliant map tiles
Removed requests to the OpenStreetMap Foundation public tile servers, which rejected our embedded local map. Uses CARTO Voyager tiles only after a user provides their own CARTO Basemaps API key in Settings. Without a key, aircraft markers and radius appear over a plain background; no blocked tile images or unauthorized provider requests. Obtain a key from https://carto.com/basemaps/apikey/ and retain visible OSM/CARTO attribution. The key is stored in local settings.json (treat it as sensitive).

### V11.1 Aviation Polish
- The aircraft list is now a touch-friendly selectable list. Selecting a map marker highlights the corresponding list entry; selecting a list entry opens its map popup.
- Map visibility is saved as `Tracking.ShowAircraftMap` in settings.json, default on for older settings.
- CENTER MAP restores the selected location and configured-radius zoom.
- Aircraft refreshes update markers without recreating the map, preserving zoom/pan. Changing the location, radius or CARTO key intentionally reloads the map.
- Version and LastSavedByVersion updated to 11.1.0.
- No changes to the six-project architecture or CARTO tile provider.
- Windows compilation and touch testing are still required.

### V11.1.1 Aircraft diagnostics
- Shows connecting, disabled, HTTP error, and stale-data states rather than waiting indefinitely when the provider reports a failure.
- Adds a 20-second timeout to OpenSky requests and identifies HTTP failures (including rate limiting).
- Does not change CARTO map tiles, list selection, or polling interval.
- If the app still waits indefinitely, check whether location resolution succeeded and whether aircraft tracking is enabled.

### V12 Markets
- New MARKETS tab: FMP stock and index quotes, CoinGecko crypto prices, configurable comma-separated watchlists.
- Both services require your own API keys in Settings. Empty keys show configuration prompts, not fabricated prices.
- Market polling every 60 minutes; provider limits, licensing and coverage apply. Index symbols may not be available on the free FMP plan.
- Optional Stocks and Bitcoin Overview widgets default off. Prices may be delayed and are not trading advice.
- Keys saved in local settings JSON; do not share this file.
- Source: https://site.financialmodelingprep.com/how-to/five-key-steps-to-integrate-fmp-apis-without-writing-a-single-line-of-code ; https://docs.coingecko.com/demo/reference/simple-price
