using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Modules;
public static class Geo
{
 public static double Miles(double lat1,double lon1,double lat2,double lon2)
 {
  const double r=3958.7613;static double Rad(double x)=>x*Math.PI/180;
  double a=Math.Pow(Math.Sin(Rad(lat2-lat1)/2),2)+Math.Cos(Rad(lat1))*Math.Cos(Rad(lat2))*Math.Pow(Math.Sin(Rad(lon2-lon1)/2),2);
  return 2*r*Math.Asin(Math.Min(1,Math.Sqrt(a)));
 }
}
public sealed class AircraftProvider:IDataProvider<AircraftInfo>
{
 private readonly HttpClient http;private readonly Func<LocationInfo?> location;private readonly Func<int> radius;
 public string Id=>"Aircraft";public TimeSpan Interval=>TimeSpan.FromMinutes(5);
 public AircraftProvider(HttpClient http,Func<LocationInfo?> location,Func<int> radius){this.http=http;this.location=location;this.radius=radius;}
 public async Task<AircraftInfo> FetchAsync(CancellationToken ct)
 {
  var p=location()??throw new InvalidOperationException("Location unavailable");int miles=radius();
  double dlat=miles/69.0,dlon=miles/(69.0*Math.Max(.1,Math.Cos(p.Lat*Math.PI/180)));
  static string F(double n)=>n.ToString("0.######",CultureInfo.InvariantCulture);
  string url=$"https://opensky-network.org/api/states/all?lamin={F(Math.Max(-90,p.Lat-dlat))}&lamax={F(Math.Min(90,p.Lat+dlat))}&lomin={F(Math.Max(-180,p.Lon-dlon))}&lomax={F(Math.Min(180,p.Lon+dlon))}";
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
   timeout.CancelAfter(TimeSpan.FromSeconds(20));
   using var response=await http.GetAsync(url,timeout.Token);
   if(!response.IsSuccessStatusCode)throw new HttpRequestException($"OpenSky HTTP {(int)response.StatusCode} ({response.ReasonPhrase}). Check API availability or rate limits.");
  using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
  var results=new List<Aircraft>();
  if(doc.RootElement.TryGetProperty("states",out var states)&&states.ValueKind==JsonValueKind.Array)
  foreach(var row in states.EnumerateArray())
  {
   if(row.ValueKind!=JsonValueKind.Array||row.GetArrayLength()<11)continue;
   static double? Num(JsonElement e)=>e.ValueKind==JsonValueKind.Number?e.GetDouble():null;
   double? lon=Num(row[5]),lat=Num(row[6]);if(lat is null||lon is null)continue;
   double distance=Geo.Miles(p.Lat,p.Lon,lat.Value,lon.Value);if(distance>miles)continue;
   string icao=row[0].ValueKind==JsonValueKind.String?row[0].GetString()??"":"";
   string call=row[1].ValueKind==JsonValueKind.String?row[1].GetString()?.Trim()??"":"";
   results.Add(new(string.IsNullOrWhiteSpace(call)?icao:call,icao,distance,Num(row[7])*3.28084,Num(row[9])*2.236936,Num(row[10]),lat.Value,lon.Value));
  }
  return new(results.OrderBy(a=>a.DistanceMiles).Take(30).ToArray(),miles,DateTimeOffset.UtcNow);
 }
}
public sealed class IssProvider:IDataProvider<IssInfo>
{
 private readonly HttpClient http;private readonly Func<LocationInfo?> location;
 public string Id=>"ISS";public TimeSpan Interval=>TimeSpan.FromSeconds(60);
 public IssProvider(HttpClient http,Func<LocationInfo?> location){this.http=http;this.location=location;}
 public async Task<IssInfo> FetchAsync(CancellationToken ct)
 {
  var p=location()??throw new InvalidOperationException("Location unavailable");
  using var doc=JsonDocument.Parse(await http.GetStringAsync("https://api.wheretheiss.at/v1/satellites/25544",ct));var r=doc.RootElement;
  double lat=r.GetProperty("latitude").GetDouble(),lon=r.GetProperty("longitude").GetDouble();
  return new(lat,lon,r.GetProperty("altitude").GetDouble()*.621371,r.GetProperty("velocity").GetDouble()*.621371,Geo.Miles(p.Lat,p.Lon,lat,lon),r.GetProperty("visibility").GetString()??"Unknown",DateTimeOffset.UtcNow);
 }
}
