using System.Text.Json;
using System.Text.RegularExpressions;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Infrastructure;
public sealed class SettingsStore
{
 public string FilePath {get;}
 public SettingsStore(string? path=null)=>FilePath=path??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MiniCommandCenter","settings.json");
 public static bool ValidZip(string? zip)=>zip is not null&&Regex.IsMatch(zip,@"^[0-9]{5}$");
 public static bool ValidTarget(string? host)=>!string.IsNullOrWhiteSpace(host)&&host.Length<=253&&Regex.IsMatch(host,@"^[A-Za-z0-9][A-Za-z0-9.-]*$");
 public AppSettings Load()
 {
  var s=new AppSettings();
  try
  {
   if(!File.Exists(FilePath))return s;
   using var doc=JsonDocument.Parse(File.ReadAllText(FilePath));var root=doc.RootElement;
   if(root.ValueKind!=JsonValueKind.Object)return s;
   static JsonElement? O(JsonElement e,string n)=>e.TryGetProperty(n,out var x)&&x.ValueKind==JsonValueKind.Object?x:null;
   static bool? B(JsonElement e,string n)=>e.TryGetProperty(n,out var x)?x.ValueKind switch{JsonValueKind.True=>true,JsonValueKind.False=>false,_=>null}:null;
   static string? S(JsonElement e,string n)=>e.TryGetProperty(n,out var x)&&x.ValueKind==JsonValueKind.String?x.GetString():null;
   s.LastSavedByVersion=S(root,"LastSavedByVersion")??"";
     if(O(root,"Markets") is JsonElement markets){s.Markets.Enabled=B(markets,"Enabled")??true;s.Markets.FmpApiKey=S(markets,"FmpApiKey")??"";s.Markets.CoinGeckoApiKey=S(markets,"CoinGeckoApiKey")??"";s.Markets.Symbols=S(markets,"Symbols")??s.Markets.Symbols;s.Markets.IndexSymbols=S(markets,"IndexSymbols")??s.Markets.IndexSymbols;s.Markets.CryptoIds=S(markets,"CryptoIds")??s.Markets.CryptoIds;}
   var g=O(root,"General")??root;var l=O(root,"Location")??root;
   s.General.ShowSeconds=B(g,"ShowSeconds")??false;s.General.StartFullscreen=B(g,"StartFullscreen")??false;s.General.KeepDisplayAwake=B(g,"KeepDisplayAwake")??B(root,"KeepDisplayAwake")??false;s.General.PreventScreensaver=B(g,"PreventScreensaver")??B(root,"PreventScreensaver")??true;
   s.Location.UseZipOverride=B(l,"UseZipOverride")??false;s.Location.ZipCode=S(l,"ZipCode")??"";
   var n=O(root,"Network")??root;s.Network.EnableLatency=B(n,"EnableLatency")??true;s.Network.PingTarget=S(n,"PingTarget")??"1.1.1.1";
   if(O(root,"Tracking") is JsonElement tracking)
   {
    s.Tracking.CartoApiKey=S(tracking,"CartoApiKey")??"";
    s.Tracking.ShowAircraftMap=B(tracking,"ShowAircraftMap")??true;
    if(tracking.TryGetProperty("RadiusMiles",out var radius)&&radius.TryGetInt32(out int miles))s.Tracking.RadiusMiles=miles is 25 or 50 or 100?miles:50;
    s.Tracking.EnableAircraft=B(tracking,"EnableAircraft")??true;
    s.Tracking.EnableIss=B(tracking,"EnableIss")??true;
   }
   if(O(root,"Modules") is JsonElement mods)foreach(var m in mods.EnumerateObject())if(m.Value.ValueKind==JsonValueKind.Object&&B(m.Value,"Enabled") is bool on)s.Modules[m.Name]=new(){Enabled=on};
   if(O(root,"Dashboard") is JsonElement dash&&dash.TryGetProperty("Widgets",out var a)&&a.ValueKind==JsonValueKind.Array)
   {
    var allowed=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"Clock","Weather","CPU","Memory","Network","Traffic","Latency","Humidity","Wind","UV","AQI","Aircraft","ISS","Markets","Bitcoin"};
    s.Dashboard.Widgets=a.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>x.GetString()!).Where(allowed.Contains).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
   }
   if(s.Location.UseZipOverride&&!ValidZip(s.Location.ZipCode))s.Location.UseZipOverride=false;
   if(!ValidTarget(s.Network.PingTarget))s.Network.PingTarget="1.1.1.1";
  }
  catch(Exception ex)when(ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException){return new();}
  return s;
 }
 public void Save(AppSettings s)
 {
  s.LastSavedByVersion=AppVersion.Current;
  Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);var temp=FilePath+".tmp";
  File.WriteAllText(temp,JsonSerializer.Serialize(s,new JsonSerializerOptions{WriteIndented=true}));
  if(File.Exists(FilePath))File.Copy(FilePath,FilePath+".bak",true);
  File.Move(temp,FilePath,true);
 }
}
