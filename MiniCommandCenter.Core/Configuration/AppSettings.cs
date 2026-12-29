namespace MiniCommandCenter.Core;
public sealed class AppSettings
{
 public int SchemaVersion {get;set;}=3;
 public string LastSavedByVersion {get;set;}="";
 public GeneralOptions General {get;set;}=new();
 public LocationOptions Location {get;set;}=new();
 public NetworkOptions Network {get;set;}=new();
 public Dictionary<string,ModuleOptions> Modules {get;set;}=new(StringComparer.OrdinalIgnoreCase){["System"]=new(),["Weather"]=new(),["Network"]=new()};
 public DashboardOptions Dashboard {get;set;}=new();
 public TrackingOptions Tracking {get;set;}=new();
   public MarketOptions Markets {get;set;}=new();
 public bool Enabled(string id)=>Modules.TryGetValue(id,out var v)?v.Enabled:true;
}
