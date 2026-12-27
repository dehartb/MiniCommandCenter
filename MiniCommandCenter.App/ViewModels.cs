using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MiniCommandCenter.Core;
using MiniCommandCenter.Widgets;
namespace MiniCommandCenter;
public class WidgetVM:INotifyPropertyChanged
{
 public string Id {get;}public string Title {get;}private string value="Loading...",detail="",icon="";
 public string Value{get=>value;set{this.value=value;Changed();}}
 public string Icon{get=>icon;set{icon=value;Changed();}}
 public string Detail{get=>detail;set{detail=value;Changed();}}
 public WidgetVM(WidgetDefinition d){Id=d.Id;Title=d.Title;}
 public event PropertyChangedEventHandler? PropertyChanged;
 private void Changed([CallerMemberName]string? name=null)=>PropertyChanged?.Invoke(this,new(name));
}
public class DashboardVM
{
 public ObservableCollection<WidgetVM> Widgets {get;}=[];
 public DashboardVM(AppSettings settings)=>Rebuild(settings);
 public void Rebuild(AppSettings settings){Widgets.Clear();foreach(var d in WidgetCatalog.Visible(settings))Widgets.Add(new(d));}
 public void UpdateIcon(string id,string icon){var w=Widgets.FirstOrDefault(x=>x.Id==id);if(w!=null)w.Icon=icon;}
 public void Update(string id,string value,string detail=""){var w=Widgets.FirstOrDefault(x=>x.Id==id);if(w!=null){w.Value=value;w.Detail=detail;}}
}
