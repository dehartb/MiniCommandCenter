using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
namespace MiniCommandCenter;
public sealed record LocationInfo(double Latitude, double Longitude, string Label, string? TimeZone);
public static class LocationService
{
 private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(12) };
 public static async Task<LocationInfo> ResolveAsync(AppSettings settings)
 {
  if (settings.UseZipOverride)
  {
   if (!AppSettings.ValidZip(settings.ZipCode)) throw new ArgumentException("Enter a five-digit US ZIP code.");
   using var doc = JsonDocument.Parse(await Client.GetStringAsync("https://api.zippopotam.us/us/" + settings.ZipCode));
   var place = doc.RootElement.GetProperty("places")[0];
   double lat = double.Parse(place.GetProperty("latitude").GetString()!, CultureInfo.InvariantCulture);
   double lon = double.Parse(place.GetProperty("longitude").GetString()!, CultureInfo.InvariantCulture);
   return new LocationInfo(lat, lon, place.GetProperty("place name").GetString() + ", " + place.GetProperty("state abbreviation").GetString(), null);
  }
  using var ip = JsonDocument.Parse(await Client.GetStringAsync("https://ipwho.is/"));
  var root = ip.RootElement;
  if (!root.GetProperty("success").GetBoolean()) throw new InvalidOperationException("IP location unavailable.");
  double latitude = root.GetProperty("latitude").GetDouble(), longitude = root.GetProperty("longitude").GetDouble();
  string city = root.TryGetProperty("city", out var c) ? c.GetString() ?? "Nearby" : "Nearby";
  string region = root.TryGetProperty("region_code", out var r) ? r.GetString() ?? "" : "";
  string? zone = root.GetProperty("timezone").GetProperty("id").GetString();
  return new LocationInfo(latitude, longitude, city + (region.Length > 0 ? ", " + region : "") + " (approx.)", zone);
 }
}
