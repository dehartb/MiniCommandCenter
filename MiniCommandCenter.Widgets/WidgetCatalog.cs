using MiniCommandCenter.Core;
namespace MiniCommandCenter.Widgets;
public sealed record WidgetDefinition(string Id,string Title,string ModuleId) : IWidget;
public static class WidgetCatalog
{
 public static readonly IReadOnlyList<WidgetDefinition> All=[new("Clock","Local Time","Clock"),new("Weather","Weather","Weather"),new("CPU","CPU Load","System"),new("Memory","Memory","System"),new("Network","Network Status","System")];
 public static IEnumerable<WidgetDefinition> Visible(AppSettings settings)=>All.Where(w=>settings.Dashboard.Widgets.Contains(w.Id,StringComparer.OrdinalIgnoreCase) && (w.ModuleId=="Clock" || settings.Enabled(w.ModuleId)));
}
