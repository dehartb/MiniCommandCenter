using System.Text.Json;
using System.Windows.Navigation;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MiniCommandCenter.Core;
using MiniCommandCenter.Infrastructure;
using MiniCommandCenter.Modules;
namespace MiniCommandCenter;
public partial class MainWindow:Window
{
 private readonly SettingsStore store=new();private AppSettings settings;
 private readonly HttpClient http=new(){Timeout=TimeSpan.FromSeconds(12)};
 private readonly LocationService locationService;private readonly DisplayAwake awake=new();private readonly ScreensaverGuard screensaver=new();private readonly DashboardVM dashboard;
 private readonly DispatcherTimer clockTimer=new();private CancellationTokenSource locationCts=new();
 private Scheduler<SystemInfo>? sys;private Scheduler<NetworkInfo>? net;private Scheduler<LatencyInfo>? latency;private Scheduler<WeatherInfo>? weather;private Scheduler<AirQualityInfo>? air;private Scheduler<LocalInfo>? local;private Scheduler<AircraftInfo>? aircraft;private Scheduler<IssInfo>? iss;private Scheduler<MarketInfo>? markets;
 private LocationInfo? place;private TimeZoneInfo zone=TimeZoneInfo.Local;
 private SystemInfo? lastSys;private NetworkInfo? lastNet;private LatencyInfo? lastLatency;private WeatherInfo? lastWeather;private AirQualityInfo? lastAir;private LocalInfo? lastLocal;private AircraftInfo? lastAircraft;private IssInfo? lastIss;private MarketInfo? lastMarkets;
 private WindowState oldState;private WindowStyle oldStyle;private ResizeMode oldResize;private bool fullscreen;
 public MainWindow()
 {
  InitializeComponent();settings=store.Load();locationService=new(http);dashboard=new(settings);DataContext=dashboard;LoadControls();
  clockTimer.Tick+=(_,_)=>UpdateClock();SetClockInterval();clockTimer.Start();UpdateClock();
  Loaded+=async (_,_)=>{ApplyModules();awake.Set(settings.General.KeepDisplayAwake);screensaver.Set(settings.General.PreventScreensaver);await ResolveLocation();if(settings.General.StartFullscreen)ToggleFullscreen();};
  Closed+=(_,_)=>{clockTimer.Stop();sys?.Dispose();net?.Dispose();latency?.Dispose();weather?.Dispose();air?.Dispose();aircraft?.Dispose();iss?.Dispose();markets?.Dispose();local?.Dispose();locationCts.Cancel();awake.Set(false);screensaver.Dispose();http.Dispose();};
 }
 private void LoadControls()
 {
  SecondsCheck.IsChecked=settings.General.ShowSeconds;FullscreenCheck.IsChecked=settings.General.StartFullscreen;AwakeCheck.IsChecked=settings.General.KeepDisplayAwake;ScreensaverCheck.IsChecked=settings.General.PreventScreensaver;
  ZipCheck.IsChecked=settings.Location.UseZipOverride;ZipBox.Text=settings.Location.ZipCode;ZipChanged(this,new RoutedEventArgs());
  SystemCheck.IsChecked=settings.Enabled("System");WeatherCheck.IsChecked=settings.Enabled("Weather");NetworkCheck.IsChecked=settings.Enabled("Network");
  ShowAircraftMap.IsChecked=settings.Tracking.ShowAircraftMap;CartoKeyBox.Text=settings.Tracking.CartoApiKey;AircraftCheck.IsChecked=settings.Tracking.EnableAircraft;IssCheck.IsChecked=settings.Tracking.EnableIss;RadiusBox.SelectedIndex=settings.Tracking.RadiusMiles==25?0:settings.Tracking.RadiusMiles==100?2:1;
  MarketsCheck.IsChecked=settings.Markets.Enabled;FmpKeyBox.Text=settings.Markets.FmpApiKey;CoinKeyBox.Text=settings.Markets.CoinGeckoApiKey;StockSymbolsBox.Text=settings.Markets.Symbols;IndexSymbolsBox.Text=settings.Markets.IndexSymbols;CryptoIdsBox.Text=settings.Markets.CryptoIds;
    PingCheck.IsChecked=settings.Network.EnableLatency;PingBox.Text=settings.Network.PingTarget;
  foreach(var (id,check) in WidgetChecks())check.IsChecked=settings.Dashboard.Widgets.Contains(id,StringComparer.OrdinalIgnoreCase);
 }
 private (string,CheckBox)[] WidgetChecks()=>[("Clock",ClockWidget),("Weather",WeatherWidget),("Humidity",HumidityWidget),("Wind",WindWidget),("UV",UvWidget),("AQI",AqiWidget),("LocalTraffic",LocalTrafficWidget),("LocalAlerts",LocalAlertsWidget),("LocalQuakes",LocalQuakesWidget),("Markets",MarketsWidget),("Bitcoin",BitcoinWidget),("Aircraft",AircraftWidget),("ISS",IssWidget),("CPU",CpuWidget),("Memory",MemoryWidget),("Network",NetworkWidget),("Traffic",TrafficWidget),("Latency",LatencyWidget)];
 private void ZipChanged(object sender,RoutedEventArgs e){if(ZipBox!=null&&ZipCheck!=null)ZipBox.IsEnabled=ZipCheck.IsChecked==true;}
 private void SetClockInterval()=>clockTimer.Interval=TimeSpan.FromSeconds(settings.General.ShowSeconds?1:30);
 private void UpdateClock(){var now=TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,zone);dashboard.Update("Clock",now.ToString(settings.General.ShowSeconds?"h:mm:ss tt":"h:mm tt"),now.ToString("ddd, MMM d, yyyy"));}
 private void ApplyZone(string? id){if(string.IsNullOrWhiteSpace(id))return;try{zone=TimeZoneInfo.FindSystemTimeZoneById(id);UpdateClock();}catch(TimeZoneNotFoundException){}catch(InvalidTimeZoneException){}}
 private void ApplyModules()
 {
  sys?.Stop();net?.Stop();latency?.Stop();weather?.Stop();air?.Stop();aircraft?.Stop();iss?.Stop();markets?.Stop();local?.Stop();
  if(settings.Enabled("System")){sys??=new(new SystemProvider(),s=>Dispatcher.InvokeAsync(()=>OnSystem(s)));sys.Start();}
  if(settings.Enabled("Network"))
  {
   net??=new(new NetworkProvider(),s=>Dispatcher.InvokeAsync(()=>OnNetwork(s)));net.Start();
   if(settings.Network.EnableLatency){latency=new(new LatencyProvider(()=>settings.Network.PingTarget),s=>Dispatcher.InvokeAsync(()=>OnLatency(s)));latency.Start();}
  }
  if(settings.Enabled("Weather")&&place!=null)StartWeather();
  if(place!=null){StartTracking();StartLocal();}
    if(settings.Markets.Enabled){markets=new(new MarketProvider(http,()=>settings.Markets),v=>Dispatcher.InvokeAsync(()=>OnMarkets(v)));markets.Start();}else{IndexDetails.Text=StockDetails.Text=CryptoDetails.Text="Market tracking disabled in Settings.";}
 }
 private void StartWeather(){weather?.Stop();air?.Stop();weather=new(new WeatherProvider(http,()=>place),s=>Dispatcher.InvokeAsync(()=>OnWeather(s)));weather.Start();air=new(new AirQualityProvider(http,()=>place),s=>Dispatcher.InvokeAsync(()=>OnAir(s)));air.Start();}
 private void StartLocal(){local?.Stop();if(place==null)return;local=new(new LocalProvider(http,()=>place),s=>Dispatcher.InvokeAsync(()=>OnLocal(s)));local.Start();}
 private void OnLocal(Snapshot<LocalInfo> snapshot){if(snapshot.Data is { } l){lastLocal=l;Render();}else{LocalTrafficDetails.Text=LocalAlertDetails.Text=LocalQuakeDetails.Text="Local data unavailable: "+(snapshot.Error??"Unknown error");}}
 private void StartTracking()
 {
  aircraft?.Stop();iss?.Stop();
  if(place==null)return;
  if(settings.Tracking.EnableAircraft){AircraftDetails.Text="Connecting to aircraft provider...";aircraft=new(new AircraftProvider(http,()=>place,()=>settings.Tracking.RadiusMiles),s=>Dispatcher.InvokeAsync(()=>OnAircraft(s)));aircraft.Start();}
  else AircraftDetails.Text="Aircraft tracking disabled in Settings.";
  if(settings.Tracking.EnableIss){iss=new(new IssProvider(http,()=>place),s=>Dispatcher.InvokeAsync(()=>OnIss(s)));iss.Start();}
 }
 private void OnAircraft(Snapshot<AircraftInfo> snapshot)
 {
  if(snapshot.Data is { } a){lastAircraft=a;Render();if(snapshot.Status!=DataStatus.Available)AircraftDetails.Text+="\nLast update failed: "+(snapshot.Error??"Unknown error");}
  else AircraftDetails.Text="Aircraft request failed: "+(snapshot.Error??"Unknown error");
 }
 private void OnMarkets(Snapshot<MarketInfo> snapshot)
   {
    if(snapshot.Data is { } m){lastMarkets=m;RenderMarkets();}
    else IndexDetails.Text=StockDetails.Text=CryptoDetails.Text="Market data unavailable: "+(snapshot.Error??"Unknown error");
   }
   private void RenderMarkets()
   {
    if(lastMarkets is not { } m)return;
    static string Format(IEnumerable<MarketQuote> items,string empty)=>items.Any()?string.Join("\n",items.Select(q=>$"{q.Symbol}: {(q.Price is double p?p.ToString("N2",CultureInfo.InvariantCulture):"N/A")}  {(q.ChangePercent is double c?$"{c:+0.##;-0.##;0}%":"")}")):empty;
    IndexDetails.Text=Format(m.Indices,m.StockStatus);
    StockDetails.Text=Format(m.Stocks,m.StockStatus);
    CryptoDetails.Text=Format(m.Crypto,m.CryptoStatus);
    dashboard.Update("Markets",m.Stocks.Count.ToString(),"Stock quotes available");
    var btc=m.Crypto.FirstOrDefault(x=>x.Symbol=="BITCOIN");
    dashboard.Update("Bitcoin",btc?.Price is double v?$"${v:N0}":"N/A",btc?.ChangePercent is double c?$"24h {c:+0.##;-0.##;0}%":"CoinGecko");
   }
   private void OnIss(Snapshot<IssInfo> snapshot)
 {
  if(snapshot.Data is { } i){lastIss=i;Render();}
  else IssDetails.Text="ISS unavailable: "+(snapshot.Error??"Unknown error");
 }
 private async Task ResolveLocation()
 {
  locationCts.Cancel();locationCts=new();var token=locationCts.Token;weather?.Stop();air?.Stop();aircraft?.Stop();iss?.Stop();markets?.Stop();local?.Stop();lastLocal=null;lastWeather=null;lastAir=null;lastAircraft=null;lastIss=null;place=null;zone=TimeZoneInfo.Local;UpdateClock();dashboard.Update("Weather","Locating...");
  try{var result=await locationService.Resolve(settings.Location,token);if(token.IsCancellationRequested)return;place=result;ApplyZone(result.Zone);EnvironmentDetails.Text=result.Name+"\nLoading weather...";if(settings.Enabled("Weather"))StartWeather();StartTracking();StartLocal();}
  catch(OperationCanceledException)when(token.IsCancellationRequested){}catch(Exception ex){if(!token.IsCancellationRequested){dashboard.Update("Weather","Unavailable");EnvironmentDetails.Text="Location unavailable: "+ex.Message;}}
 }
 private void OnSystem(Snapshot<SystemInfo> s){if(!settings.Enabled("System"))return;if(s.Data!=null)lastSys=s.Data;Render();}
 private void OnNetwork(Snapshot<NetworkInfo> s){if(!settings.Enabled("Network"))return;if(s.Data!=null)lastNet=s.Data;Render();}
 private void OnLatency(Snapshot<LatencyInfo> s){if(!settings.Enabled("Network"))return;if(s.Data!=null)lastLatency=s.Data;Render();}
 private void OnWeather(Snapshot<WeatherInfo> s){if(!settings.Enabled("Weather"))return;if(s.Data!=null){lastWeather=s.Data;ApplyZone(s.Data.Zone);}Render();}
 private void OnAir(Snapshot<AirQualityInfo> s){if(!settings.Enabled("Weather"))return;if(s.Data!=null)lastAir=s.Data;Render();}
 private static string FormatHour(string iso)
 {
  return DateTime.TryParseExact(iso,"yyyy-MM-dd'T'HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out var time)
   ?time.ToString("h tt",CultureInfo.GetCultureInfo("en-US"))
   :iso;
 }
 private static string FormatDay(string iso)
 {
  return DateTime.TryParseExact(iso,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)
   ?date.ToString("ddd, MMM d",CultureInfo.GetCultureInfo("en-US"))
   :iso;
 }
 private static string FormatLocalTime(string iso)
 {
  return DateTime.TryParseExact(iso,"yyyy-MM-dd'T'HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out var time)
   ?time.ToString("h:mm tt",CultureInfo.GetCultureInfo("en-US"))
   :iso;
 }
 private static string Fmt(double? value,string suffix)=>value is double v?$"{v:0.#}{suffix}":"Unavailable";
 private void Render()
 {
  if (lastSys is { } a)
  {
   string uptime = $"{(int)a.Uptime.TotalDays}d {a.Uptime.Hours}h {a.Uptime.Minutes}m";
   dashboard.Update("CPU", $"{a.Cpu:0}%");
   dashboard.Update("Memory", $"{a.UsedRam:0.0}/{a.TotalRam:0.0} GB");
   SystemDetails.Text = $"CPU: {a.Cpu:0}%\nLogical processors: {Environment.ProcessorCount}\nRAM: {a.UsedRam:0.0}/{a.TotalRam:0.0} GB\nRAM available: {Math.Max(0,a.TotalRam-a.UsedRam):0.0} GB\nSystem drive: {a.UsedDisk:0.0}/{a.TotalDisk:0.0} GB\nDrive free: {Math.Max(0,a.TotalDisk-a.UsedDisk):0.0} GB\nUptime: {uptime}";
  }
  if(lastLocal is { } loc){dashboard.Update("LocalTraffic",loc.Traffic,"FL511");dashboard.Update("LocalAlerts",loc.Alerts,"NWS");dashboard.Update("LocalQuakes",loc.Earthquakes,"USGS, 250 mi");LocalTrafficDetails.Text=loc.TrafficDetail;LocalAlertDetails.Text=loc.AlertDetail;LocalQuakeDetails.Text=loc.EarthquakeDetail;}
  if(lastNet is { } n){dashboard.Update("Network",n.Type,n.Ip);dashboard.Update("Traffic",$"{n.DownMbps:0.00} Mbps",$"Up {n.UpMbps:0.00} Mbps");StatusText.Text=n.Type=="Offline"?"NETWORK OFFLINE":"SYSTEM ONLINE";NetworkDetails.Text=$"Adapter: {n.Adapter}\nType: {n.Type}\nIPv4: {n.Ip}\nGateway: {n.Gateway}\nLink: {n.LinkMbps:0} Mbps\nWi-Fi: {n.WifiSignal}\nDownload: {n.DownMbps:0.000} Mbps\nUpload: {n.UpMbps:0.000} Mbps\nPing: {lastLatency?.Result??"Pending"}";}
  if(lastLatency is { } l){dashboard.Update("Latency",l.Result,l.Target);if(lastNet!=null)NetworkDetails.Text+="\nLatency: "+l.Result;}
  if(lastWeather is { } w){dashboard.Update("Weather",$"{w.Temp:0}°F",w.Condition+$" · Feels {w.Feels:0}°F");EnvironmentDetails.Text=$"{place?.Name}\n{w.Temp:0}°F · {w.Condition}\nFeels {w.Feels:0}°F";}
  if(lastWeather is { } wx)
  {
   var symbol=WeatherSymbols.For(wx.WeatherCode,wx.IsDay);CurrentWeatherIcon.Text=symbol;dashboard.UpdateIcon("Weather",symbol);
   dashboard.Update("Humidity",wx.Humidity is double h?$"{h:0}%":"N/A",wx.DewPoint is double dp?$"Dew point {dp:0}F":"");
   dashboard.Update("Wind",wx.WindMph is double wind?$"{wind:0} mph":"N/A",wx.WindDirection is double wd?$"Direction {wd:0} degrees":"");
   dashboard.Update("UV",wx.Days is {Count:>0}?$"{wx.Days[0].Uv:0.0}":"N/A","Today's forecast max");
   EnvironmentDetails.Text=$"{place?.Name}\n{wx.Temp:0}F | {wx.Condition} | Feels {wx.Feels:0}F\nHumidity: {Fmt(wx.Humidity,"%")}; Dew point: {Fmt(wx.DewPoint,"F")}\nWind: {Fmt(wx.WindMph," mph")}, direction {Fmt(wx.WindDirection," degrees")}\nPressure: {Fmt(wx.PressureHpa," hPa")}\nSunrise: {(wx.Days is {Count:>0}?FormatLocalTime(wx.Days[0].Sunrise):"N/A")}\nSunset: {(wx.Days is {Count:>0}?FormatLocalTime(wx.Days[0].Sunset):"N/A")}";
   HourlyDetails.Text=wx.Hours is {Count:>0}?string.Join("\n",wx.Hours.Select(hr=>$"{WeatherSymbols.For(hr.WeatherCode,hr.IsDay)}  {FormatHour(hr.Time)}  {hr.Temperature:0}°F | Rain {hr.PrecipitationProbability:0}%")):"Unavailable";
   DailyDetails.Text=wx.Days is {Count:>0}?string.Join("\n",wx.Days.Select(d=>$"{WeatherSymbols.For(d.WeatherCode)}  {FormatDay(d.Date)}  {d.High:0}° / {d.Low:0}°  | UV {d.Uv:0.0}")):"Unavailable";
  }
  if(lastAir is { } aq){dashboard.Update("AQI",aq.UsAqi is double aqi?$"{aqi:0}":"N/A","US AQI");AirDetails.Text=$"US AQI: {Fmt(aq.UsAqi,"")}\nPM2.5: {Fmt(aq.Pm25," ug/m3")}";}

  RenderTracking();
 }
 private void MapToggle_Changed(object sender,RoutedEventArgs e)
 {
  if(AircraftMapPanel!=null)AircraftMapPanel.Visibility=ShowAircraftMap.IsChecked==true?Visibility.Visible:Visibility.Collapsed;
  if(ShowAircraftMap?.IsChecked==true){InitializeAircraftMap();RenderAircraftMap();}
 }
 private void AircraftMap_WebMessageReceived(object? sender,Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs e)
 {
  string id=e.TryGetWebMessageAsString();
  if(lastAircraft?.Nearby.FirstOrDefault(x=>x.Icao24.Equals(id,StringComparison.OrdinalIgnoreCase)) is { } a)
   SelectAircraft(a.Icao24,false);
 }
 private string? selectedAircraftId;
 private bool suppressAircraftSelection;
 private void SelectAircraft(string id,bool notifyMap)
 {
  selectedAircraftId=id;
  var a=lastAircraft?.Nearby.FirstOrDefault(x=>x.Icao24.Equals(id,StringComparison.OrdinalIgnoreCase));
  if(a!=null)AircraftMapSelection.Text=$"Selected: {a.Callsign} | {a.DistanceMiles:0.0} mi | Alt {a.AltitudeFeet:0} ft | Speed {a.SpeedMph:0} mph";
  if(AircraftList!=null)
  {
   var item=AircraftList.Items.OfType<ListBoxItem>().FirstOrDefault(x=>x.Tag is string tag&&tag.Equals(id,StringComparison.OrdinalIgnoreCase));
   if(item!=null && !ReferenceEquals(AircraftList.SelectedItem,item))
   {
    suppressAircraftSelection=true;
    try{AircraftList.SelectedItem=item;AircraftList.ScrollIntoView(item);}finally{suppressAircraftSelection=false;}
   }
  }
  if(notifyMap&&mapReady&&mapPageLoaded&&AircraftMapBrowser.CoreWebView2!=null)
   _=AircraftMapBrowser.ExecuteScriptAsync("window.selectPlane("+JsonSerializer.Serialize(id)+");");
 }
 private void AircraftList_SelectionChanged(object sender,SelectionChangedEventArgs e)
 {
  if(suppressAircraftSelection)return;
  if(AircraftList?.SelectedItem is ListBoxItem item&&item.Tag is string id)SelectAircraft(id,true);
 }
 private void CenterMap_Click(object sender,RoutedEventArgs e)
 {
  if(mapReady&&mapPageLoaded&&AircraftMapBrowser.CoreWebView2!=null)
   _=AircraftMapBrowser.ExecuteScriptAsync("window.centerMap();");
 }
 private bool mapPageLoaded;
 private async void AircraftMap_NavigationCompleted(object sender,Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs e)
 {
  mapPageLoaded=e.IsSuccess;
  if(mapPageLoaded)await SendAircraftMapUpdateAsync();
 }
 private async Task SendAircraftMapUpdateAsync()
 {
  if(!mapReady||!mapPageLoaded||AircraftMapBrowser.CoreWebView2==null)return;
  try
  {
   await AircraftMapBrowser.ExecuteScriptAsync("window.updatePlanes("+latestAircraftMapJson+");");
   if(!string.IsNullOrEmpty(selectedAircraftId))
    await AircraftMapBrowser.ExecuteScriptAsync("window.selectPlane("+JsonSerializer.Serialize(selectedAircraftId)+");");
  }
  catch(Exception ex){AircraftMapSelection.Text="Map update unavailable: "+ex.Message;}
 }
 private string latestAircraftMapJson="[]";
 private string? lastMapIdentity;
 private bool mapReady;
 private bool mapInitializing;
 private async void InitializeAircraftMap()
 {
  if(mapReady||mapInitializing||AircraftMapBrowser==null)return;
  mapInitializing=true;
  try
  {
   await AircraftMapBrowser.EnsureCoreWebView2Async();
   AircraftMapBrowser.CoreWebView2.WebMessageReceived+=AircraftMap_WebMessageReceived;
   mapReady=true;
   RenderAircraftMap();
  }
  catch(Exception ex)
  {
   AircraftMapSelection.Text="Map unavailable: "+ex.Message;
  }
  finally {mapInitializing=false;}
 }
 private async void RenderAircraftMap()
 {
  if(AircraftMapBrowser==null||ShowAircraftMap?.IsChecked!=true||place==null)return;
  if(!mapReady){InitializeAircraftMap();return;}
  var points=(lastAircraft?.Nearby??Array.Empty<Aircraft>()).Where(a=>a.Latitude is >= -90 and <= 90 && a.Longitude is >= -180 and <= 180).Select(a=>new {
   id=a.Icao24,call=a.Callsign,lat=a.Latitude,lon=a.Longitude,heading=a.HeadingDegrees??0,
   airline=AirlineLookup.Identify(a.Callsign)??"Operator unknown",distance=a.DistanceMiles,alt=a.AltitudeFeet,speed=a.SpeedMph
  }).ToArray();
  latestAircraftMapJson=JsonSerializer.Serialize(points).Replace("<","\\u003c");
  // Only recreate the page when the location, radius or tile key changes.
  // Normal aircraft refreshes update markers in place and preserve user pan/zoom.
  string identity=JsonSerializer.Serialize(new {place.Lat,place.Lon,settings.Tracking.RadiusMiles,settings.Tracking.CartoApiKey});
  if(identity!=lastMapIdentity)
  {
   mapPageLoaded=false;
   try
   {
    AircraftMapBrowser.NavigateToString(AircraftMapHtml.Page(place.Lat,place.Lon,settings.Tracking.RadiusMiles,latestAircraftMapJson,settings.Tracking.CartoApiKey));
    lastMapIdentity=identity;
   }
   catch(Exception ex){AircraftMapSelection.Text="Map navigation unavailable: "+ex.Message;}
  }
  else await SendAircraftMapUpdateAsync();
 }
 private void RenderTracking()
 {
  RenderAircraftMap();
  if(lastAircraft is { } a)
  {
   dashboard.Update("Aircraft",a.Nearby.Count.ToString(),$"Within {a.RadiusMiles} miles");
   IEnumerable<Aircraft> rows=a.Nearby;
   int filter=AircraftFilter?.SelectedIndex??0;
   if(filter==1)rows=rows.Where(x=>AirlineLookup.Identify(x.Callsign)!=null);
   if(filter==2)rows=rows.Where(x=>AirlineLookup.Identify(x.Callsign)==null);
   rows=(AircraftSort?.SelectedIndex??0) switch
   {
    1=>rows.OrderByDescending(x=>x.AltitudeFeet??double.MinValue),
    2=>rows.OrderByDescending(x=>x.SpeedMph??double.MinValue),
    _=>rows.OrderBy(x=>x.DistanceMiles)
   };
   var selected=rows.Take(30).ToList();
   AircraftDetails.Text=$"{a.Nearby.Count} reported within {a.RadiusMiles} miles; {selected.Count} displayed";
   string? prior=selectedAircraftId;
   suppressAircraftSelection=true;
   try
   {
    AircraftList.Items.Clear();
    foreach(var x in selected)
    {
     string airline=AirlineLookup.Identify(x.Callsign)??"Operator unknown";
     var item=new ListBoxItem {
      Tag=x.Icao24,
      Content=$"{airline} | {x.Callsign}\nDistance {x.DistanceMiles:0.0} mi | Alt {(x.AltitudeFeet is double alt?$"{alt:0} ft":"N/A")}\nSpeed {(x.SpeedMph is double speed?$"{speed:0} mph":"N/A")} | Heading {(x.HeadingDegrees is double heading?$"{heading:0}°":"N/A")}",
      Padding=new Thickness(10,8,10,8),Margin=new Thickness(0,2,0,2),Foreground=System.Windows.Media.Brushes.White,
      Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(27,49,76))
     };
     AircraftList.Items.Add(item);
     if(x.Icao24==prior)AircraftList.SelectedItem=item;
    }
   }
   finally{suppressAircraftSelection=false;}


  }
  if(lastIss is { } i)
  {
   dashboard.Update("ISS",$"{i.AltitudeMiles:0} mi",$"Altitude | {i.Visibility}");
   IssDetails.Text=$"Latitude: {i.Latitude:0.00}°\nLongitude: {i.Longitude:0.00}°\nAltitude: {i.AltitudeMiles:0} miles\nSpeed: {i.SpeedMph:0} mph\nGround-track distance: {i.DistanceMiles:0} miles\nVisibility: {i.Visibility}\nUpdated: {i.Updated:HH:mm:ss} UTC";
  }
 }
 private async void Save_Click(object sender,RoutedEventArgs e)
 {
  var next=new AppSettings();next.General.ShowSeconds=SecondsCheck.IsChecked==true;next.General.StartFullscreen=FullscreenCheck.IsChecked==true;next.General.KeepDisplayAwake=AwakeCheck.IsChecked==true;next.General.PreventScreensaver=ScreensaverCheck.IsChecked==true;
  next.Markets.Enabled=MarketsCheck.IsChecked==true;next.Markets.FmpApiKey=FmpKeyBox.Text.Trim();next.Markets.CoinGeckoApiKey=CoinKeyBox.Text.Trim();next.Markets.Symbols=StockSymbolsBox.Text.Trim();next.Markets.IndexSymbols=IndexSymbolsBox.Text.Trim();next.Markets.CryptoIds=CryptoIdsBox.Text.Trim();
    next.Location.UseZipOverride=ZipCheck.IsChecked==true;next.Location.ZipCode=ZipBox.Text.Trim();next.Network.EnableLatency=PingCheck.IsChecked==true;next.Network.PingTarget=PingBox.Text.Trim();next.Tracking.ShowAircraftMap=ShowAircraftMap.IsChecked==true;next.Tracking.CartoApiKey=CartoKeyBox.Text.Trim();next.Tracking.EnableAircraft=AircraftCheck.IsChecked==true;next.Tracking.EnableIss=IssCheck.IsChecked==true;next.Tracking.RadiusMiles=RadiusBox.SelectedIndex==0?25:RadiusBox.SelectedIndex==2?100:50;
  if(next.Location.UseZipOverride&&!SettingsStore.ValidZip(next.Location.ZipCode)){SettingsMessage.Text="ZIP must be five digits.";return;}
  if(!SettingsStore.ValidTarget(next.Network.PingTarget)){SettingsMessage.Text="Invalid ping target.";return;}
  next.Modules["System"].Enabled=SystemCheck.IsChecked==true;next.Modules["Weather"].Enabled=WeatherCheck.IsChecked==true;next.Modules["Network"].Enabled=NetworkCheck.IsChecked==true;
  next.Dashboard.Widgets=dashboard.Widgets.Select(w=>w.Id).Where(id=>WidgetChecks().Any(x=>x.Item1==id&&x.Item2.IsChecked==true)).Concat(WidgetChecks().Where(x=>x.Item2.IsChecked==true).Select(x=>x.Item1)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
  try{store.Save(next);}catch(Exception ex){SettingsMessage.Text="Save failed: "+ex.Message;return;}
  bool locationChanged=settings.Location.UseZipOverride!=next.Location.UseZipOverride||settings.Location.ZipCode!=next.Location.ZipCode;
  settings=next;dashboard.Rebuild(settings);SetClockInterval();UpdateClock();awake.Set(settings.General.KeepDisplayAwake);screensaver.Set(settings.General.PreventScreensaver);ApplyModules();Render();SettingsMessage.Text="Saved and applied.";
  if(locationChanged)await ResolveLocation();
 }
 private void Show(ScrollViewer selected){foreach(var p in new[]{OverviewPage,SystemsPage,EnvironmentPage,TrackingPage,LocalPage,MarketsPage,SettingsPage,LaunchPage})p.Visibility=p==selected?Visibility.Visible:Visibility.Collapsed;}
 private void EditLayout_Click(object sender,RoutedEventArgs e)
 {
  if(!dashboard.IsEditing){dashboard.IsEditing=true;EditLayoutButton.Content="SAVE LAYOUT";return;}
  settings.Dashboard.Widgets=dashboard.Widgets.Select(w=>w.Id).ToList();
  try{store.Save(settings);dashboard.IsEditing=false;EditLayoutButton.Content="EDIT LAYOUT";SettingsMessage.Text="Widget layout saved.";}
  catch(Exception ex){MessageBox.Show("Unable to save layout: "+ex.Message,"MiniCommandCenter");}
 }
 private void MoveLeft_Click(object sender,RoutedEventArgs e){if(sender is Button b&&b.Tag is string id)dashboard.Move(id,-1);}
 private void MoveRight_Click(object sender,RoutedEventArgs e){if(sender is Button b&&b.Tag is string id)dashboard.Move(id,1);}
 private void Overview_Click(object sender,RoutedEventArgs e)=>Show(OverviewPage);
 private void Systems_Click(object sender,RoutedEventArgs e)=>Show(SystemsPage);
 private void Environment_Click(object sender,RoutedEventArgs e)=>Show(EnvironmentPage);
 private void AircraftOptions_Changed(object sender,SelectionChangedEventArgs e){if(AircraftDetails!=null&&lastAircraft!=null)RenderTracking();}
 private void Tracking_Click(object sender,RoutedEventArgs e)=>Show(TrackingPage);
 private void Local_Click(object sender,RoutedEventArgs e)=>Show(LocalPage);
   private void Markets_Click(object sender,RoutedEventArgs e)=>Show(MarketsPage);
 private void Settings_Click(object sender,RoutedEventArgs e)=>Show(SettingsPage);
 private void Launch_Click(object sender,RoutedEventArgs e)=>Show(LaunchPage);
 private void Launch(string target){try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}catch(Exception ex){MessageBox.Show(ex.Message,"Launch error");}}
 private void Browser_Click(object sender,RoutedEventArgs e)=>Launch("https://www.bing.com");
 private void Files_Click(object sender,RoutedEventArgs e)=>Launch("explorer.exe");
 private void Calculator_Click(object sender,RoutedEventArgs e)=>Launch("calc.exe");
 private void WinSettings_Click(object sender,RoutedEventArgs e)=>Launch("ms-settings:");
 private void Terminal_Click(object sender,RoutedEventArgs e)=>Launch("cmd.exe");
 private void Notepad_Click(object sender,RoutedEventArgs e)=>Launch("notepad.exe");
 private void Fullscreen_Click(object sender,RoutedEventArgs e)=>ToggleFullscreen();
 private void ToggleFullscreen(){if(!fullscreen){oldState=WindowState;oldStyle=WindowStyle;oldResize=ResizeMode;WindowState=WindowState.Normal;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;WindowState=WindowState.Maximized;}else{WindowState=WindowState.Normal;WindowStyle=oldStyle;ResizeMode=oldResize;WindowState=oldState;}fullscreen=!fullscreen;FullscreenButton.Content=fullscreen?"EXIT FULLSCREEN":"FULLSCREEN";}
}
