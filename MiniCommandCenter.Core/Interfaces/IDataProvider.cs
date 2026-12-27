namespace MiniCommandCenter.Core;
public interface IDataProvider<T> { string Id {get;} TimeSpan Interval {get;} Task<T> FetchAsync(CancellationToken ct); }
