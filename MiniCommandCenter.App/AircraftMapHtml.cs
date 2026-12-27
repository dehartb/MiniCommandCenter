using System.Globalization;
namespace MiniCommandCenter;
internal static class AircraftMapHtml
{
 public static string Page(double lat,double lon,int radius,string aircraft)
 {
  string la=lat.ToString("R",CultureInfo.InvariantCulture),lo=lon.ToString("R",CultureInfo.InvariantCulture);
  const string html="""
<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css"><style>html,body,#map{margin:0;width:100%;height:100%;background:#14243a}.plane{font-size:24px;color:#00d9ed;text-shadow:0 1px 4px #000}.leaflet-popup-content{font:14px Segoe UI}</style></head><body><div id="map"></div><script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script><script>
const center=[__LAT__,__LON__], planes=__DATA__;
const map=L.map('map').setView(center,__ZOOM__);
L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png',{maxZoom:18,attribution:'&copy; OpenStreetMap contributors'}).addTo(map);
L.circle(center,{radius:__RADIUS__,color:'#33e6e0',weight:1,fill:false}).addTo(map);
L.circleMarker(center,{radius:5,color:'#65f5b0',fillOpacity:1}).addTo(map).bindTooltip('Selected location');
planes.forEach(p=>{
 const icon=L.divIcon({className:'',html:`<div class="plane" style="transform:rotate(${Number(p.heading)||0}deg)">✈</div>`,iconSize:[28,28],iconAnchor:[14,14]});
 const m=L.marker([p.lat,p.lon],{icon}).addTo(map);
 const txt=`<b>${escapeHtml(p.airline)}</b><br>${escapeHtml(p.call)}<br>Distance: ${p.distance.toFixed(1)} mi<br>Altitude: ${p.alt==null?'N/A':Math.round(p.alt)+' ft'}<br>Speed: ${p.speed==null?'N/A':Math.round(p.speed)+' mph'}<br>Heading: ${Math.round(p.heading)}°`;
 m.bindPopup(txt);m.bindTooltip(txt);m.on('click',()=>{window.chrome.webview.postMessage(p.id);});
});
function escapeHtml(v){return String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));}
</script></body></html>
""";
  return html.Replace("__LAT__",la).Replace("__LON__",lo).Replace("__ZOOM__",(radius<=25?9:radius<=50?8:7).ToString(CultureInfo.InvariantCulture)).Replace("__RADIUS__",(radius*1609.344).ToString("R",CultureInfo.InvariantCulture)).Replace("__DATA__",aircraft);
 }
}
