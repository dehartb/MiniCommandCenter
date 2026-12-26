using MiniCommandCenter.Core;
namespace MiniCommandCenter.Infrastructure;
public sealed class ProviderScheduler<T> : IDisposable
{
 private readonly IDataProvider<T> provider;
 private readonly Action<Snapshot<T>> onUpdate;
 private CancellationTokenSource? cts;
 private Snapshot<T>? last;
 public Snapshot<T>? Last => last;
 public bool Running => cts is not null;
 public ProviderScheduler(IDataProvider<T> provider,Action<Snapshot<T>> onUpdate) { this.provider=provider;this.onUpdate=onUpdate; }
 public void Start()
 {
  if(cts is not null) return;
  cts=new CancellationTokenSource();
  _=RunAsync(cts.Token);
 }
 private async Task RunAsync(CancellationToken token)
 {
  using var timer=new PeriodicTimer(provider.Interval);
  try { do { await PollAsync(token); } while(await timer.WaitForNextTickAsync(token)); }
  catch(OperationCanceledException) when(token.IsCancellationRequested) { }
 }
 private async Task PollAsync(CancellationToken token)
 {
  try { var data=await provider.FetchAsync(token); if(token.IsCancellationRequested)return; last=new Snapshot<T>(data,DateTimeOffset.UtcNow,DataStatus.Available); onUpdate(last); }
  catch(OperationCanceledException) when(token.IsCancellationRequested) { }
  catch(Exception ex) { if(token.IsCancellationRequested)return; last=new Snapshot<T>(last is null ? default : last.Data,last?.UpdatedAt??DateTimeOffset.UtcNow,last is null ? DataStatus.Error : DataStatus.Stale,ex.Message);onUpdate(last); }
 }
 public void Stop() { var old=cts;cts=null;old?.Cancel(); /* loop disposes timer; cancellation source retained until no readers */ }
 public void Dispose()=>Stop();
}
