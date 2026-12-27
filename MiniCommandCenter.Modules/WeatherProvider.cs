using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Modules;
public sealed class LocationService
{
 private readonly HttpClient http;public LocationService(HttpClient http)=>this.http=http;
 public async Task<LocationInfo> Resolve(LocationOptions options,CancellationToken ct)
 {
  if(options.UseZipOverride){using var doc=JsonDocument.Parse(await http.GetStringAsync("https://api.zippopotam.us/us/"+options.ZipCode,ct));var p=doc.RootElement.GetProperty("places")[0];return new(double.Parse(p.GetProperty("latitude").GetString()!,CultureInfo.InvariantCulture),double.Parse(p.GetProperty("longitude").GetString()!,CultureInfo.InvariantCulture),p.GetProperty("place name").GetString()+", "+p.GetProperty("state abbreviation").GetString(),null);}
  using var ip=JsonDocument.Parse(await http.GetStringAsync("https://ipwho.is/",ct));var r=ip.RootElement;if(!r.GetProperty("success").GetBoolean())throw new InvalidOperationException("Location unavailable");return new(r.GetProperty("latitude").GetDouble(),r.GetProperty("longitude").GetDouble(),(r.GetProperty("city").GetString()??"Nearby")+" (approx.)",r.GetProperty("timezone").GetProperty("id").GetString());
 }
}
public sealed class WeatherProvider:IDataProvider<WeatherInfo>
{
 private readonly HttpClient http;private readonly Func<LocationInfo?> location;public string Id=>"Weather";public TimeSpan Interval=>TimeSpan.FromMinutes(15);
 public WeatherProvider(HttpClient http,Func<LocationInfo?> location){this.http=http;this.location=location;}
 public async Task<WeatherInfo> FetchAsync(CancellationToken ct)
 {
  var p=location()??throw new InvalidOperationException("Location unavailable");string lat=p.Lat.ToString(CultureInfo.InvariantCulture),lon=p.Lon.ToString(CultureInfo.InvariantCulture);
  using var doc=JsonDocument.Parse(await http.GetStringAsync($"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,apparent_temperature,weather_code&temperature_unit=fahrenheit&timezone=auto&forecast_days=1",ct));var r=doc.RootElement;var c=r.GetProperty("current");int code=c.GetProperty("weather_code").GetInt32();string label=code switch{0=>"Clear",1=>"Mostly clear",2=>"Partly cloudy",3=>"Cloudy",45 or 48=>"Fog",51 or 53 or 55=>"Drizzle",61 or 63 or 65=>"Rain",80 or 81 or 82=>"Showers",95 or 96 or 99=>"Storm",_=>"Mixed"};return new(c.GetProperty("temperature_2m").GetDouble(),c.GetProperty("apparent_temperature").GetDouble(),label,r.GetProperty("timezone").GetString()??"");
 }
}
