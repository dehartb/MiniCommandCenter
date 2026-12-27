namespace MiniCommandCenter.Core;
public record Snapshot<T>(T? Data, DateTimeOffset Updated, DataStatus Status, string? Error = null);
