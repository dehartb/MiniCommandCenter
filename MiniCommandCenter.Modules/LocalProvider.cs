using System.Net.Http;
using System.Text.Json;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Modules;
public sealed class LocalProvider : IDataProvider<LocalInfo>
{
 readonly HttpClient http; readonly Func<LocationInfo?> location;
 public string Id => "Local";
 public TimeSpan Interval => TimeSpan.FromMinutes(15);
 public LocalProvider(HttpClient client, Func<LocationInfo?> getLocation){http=client;location=getLocation;}
 static string Text(JsonElement obj,string name,string fallback="") => obj.TryGetProperty(name,out var v) && v.ValueKind==JsonValueKind.String ? v.GetString()??fallback : fallback;
 public async Task<LocalInfo> FetchAsync(CancellationToken ct)
 {
  var loc=location();if(loc==null)throw new InvalidOperationException("Location unavailable");
  string traffic="Unavailable",trafficDetail="Traffic data unavailable";
  string alerts="Unavailable",alertDetail="Weather alerts unavailable";
  string quakes="Unavailable",quakeDetail="Earthquake feed unavailable";
  // Independent failures do not suppress the other local feeds.
  try
  {
   using var req=new HttpRequestMessage(HttpMethod.Get,$"https://api.weather.gov/alerts/active?point={loc.Lat.ToString(System.Globalization.CultureInfo.InvariantCulture)},{loc.Lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
   req.Headers.UserAgent.ParseAdd("MiniCommandCenter/9.0 (personal dashboard)");
   using var response=await http.SendAsync(req,ct);response.EnsureSuccessStatusCode();
   using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
   var items=doc.RootElement.GetProperty("features");int count=items.GetArrayLength();alerts=$"{count} active";
   alertDetail=count==0?"No active alerts reported":string.Join("\n",items.EnumerateArray().Take(8).Select(x=>Text(x.GetProperty("properties"),"headline","Weather alert")));
  }catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}catch(Exception ex){alertDetail="NWS request failed: "+ex.Message;}
  try
  {
   using var doc=JsonDocument.Parse(await http.GetStringAsync("https://earthquake.usgs.gov/earthquakes/feed/v1.0/summary/all_day.geojson",ct));
   var nearby=new List<string>();foreach(var item in doc.RootElement.GetProperty("features").EnumerateArray())
   {
    var c=item.GetProperty("geometry").GetProperty("coordinates");double lon=c[0].GetDouble(),lat=c[1].GetDouble();
    double r=3958.8, dlat=(lat-loc.Lat)*Math.PI/180,dlon=(lon-loc.Lon)*Math.PI/180;
    double a=Math.Pow(Math.Sin(dlat/2),2)+Math.Cos(loc.Lat*Math.PI/180)*Math.Cos(lat*Math.PI/180)*Math.Pow(Math.Sin(dlon/2),2);
    double miles=2*r*Math.Asin(Math.Min(1,Math.Sqrt(a)));
    if(miles<=250)nearby.Add($"{miles:0} mi: "+Text(item.GetProperty("properties"),"title","Earthquake"));
   }
   quakes=$"{nearby.Count} nearby";quakeDetail=nearby.Count==0?"No earthquakes within 250 miles in past-day feed":string.Join("\n",nearby.Take(8));
  }catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}catch(Exception ex){quakeDetail="USGS request failed: "+ex.Message;}
  // FL511 incident points are published for Florida; do not label other regions as covered.
  if(loc.Lat>=24 && loc.Lat<=32 && loc.Lon>=-88 && loc.Lon<=-79)
  {
   try
   {
    string endpoint="https://services5.arcgis.com/0pgGLzT0Nh7FVjon/ArcGIS/rest/services/511_Event_Points_Prod_Public/FeatureServer/0/query";
    string query=$"?where=1%3D1&outFields=*&returnGeometry=true&geometry={loc.Lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}%2C{loc.Lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}&geometryType=esriGeometryPoint&inSR=4326&spatialRel=esriSpatialRelIntersects&distance=40&units=esriSRUnit_StatuteMile&f=geojson";
    using var doc=JsonDocument.Parse(await http.GetStringAsync(endpoint+query,ct));
    var features=doc.RootElement.GetProperty("features");traffic=$"{features.GetArrayLength()} reported";
    trafficDetail=features.GetArrayLength()==0?"No incidents returned within 40 miles":string.Join("\n",features.EnumerateArray().Take(10).Select(x=>{var a=x.GetProperty("properties");return Text(a,"RoadwayName","Road")+": "+Text(a,"Description","Reported incident");}));
   }catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}catch(Exception ex){trafficDetail="FL511 request failed: "+ex.Message;}
  }else {traffic="Florida only";trafficDetail="FL511 coverage is limited to Florida.";}
  return new(traffic,alerts,quakes,trafficDetail,alertDetail,quakeDetail);
 }
}
