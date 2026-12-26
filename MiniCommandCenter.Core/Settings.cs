namespace MiniCommandCenter.Core;
public sealed class AppSettings
{
 public int SchemaVersion { get; set; } = 2;
 public GeneralOptions General { get; set; } = new();
 public LocationOptions Location { get; set; } = new();
 public Dictionary<string,ModuleOptions> Modules { get; set; } = new(StringComparer.OrdinalIgnoreCase)
 { ["System"] = new(), ["Weather"] = new(), ["Network"] = new() };
 public DashboardOptions Dashboard { get; set; } = new();
 public static AppSettings Defaults() => new();
 public bool Enabled(string id) => Modules.TryGetValue(id,out var value) ? value.Enabled : true;
}
public sealed class GeneralOptions { public bool ShowSeconds { get; set; } = false; public bool StartFullscreen { get; set; } = false; }
public sealed class LocationOptions { public bool UseZipOverride { get; set; } = false; public string ZipCode { get; set; } = ""; }
public sealed class ModuleOptions { public bool Enabled { get; set; } = true; }
public sealed class DashboardOptions { public List<string> Widgets { get; set; } = ["Clock","Weather","CPU","Memory","Network"]; }
