# Mini Command Center - Readability Update
Open MiniCommandCenter.sln in Visual Studio with the .NET 10 SDK and .NET desktop development workload, then press F5.

Updates: soft-white semibold body text, bold buttons and clock, dark touch-sized tabs with cyan selected state, lighter secondary labels. Includes clock, CPU/RAM/storage, network adapter status, uptime and quick launch. Refreshes every 2 seconds.

Network adapter status does not verify internet connectivity. This WPF project was not compiled in this Linux environment.

## Weather (Version 3)
- Open-Meteo current weather for Clearwater, FL (approximate city coordinates), in Fahrenheit.
- Shows temperature, conditions, and feels-like beside the clock.
- Fetches on launch and every 15 minutes; internet access required.
- No API key; intended for non-commercial personal use. Check Open-Meteo terms for other uses.
- To change city, edit the coordinates in `RefreshWeatherAsync` in `MainWindow.xaml.cs` and update the location label in XAML.
- Weather data attribution: Open-Meteo (https://open-meteo.com/), CC BY 4.0.
