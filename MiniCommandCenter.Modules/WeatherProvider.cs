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
 private readonly HttpClient http;private readonly Func<LocationInfo?> location;
 public string Id=>"Weather";public TimeSpan Interval=>TimeSpan.FromMinutes(15);
 public WeatherProvider(HttpClient http,Func<LocationInfo?> location){this.http=http;this.location=location;}
 private static double? Number(JsonElement obj,string key)=>obj.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetDouble():null;
 private static string[] Strings(JsonElement obj,string key)=>obj.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Array?v.EnumerateArray().Select(x=>x.GetString()??"").ToArray():[];
 private static double[] Numbers(JsonElement obj,string key)=>obj.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Array?v.EnumerateArray().Select(x=>x.ValueKind==JsonValueKind.Number?x.GetDouble():double.NaN).ToArray():[];
 public async Task<WeatherInfo> FetchAsync(CancellationToken ct)
 {
  var p=location()??throw new InvalidOperationException("Location unavailable");
  string lat=p.Lat.ToString(CultureInfo.InvariantCulture),lon=p.Lon.ToString(CultureInfo.InvariantCulture);
  string url=$"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,apparent_temperature,weather_code,relative_humidity_2m,dew_point_2m,wind_speed_10m,wind_direction_10m,pressure_msl,is_day&hourly=temperature_2m,precipitation_probability,weather_code,is_day&daily=temperature_2m_max,temperature_2m_min,uv_index_max,sunrise,sunset,weather_code&temperature_unit=fahrenheit&wind_speed_unit=mph&timezone=auto&forecast_days=7";
  using var doc=JsonDocument.Parse(await http.GetStringAsync(url,ct));var r=doc.RootElement;var c=r.GetProperty("current");
  int code=c.GetProperty("weather_code").GetInt32();string label=code switch{0=>"Clear",1=>"Mostly clear",2=>"Partly cloudy",3=>"Cloudy",45 or 48=>"Fog",51 or 53 or 55=>"Drizzle",61 or 63 or 65=>"Rain",80 or 81 or 82=>"Showers",95 or 96 or 99=>"Storm",_=>"Mixed"};
  var h=r.GetProperty("hourly");var times=Strings(h,"time");var temps=Numbers(h,"temperature_2m");var rain=Numbers(h,"precipitation_probability");var hourlyCodes=Numbers(h,"weather_code");var hourlyDay=Numbers(h,"is_day");
  string currentTime=c.GetProperty("time").GetString()??"";int start=Array.FindIndex(times,t=>string.CompareOrdinal(t,currentTime)>=0);if(start<0)start=0;
  var hours=new List<ForecastHour>();for(int i=start;i<Math.Min(start+12,Math.Min(times.Length,Math.Min(temps.Length,rain.Length)));i++)hours.Add(new(times[i],temps[i],rain[i],i<hourlyCodes.Length?(int)hourlyCodes[i]:-1,i<hourlyDay.Length&&hourlyDay[i]>0));
  var d=r.GetProperty("daily");var dates=Strings(d,"time");var hi=Numbers(d,"temperature_2m_max");var lo=Numbers(d,"temperature_2m_min");var uv=Numbers(d,"uv_index_max");var rise=Strings(d,"sunrise");var set=Strings(d,"sunset");var dailyCodes=Numbers(d,"weather_code");
  var days=new List<ForecastDay>();for(int i=0;i<dates.Length&&i<hi.Length&&i<lo.Length&&i<uv.Length&&i<rise.Length&&i<set.Length;i++)days.Add(new(dates[i],hi[i],lo[i],uv[i],rise[i],set[i],i<dailyCodes.Length?(int)dailyCodes[i]:-1));
  return new(c.GetProperty("temperature_2m").GetDouble(),c.GetProperty("apparent_temperature").GetDouble(),label,r.GetProperty("timezone").GetString()??"",Number(c,"relative_humidity_2m"),Number(c,"dew_point_2m"),Number(c,"wind_speed_10m"),Number(c,"wind_direction_10m"),Number(c,"pressure_msl"),hours,days,code,Number(c,"is_day") is double isDay&&isDay>0);
 }
}
