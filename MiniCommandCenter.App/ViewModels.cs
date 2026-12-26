using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MiniCommandCenter.Core;
using MiniCommandCenter.Widgets;
namespace MiniCommandCenter;
public abstract class Notify : INotifyPropertyChanged
{
 public event PropertyChangedEventHandler? PropertyChanged;
 protected void Changed([CallerMemberName] string? name=null)=>PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));
}
public sealed class WidgetViewModel : Notify
{
 public string Id { get; }
 public string Title { get; }
 private string value="Loading...", detail="";
 public string Value { get=>value; set {value=value;Changed();} }
 public string Detail { get=>detail; set {detail=value;Changed();} }
 public WidgetViewModel(WidgetDefinition d) {Id=d.Id;Title=d.Title;}
}
public sealed class MainViewModel : Notify
{
 public ObservableCollection<WidgetViewModel> Widgets { get; } = [];
 public AppSettings Settings { get; private set; }
 public MainViewModel(AppSettings settings) {Settings=settings;Rebuild();}
 public void ApplySettings(AppSettings settings) { Settings=settings;Rebuild(); }
 public void Rebuild()
 {
  Widgets.Clear();foreach(var definition in WidgetCatalog.Visible(Settings)) Widgets.Add(new WidgetViewModel(definition));
 }
 public void Update(string id,string value,string detail="")
 {
  var widget=Widgets.FirstOrDefault(x=>x.Id==id);
  if(widget is not null) {widget.Value=value;widget.Detail=detail;}
 }
}
