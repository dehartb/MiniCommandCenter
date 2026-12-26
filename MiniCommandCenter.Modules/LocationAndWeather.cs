using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Modules;
public sealed class LocationService
{
 private readonly HttpClient http;
 public LocationService(HttpClient http)=>this.http=http;
 public async Task<PlaceInfo> ResolveAsync(LocationOptions options,CancellationToken ct)
 {
  if(options.UseZipOverride)
  {
   if(options.ZipCode.Length!=5 || !options.ZipCode.All(char.IsAsciiDigit)) throw new ArgumentException("Invalid US ZIP code");
   using var zip=JsonDocument.Parse(await http.GetStringAsync("https://api.zippopotam.us/us/"+options.ZipCode,ct));
   var p=zip.RootElement.GetProperty("places")[0];
   return new PlaceInfo(double.Parse(p.GetProperty("latitude").GetString()!,CultureInfo.InvariantCulture),double.Parse(p.GetProperty("longitude").GetString()!,CultureInfo.InvariantCulture),p.GetProperty("place name").GetString()+", "+p.GetProperty("state abbreviation").GetString(),null);
  }
  using var doc=JsonDocument.Parse(await http.GetStringAsync("https://ipwho.is/",ct));
  var r=doc.RootElement;
  if(!r.GetProperty("success").GetBoolean()) throw new InvalidOperationException("IP location lookup failed");
  string city=r.GetProperty("city").GetString()??"Nearby";
  string region=r.GetProperty("region_code").GetString()??"";
  return new PlaceInfo(r.GetProperty("latitude").GetDouble(),r.GetProperty("longitude").GetDouble(),city+", "+region+" (approx.)",r.GetProperty("timezone").GetProperty("id").GetString());
 }
}
public sealed class WeatherProvider : IDataProvider<WeatherInfo>, IModule
{
 private readonly HttpClient http;
 private readonly Func<PlaceInfo?> getLocation;
 public string Id=>"Weather";public string DisplayName=>"Open-Meteo weather";public TimeSpan Interval=>TimeSpan.FromMinutes(15);
 public WeatherProvider(HttpClient http,Func<PlaceInfo?> getLocation) {this.http=http;this.getLocation=getLocation;}
 public async Task<WeatherInfo> FetchAsync(CancellationToken ct)
 {
  var place=getLocation()??throw new InvalidOperationException("Location unavailable");
  string lat=place.Latitude.ToString(CultureInfo.InvariantCulture),lon=place.Longitude.ToString(CultureInfo.InvariantCulture);
  string url=$"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,apparent_temperature,weather_code&temperature_unit=fahrenheit&timezone=auto&forecast_days=1";
  using var doc=JsonDocument.Parse(await http.GetStringAsync(url,ct));
  var root=doc.RootElement;var current=root.GetProperty("current");
  int code=current.GetProperty("weather_code").GetInt32();
  return new WeatherInfo(current.GetProperty("temperature_2m").GetDouble(),current.GetProperty("apparent_temperature").GetDouble(),Describe(code),root.GetProperty("timezone").GetString()??"");
 }
 private static string Describe(int c)=>c switch { 0=>"Clear",1=>"Mostly clear",2=>"Partly cloudy",3=>"Cloudy",45 or 48=>"Fog",51 or 53 or 55=>"Drizzle",61 or 63 or 65=>"Rain",80 or 81 or 82=>"Rain showers",95 or 96 or 99=>"Thunderstorm",71 or 73 or 75 or 77=>"Snow",_=>"Mixed conditions" };
}
