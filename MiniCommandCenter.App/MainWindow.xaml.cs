using System.Diagnostics;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MiniCommandCenter.Core;
using MiniCommandCenter.Infrastructure;
using MiniCommandCenter.Modules;
namespace MiniCommandCenter;
public partial class MainWindow : Window
{
 private readonly SettingsStore store=new();
 private readonly AppLog log=new();
 private readonly HttpClient http=new(){Timeout=TimeSpan.FromSeconds(12)};
 private readonly LocationService locations;
 private readonly MainViewModel vm;
 private AppSettings settings;
 private PlaceInfo? place;
 private TimeZoneInfo clockZone=TimeZoneInfo.Local;
 private ProviderScheduler<SystemInfo>? systemScheduler;
 private ProviderScheduler<WeatherInfo>? weatherScheduler;
 private readonly DispatcherTimer clockTimer=new();
 private CancellationTokenSource? locationCts;
 private SystemInfo? latestSystem;
 private WeatherInfo? latestWeather;
 private WindowState oldState;
 private WindowStyle oldStyle;
 private ResizeMode oldResize;
 private bool fullscreen;
 public MainWindow()
 {
  InitializeComponent();settings=store.Load();locations=new LocationService(http);vm=new MainViewModel(settings);DataContext=vm;
  LoadSettingsControls();clockTimer.Tick+=(_,_)=>UpdateClock();ConfigureClock();clockTimer.Start();UpdateClock();
  Loaded+=async (_,_)=>{ ApplyModules();await ResolveLocationAsync();if(settings.General.StartFullscreen) ToggleFullscreen(); };
  Closed+=(_,_)=>{clockTimer.Stop();locationCts?.Cancel();systemScheduler?.Dispose();weatherScheduler?.Dispose();http.Dispose();};
 }
 private void ConfigureClock()=>clockTimer.Interval=TimeSpan.FromSeconds(settings.General.ShowSeconds?1:30);
 private void UpdateClock()
 {
  var now=TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,clockZone);
  vm.Update("Clock",now.ToString(settings.General.ShowSeconds?"h:mm:ss tt":"h:mm tt"),now.ToString("ddd, MMM d, yyyy"));
 }
 private void LoadSettingsControls()
 {
  SecondsCheck.IsChecked=settings.General.ShowSeconds;FullscreenCheck.IsChecked=settings.General.StartFullscreen;
  ZipOverrideCheck.IsChecked=settings.Location.UseZipOverride;ZipBox.Text=settings.Location.ZipCode;ZipChanged(this,new RoutedEventArgs());
  SystemModuleCheck.IsChecked=settings.Enabled("System");WeatherModuleCheck.IsChecked=settings.Enabled("Weather");
  ClockWidgetCheck.IsChecked=HasWidget("Clock");WeatherWidgetCheck.IsChecked=HasWidget("Weather");CpuWidgetCheck.IsChecked=HasWidget("CPU");MemoryWidgetCheck.IsChecked=HasWidget("Memory");NetworkWidgetCheck.IsChecked=HasWidget("Network");
 }
 private bool HasWidget(string id)=>settings.Dashboard.Widgets.Contains(id,StringComparer.OrdinalIgnoreCase);
 private void ZipChanged(object sender,RoutedEventArgs e) { if(ZipBox is not null && ZipOverrideCheck is not null) ZipBox.IsEnabled=ZipOverrideCheck.IsChecked==true; }
 private async void Save_Click(object sender,RoutedEventArgs e)
 {
  var next=AppSettings.Defaults();next.General.ShowSeconds=SecondsCheck.IsChecked==true;next.General.StartFullscreen=FullscreenCheck.IsChecked==true;
  next.Location.UseZipOverride=ZipOverrideCheck.IsChecked==true;next.Location.ZipCode=ZipBox.Text.Trim();
  if(next.Location.UseZipOverride && !SettingsStore.ValidZip(next.Location.ZipCode)) {SettingsMessage.Text="ZIP must be exactly five digits.";return;}
  next.Modules["System"].Enabled=SystemModuleCheck.IsChecked==true;next.Modules["Weather"].Enabled=WeatherModuleCheck.IsChecked==true;
  next.Dashboard.Widgets.Clear();
  foreach(var (id,enabled) in new[]{("Clock",ClockWidgetCheck.IsChecked==true),("Weather",WeatherWidgetCheck.IsChecked==true),("CPU",CpuWidgetCheck.IsChecked==true),("Memory",MemoryWidgetCheck.IsChecked==true),("Network",NetworkWidgetCheck.IsChecked==true)}) if(enabled)next.Dashboard.Widgets.Add(id);
  try {store.Save(next);}catch(Exception ex){SettingsMessage.Text="Save failed: "+ex.Message;log.Write("Settings",ex.Message);return;}
  bool locationChanged=next.Location.UseZipOverride!=settings.Location.UseZipOverride || next.Location.ZipCode!=settings.Location.ZipCode;
  settings=next;vm.ApplySettings(settings);ConfigureClock();UpdateClock();ApplyModules();RenderCached();
  SettingsMessage.Text="Saved locally. Settings applied.";
  if(locationChanged) await ResolveLocationAsync();
 }
 private void ApplyModules()
 {
  systemScheduler?.Stop();weatherScheduler?.Stop();
  if(settings.Enabled("System"))
  {
   systemScheduler??=new ProviderScheduler<SystemInfo>(new SystemProvider(),snap=>Dispatcher.InvokeAsync(()=>OnSystem(snap)));
   systemScheduler.Start();
  }
  if(settings.Enabled("Weather") && place is not null) StartWeather();
 }
 private void StartWeather()
 {
  weatherScheduler?.Stop();
  weatherScheduler=new ProviderScheduler<WeatherInfo>(new WeatherProvider(http,()=>place),snap=>Dispatcher.InvokeAsync(()=>OnWeather(snap)));
  weatherScheduler.Start();
 }
 private async Task ResolveLocationAsync()
 {
  locationCts?.Cancel();locationCts=new CancellationTokenSource();var token=locationCts.Token;
  weatherScheduler?.Stop();place=null;latestWeather=null;clockZone=TimeZoneInfo.Local;UpdateClock();
  vm.Update("Weather","Locating...");EnvironmentDetails.Text="Resolving location...";
  try
  {
   var found=await locations.ResolveAsync(settings.Location,token);
   if(token.IsCancellationRequested)return;
   place=found;ApplyZone(found.TimeZoneId);UpdateClock();
   EnvironmentDetails.Text=found.Label+"\nWeather loading...";
   if(settings.Enabled("Weather"))StartWeather();
  }
  catch(OperationCanceledException) when(token.IsCancellationRequested) { }
  catch(Exception ex) {if(token.IsCancellationRequested)return;log.Write("Location",ex.Message);vm.Update("Weather","Unavailable","Location lookup failed");EnvironmentDetails.Text="Location unavailable: "+ex.Message;}
 }
 private void ApplyZone(string? id)
 {
  if(string.IsNullOrWhiteSpace(id))return;
  try {clockZone=TimeZoneInfo.FindSystemTimeZoneById(id);UpdateClock();}
  catch(TimeZoneNotFoundException) {log.Write("TimeZone","Unknown zone: "+id);}
  catch(InvalidTimeZoneException) {log.Write("TimeZone","Invalid zone: "+id);}
 }
 private void OnSystem(Snapshot<SystemInfo> snap)
 {
  if(!settings.Enabled("System"))return;
  if(snap.Data is not null)latestSystem=snap.Data;
  if(snap.Status!=DataStatus.Available)log.Write("System",snap.Error??"stale");
  RenderCached();
 }
 private void OnWeather(Snapshot<WeatherInfo> snap)
 {
  if(!settings.Enabled("Weather"))return;
  if(snap.Data is not null)latestWeather=snap.Data;
  if(snap.Status!=DataStatus.Available)log.Write("Weather",snap.Error??"stale");
  if(latestWeather is not null)ApplyZone(latestWeather.TimeZoneId);
  RenderCached();
 }
 private void RenderCached()
 {
  if(latestSystem is not null)
  {
   var s=latestSystem;
   vm.Update("CPU",$"{s.CpuPercent:0}%");vm.Update("Memory",$"{s.UsedRamGb:0.0}/{s.TotalRamGb:0.0} GB");vm.Update("Network",s.Network);
   SystemDetails.Text=$"CPU: {s.CpuPercent:0}%\nRAM: {s.UsedRamGb:0.0}/{s.TotalRamGb:0.0} GB\nSystem drive: {s.UsedDiskGb:0.0}/{s.TotalDiskGb:0.0} GB\nNetwork: {s.Network}\nUptime: {s.Uptime:dd\\.hh\\:mm\\:ss}";
  }
  if(latestWeather is not null)
  {
   var w=latestWeather;
   vm.Update("Weather",$"{w.TemperatureF:0}°F",w.Condition+" · Feels "+w.FeelsLikeF.ToString("0")+"°F");
   EnvironmentDetails.Text=$"{place?.Label ?? "Unknown"}\n{w.TemperatureF:0}°F · {w.Condition}\nFeels like {w.FeelsLikeF:0}°F";
  }
 }
 private void ShowPage(ScrollViewer page) {foreach(var p in new[]{OverviewPage,SystemsPage,EnvironmentPage,SettingsPage,LaunchPage})p.Visibility=p==page?Visibility.Visible:Visibility.Collapsed;}
 private void Overview_Click(object sender,RoutedEventArgs e)=>ShowPage(OverviewPage);
 private void Systems_Click(object sender,RoutedEventArgs e)=>ShowPage(SystemsPage);
 private void Environment_Click(object sender,RoutedEventArgs e)=>ShowPage(EnvironmentPage);
 private void Settings_Click(object sender,RoutedEventArgs e)=>ShowPage(SettingsPage);
 private void Launch_Click(object sender,RoutedEventArgs e)=>ShowPage(LaunchPage);
 private void Launch(string target) {try {Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}catch(Exception ex){MessageBox.Show(ex.Message,"Launch error");}}
 private void Browser_Click(object sender,RoutedEventArgs e)=>Launch("https://www.bing.com");
 private void Files_Click(object sender,RoutedEventArgs e)=>Launch("explorer.exe");
 private void Calculator_Click(object sender,RoutedEventArgs e)=>Launch("calc.exe");
 private void WinSettings_Click(object sender,RoutedEventArgs e)=>Launch("ms-settings:");
 private void Terminal_Click(object sender,RoutedEventArgs e)=>Launch("cmd.exe");
 private void Notepad_Click(object sender,RoutedEventArgs e)=>Launch("notepad.exe");
 private void Fullscreen_Click(object sender,RoutedEventArgs e)=>ToggleFullscreen();
 private void ToggleFullscreen()
 {
  if(!fullscreen){oldState=WindowState;oldStyle=WindowStyle;oldResize=ResizeMode;WindowState=WindowState.Normal;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;WindowState=WindowState.Maximized;}
  else {WindowState=WindowState.Normal;WindowStyle=oldStyle;ResizeMode=oldResize;WindowState=oldState;}
  fullscreen=!fullscreen;
 }
}
