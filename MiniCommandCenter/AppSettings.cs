using System;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace MiniCommandCenter;
public sealed class AppSettings
{
 public bool UseZipOverride { get; set; } = false;
 public string ZipCode { get; set; } = "";
 public bool ShowSeconds { get; set; } = false;
 public static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiniCommandCenter", "settings.json");
 public static bool ValidZip(string? zip) => zip is not null && Regex.IsMatch(zip, @"^[0-9]{5}$");
 public static AppSettings Load()
 {
  var result = new AppSettings();
  try
  {
   if (!File.Exists(FilePath)) return result;
   using var doc = JsonDocument.Parse(File.ReadAllText(FilePath));
   if (doc.RootElement.ValueKind != JsonValueKind.Object) return result;
   var root = doc.RootElement;
   if (root.TryGetProperty(nameof(UseZipOverride), out var use) && (use.ValueKind == JsonValueKind.True || use.ValueKind == JsonValueKind.False)) result.UseZipOverride = use.GetBoolean();
   if (root.TryGetProperty(nameof(ZipCode), out var zip) && zip.ValueKind == JsonValueKind.String) result.ZipCode = zip.GetString() ?? "";
   if (root.TryGetProperty(nameof(ShowSeconds), out var seconds) && (seconds.ValueKind == JsonValueKind.True || seconds.ValueKind == JsonValueKind.False)) result.ShowSeconds = seconds.GetBoolean();
   if (result.UseZipOverride && !ValidZip(result.ZipCode)) result.UseZipOverride = false;
  }
  catch (Exception) { return new AppSettings(); } // malformed, inaccessible, or missing: safe defaults
  return result;
 }
 public void Save()
 {
  Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
  string temp = FilePath + ".tmp";
  File.WriteAllText(temp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
  File.Move(temp, FilePath, true);
 }
}
