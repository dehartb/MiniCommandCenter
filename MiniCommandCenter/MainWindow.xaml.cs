using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
namespace MiniCommandCenter;
public partial class MainWindow : Window
{
 private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2) };
 private readonly DispatcherTimer weatherTimer = new() { Interval = TimeSpan.FromMinutes(15) };
 private static readonly HttpClient weatherClient = new() { Timeout = TimeSpan.FromSeconds(12) };
 private bool weatherBusy;
 private ulong prevIdle, prevKernel, prevUser;
 private bool sampled, fullscreen;
 private WindowState oldState;
 private WindowStyle oldStyle;
 private ResizeMode oldResize;
 [StructLayout(LayoutKind.Sequential)] private struct FileTime { public uint Low, High; public ulong Value => ((ulong)High << 32) | Low; }
 [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);
 [StructLayout(LayoutKind.Sequential)] private struct MemoryStatus { public uint Length, Load; public ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile, TotalVirtual, AvailableVirtual, AvailableExtendedVirtual; }
 [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
 public MainWindow() { InitializeComponent(); timer.Tick += (_, _) => Refresh(); timer.Start(); Refresh();
  weatherTimer.Tick += async (_, _) => await RefreshWeatherAsync();
  weatherTimer.Start();
  Loaded += async (_, _) => await RefreshWeatherAsync();
  Closed += (_, _) => { timer.Stop(); weatherTimer.Stop(); }; }
 private void Refresh()
 {
  ClockText.Text = DateTime.Now.ToString("h:mm:ss tt"); DateText.Text = DateTime.Now.ToString("dddd, MMMM d, yyyy");
  try {
   if (GetSystemTimes(out var idle, out var kernel, out var user)) {
    if (sampled) { ulong delta = kernel.Value - prevKernel + user.Value - prevUser; ulong idleDelta = idle.Value - prevIdle; double load = delta == 0 ? 0 : Math.Clamp(100.0 * (delta - Math.Min(delta, idleDelta)) / delta, 0, 100); CpuText.Text = $"{load:0}%"; CpuBar.Value = load; }
    else CpuText.Text = "Sampling...";
    prevIdle = idle.Value; prevKernel = kernel.Value; prevUser = user.Value; sampled = true;
   }
   var mem = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
   if (GlobalMemoryStatusEx(ref mem) && mem.TotalPhysical > 0) { RamText.Text = $"{(mem.TotalPhysical - mem.AvailablePhysical) / 1073741824.0:0.0}/{mem.TotalPhysical / 1073741824.0:0.0} GB"; RamBar.Value = mem.Load; }
   var drive = DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady && d.Name.Equals(Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase));
   DiskText.Text = drive is null ? "System drive: unavailable" : $"System drive: {(drive.TotalSize - drive.AvailableFreeSpace) / 1073741824.0:0.0} / {drive.TotalSize / 1073741824.0:0.0} GB used";
   bool connected = NetworkInterface.GetAllNetworkInterfaces().Any(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel);
   NetworkText.Text = connected ? "Network adapter: connected" : "Network adapter: disconnected";
   UptimeText.Text = $"Uptime: {TimeSpan.FromMilliseconds(Environment.TickCount64):dd\\.hh\\:mm\\:ss}";
  } catch (Exception ex) { NetworkText.Text = "Telemetry unavailable: " + ex.Message; }
 }
 private async System.Threading.Tasks.Task RefreshWeatherAsync()
 {
  if (weatherBusy) return;
  weatherBusy = true;
  try
  {
   // Clearwater, Florida. Change latitude/longitude to customize location.
   const string url = "https://api.open-meteo.com/v1/forecast?latitude=27.9659&longitude=-82.8001&current=temperature_2m,apparent_temperature,weather_code&temperature_unit=fahrenheit&timezone=America%2FNew_York&forecast_days=1";
   using var response = await weatherClient.GetAsync(url);
   response.EnsureSuccessStatusCode();
   using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
   var current = json.RootElement.GetProperty("current");
   double temperature = current.GetProperty("temperature_2m").GetDouble();
   double feels = current.GetProperty("apparent_temperature").GetDouble();
   int code = current.GetProperty("weather_code").GetInt32();
   WeatherTempText.Text = $"{temperature:0}°F";
   WeatherConditionText.Text = WeatherDescription(code);
   WeatherFeelsText.Text = $"Feels like {feels:0}°F";
  }
  catch (Exception)
  {
   WeatherConditionText.Text = "Weather unavailable";
   WeatherFeelsText.Text = "Check internet connection";
  }
  finally { weatherBusy = false; }
 }
 private static string WeatherDescription(int code) => code switch
 {
  0 => "Clear sky", 1 => "Mainly clear", 2 => "Partly cloudy", 3 => "Overcast",
  45 or 48 => "Fog", 51 or 53 or 55 => "Drizzle", 56 or 57 => "Freezing drizzle",
  61 or 63 or 65 => "Rain", 66 or 67 => "Freezing rain", 71 or 73 or 75 or 77 => "Snow",
  80 or 81 or 82 => "Rain showers", 85 or 86 => "Snow showers",
  95 or 96 or 99 => "Thunderstorm", _ => "Conditions unknown"
 };
 private void Launch(string target) { try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); } catch (Exception ex) { MessageBox.Show(ex.Message, "Launch error"); } }
 private void Browser_Click(object sender, RoutedEventArgs e) => Launch("https://www.bing.com");
 private void Files_Click(object sender, RoutedEventArgs e) => Launch("explorer.exe");
 private void Calculator_Click(object sender, RoutedEventArgs e) => Launch("calc.exe");
 private void Settings_Click(object sender, RoutedEventArgs e) => Launch("ms-settings:");
 private void Terminal_Click(object sender, RoutedEventArgs e) => Launch("cmd.exe");
 private void Notepad_Click(object sender, RoutedEventArgs e) => Launch("notepad.exe");
 private void Fullscreen_Click(object sender, RoutedEventArgs e) { if (!fullscreen) { oldState = WindowState; oldStyle = WindowStyle; oldResize = ResizeMode; WindowState = WindowState.Normal; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; WindowState = WindowState.Maximized; } else { WindowState = WindowState.Normal; WindowStyle = oldStyle; ResizeMode = oldResize; WindowState = oldState; } fullscreen = !fullscreen; ((System.Windows.Controls.Button)sender).Content = fullscreen ? "EXIT FULLSCREEN" : "FULLSCREEN"; }
}
