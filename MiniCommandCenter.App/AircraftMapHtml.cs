using System.Globalization;
namespace MiniCommandCenter;
internal static class AircraftMapHtml
{
 public static string Page(double lat,double lon,int radius,string aircraft,string cartoKey)
 {
  string la=lat.ToString("R",CultureInfo.InvariantCulture),lo=lon.ToString("R",CultureInfo.InvariantCulture);
  const string html="""
<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css"><style>html,body,#map{margin:0;width:100%;height:100%;background:#14243a}.plane{font-size:24px;color:#00d9ed;text-shadow:0 1px 4px #000}.leaflet-popup-content{font:14px Segoe UI}.leaflet-control-zoom a{width:38px!important;height:38px!important;line-height:38px!important;font-size:23px!important}.leaflet-container{touch-action:pan-x pan-y}</style></head><body><div id="map"></div><script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script><script>
const center=[__LAT__,__LON__], planes=__DATA__;
const map=L.map('map').setView(center,__ZOOM__);
__BASEMAP__
L.circle(center,{radius:__RADIUS__,color:'#33e6e0',weight:1,fill:false}).addTo(map);
L.circleMarker(center,{radius:5,color:'#65f5b0',fillOpacity:1}).addTo(map).bindTooltip('Selected location');
const markers=new Map();
let selectedId=null;
window.updatePlanes=function(items){
 const current=new Set(items.map(p=>p.id));
 for(const [id,m] of markers){if(!current.has(id)){map.removeLayer(m);markers.delete(id);}}
 items.forEach(p=>{
  const icon=L.divIcon({className:'',html:`<div class="plane" style="transform:rotate(${Number(p.heading)||0}deg)">✈</div>`,iconSize:[28,28],iconAnchor:[14,14]});
  let m=markers.get(p.id);
  if(!m){m=L.marker([p.lat,p.lon],{icon}).addTo(map);markers.set(p.id,m);m.on('click',()=>{window.selectPlane(p.id);window.chrome.webview.postMessage(p.id);});}
  else{m.setLatLng([p.lat,p.lon]);m.setIcon(icon);}
  const txt=`<b>${escapeHtml(p.airline)}</b><br>${escapeHtml(p.call)}<br>Distance: ${p.distance.toFixed(1)} mi<br>Altitude: ${p.alt==null?'N/A':Math.round(p.alt)+' ft'}<br>Speed: ${p.speed==null?'N/A':Math.round(p.speed)+' mph'}<br>Heading: ${Math.round(p.heading)}°`;
  m.bindPopup(txt);m.bindTooltip(txt);
 });
 if(selectedId&&!markers.has(selectedId))selectedId=null;
};
window.selectPlane=function(id){selectedId=id;const m=markers.get(id);if(m){m.openPopup();}};
window.centerMap=function(){map.setView(center,__ZOOM__);};
window.updatePlanes(planes);
function escapeHtml(v){return String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));}
</script></body></html>
""";
  string basemap=string.IsNullOrWhiteSpace(cartoKey)
   ? "L.control.attribution({prefix:false}).addAttribution('Map background requires a CARTO API key').addTo(map);"
   : "L.tileLayer('https://basemaps.cartocdn.com/rastertiles/voyager/{z}/{x}/{y}.png?key="+Uri.EscapeDataString(cartoKey)+"',{maxZoom:18,attribution:'&copy; OpenStreetMap contributors, &copy; CARTO'}).addTo(map);";
  return html.Replace("__BASEMAP__",basemap).Replace("__LAT__",la).Replace("__LON__",lo).Replace("__ZOOM__",(radius<=25?9:radius<=50?8:7).ToString(CultureInfo.InvariantCulture)).Replace("__RADIUS__",(radius*1609.344).ToString("R",CultureInfo.InvariantCulture)).Replace("__DATA__",aircraft);
 }
}
