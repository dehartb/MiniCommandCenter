using MiniCommandCenter.Core;
namespace MiniCommandCenter.Widgets;
public record WidgetDefinition(string Id,string Title,string Module);
public static class WidgetCatalog
{
 public static readonly IReadOnlyList<WidgetDefinition> All=[new("Clock","Local Time","Clock"),new("Weather","Weather","Weather"),new("CPU","CPU","System"),new("Memory","Memory","System"),new("Network","Network","Network"),new("Traffic","Traffic","Network"),new("Humidity","Humidity","Weather"),new("Wind","Wind","Weather"),new("UV","UV Index","Weather"),new("AQI","Air Quality","Weather"),new("Aircraft","Aircraft Nearby","Tracking"),new("ISS","ISS Position","Tracking"),new("LocalTraffic","Traffic Incidents","Local"),new("LocalAlerts","Weather Alerts","Local"),new("LocalQuakes","Earthquakes","Local"),new("Markets","Stock Watchlist","Markets"),new("Bitcoin","Bitcoin","Markets"),new("Latency","Latency","Network")];
 public static IEnumerable<WidgetDefinition> Visible(AppSettings s)=>All.Where(w=>s.Dashboard.Widgets.Contains(w.Id,StringComparer.OrdinalIgnoreCase)&&((w.Module=="Clock"||w.Module=="Local"||w.Module=="Markets")||s.Enabled(w.Module)));
}
