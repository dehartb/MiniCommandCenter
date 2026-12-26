using System.Text.Json;
using System.Text.RegularExpressions;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Infrastructure;
public sealed class SettingsStore
{
 public string FilePath { get; }
 public SettingsStore(string? path = null) => FilePath = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MiniCommandCenter","settings.json");
 public static bool ValidZip(string? zip) => zip is not null && Regex.IsMatch(zip,@"^[0-9]{5}$");
 public AppSettings Load()
 {
  var result=AppSettings.Defaults();
  if (!File.Exists(FilePath)) return result;
  try
  {
   using var doc=JsonDocument.Parse(File.ReadAllText(FilePath));
   var root=doc.RootElement;
   if(root.ValueKind!=JsonValueKind.Object) return result;
   // Migrate V4's flat properties before applying V5 fields.
   if(Bool(root,"ShowSeconds") is bool oldSeconds) result.General.ShowSeconds=oldSeconds;
   if(Bool(root,"UseZipOverride") is bool oldOverride) result.Location.UseZipOverride=oldOverride;
   if(String(root,"ZipCode") is string oldZip) result.Location.ZipCode=oldZip;
   if(Object(root,"General") is JsonElement g) { if(Bool(g,"ShowSeconds") is bool b) result.General.ShowSeconds=b; if(Bool(g,"StartFullscreen") is bool f) result.General.StartFullscreen=f; }
   if(Object(root,"Location") is JsonElement l) { if(Bool(l,"UseZipOverride") is bool b) result.Location.UseZipOverride=b; if(String(l,"ZipCode") is string z) result.Location.ZipCode=z; }
   if(Object(root,"Modules") is JsonElement m)
    foreach(var p in m.EnumerateObject()) if(p.Value.ValueKind==JsonValueKind.Object && Bool(p.Value,"Enabled") is bool b) result.Modules[p.Name]=new ModuleOptions { Enabled=b };
   if(Object(root,"Dashboard") is JsonElement d && d.TryGetProperty("Widgets",out var a) && a.ValueKind==JsonValueKind.Array)
   { var allowed=new HashSet<string>(StringComparer.OrdinalIgnoreCase) {"Clock","Weather","CPU","Memory","Network"};
     var widgets=a.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>x.GetString()!).Where(allowed.Contains).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
     result.Dashboard.Widgets=widgets;
   }
  }
  catch(JsonException) { return AppSettings.Defaults(); }
  catch(IOException) { return AppSettings.Defaults(); }
  catch(UnauthorizedAccessException) { return AppSettings.Defaults(); }
  if(result.Location.UseZipOverride && !ValidZip(result.Location.ZipCode)) result.Location.UseZipOverride=false;
  return result;
 }
 private static JsonElement? Object(JsonElement root,string name) => root.TryGetProperty(name,out var e) && e.ValueKind==JsonValueKind.Object ? e : null;
 private static bool? Bool(JsonElement root,string name) => root.TryGetProperty(name,out var e) ? e.ValueKind switch { JsonValueKind.True=>true,JsonValueKind.False=>false,_=>null } : null;
 private static string? String(JsonElement root,string name) => root.TryGetProperty(name,out var e) && e.ValueKind==JsonValueKind.String ? e.GetString() : null;
 public void Save(AppSettings settings)
 {
  Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
  string tmp=FilePath+".tmp";
  File.WriteAllText(tmp,JsonSerializer.Serialize(settings,new JsonSerializerOptions{WriteIndented=true}));
  if(File.Exists(FilePath))
  {
   try { File.Replace(tmp,FilePath,FilePath+".bak"); }
   catch(PlatformNotSupportedException) { File.Copy(FilePath,FilePath+".bak",true); File.Move(tmp,FilePath,true); }
  }
  else File.Move(tmp,FilePath);
 }
}
