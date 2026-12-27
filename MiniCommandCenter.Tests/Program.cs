using MiniCommandCenter.Core;
using MiniCommandCenter.Infrastructure;
var store=new SettingsStore();
var s=store.Load();
if(s.General is null || s.Location is null || s.Network is null || s.Dashboard is null) throw new Exception("Settings defaults missing");
if(s.Dashboard.Widgets.Count==0) throw new Exception("Default widgets missing");
Console.WriteLine("Configuration smoke test passed.");
