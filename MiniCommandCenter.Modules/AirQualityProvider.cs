using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Modules;
public sealed class AirQualityProvider:IDataProvider<AirQualityInfo>
{
 private readonly HttpClient http;private readonly Func<LocationInfo?> location;
 public string Id=>"AirQuality";public TimeSpan Interval=>TimeSpan.FromMinutes(30);
 public AirQualityProvider(HttpClient http,Func<LocationInfo?> location){this.http=http;this.location=location;}
 public async Task<AirQualityInfo> FetchAsync(CancellationToken ct)
 {
  var p=location()??throw new InvalidOperationException("Location unavailable");
  string lat=p.Lat.ToString(CultureInfo.InvariantCulture),lon=p.Lon.ToString(CultureInfo.InvariantCulture);
  using var doc=JsonDocument.Parse(await http.GetStringAsync($"https://air-quality-api.open-meteo.com/v1/air-quality?latitude={lat}&longitude={lon}&current=us_aqi,pm2_5&timezone=auto",ct));
  var c=doc.RootElement.GetProperty("current");
  static double? N(JsonElement e,string name)=>e.TryGetProperty(name,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetDouble():null;
  return new(N(c,"us_aqi"),N(c,"pm2_5"));
 }
}
