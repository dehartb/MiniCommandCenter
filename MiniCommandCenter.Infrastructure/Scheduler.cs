using MiniCommandCenter.Core;
namespace MiniCommandCenter.Infrastructure;
public sealed class Scheduler<T>:IDisposable
{
 private readonly IDataProvider<T> provider;private readonly Action<Snapshot<T>> callback;private CancellationTokenSource? cts;private Snapshot<T>? last;
 public Scheduler(IDataProvider<T> provider,Action<Snapshot<T>> callback){this.provider=provider;this.callback=callback;}
 public void Start(){if(cts!=null)return;cts=new();_=Run(cts.Token);}
 private async Task Run(CancellationToken ct)
 {
  using var timer=new PeriodicTimer(provider.Interval);
  try{do{await Poll(ct);}while(await timer.WaitForNextTickAsync(ct));}catch(OperationCanceledException)when(ct.IsCancellationRequested){}
 }
 private async Task Poll(CancellationToken ct)
 {
  try{var data=await provider.FetchAsync(ct);if(ct.IsCancellationRequested)return;last=new(data,DateTimeOffset.UtcNow,DataStatus.Available);callback(last);}
  catch(OperationCanceledException)when(ct.IsCancellationRequested){}
  catch(Exception ex){if(ct.IsCancellationRequested)return;last=new(last is null?default:last.Data,last?.Updated??DateTimeOffset.UtcNow,last is null?DataStatus.Error:DataStatus.Stale,ex.Message);callback(last);}
 }
 public void Stop(){cts?.Cancel();cts=null;}
 public void Dispose()=>Stop();
}
