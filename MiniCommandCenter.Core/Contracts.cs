using System;
using System.Threading;
using System.Threading.Tasks;
namespace MiniCommandCenter.Core;
public enum DataStatus { Loading, Available, Stale, Unavailable, Error }
public sealed record Snapshot<T>(T? Data, DateTimeOffset UpdatedAt, DataStatus Status, string? Error = null);
public interface IDataProvider<T> { string Id { get; } TimeSpan Interval { get; } Task<T> FetchAsync(CancellationToken ct); }
public interface IModule { string Id { get; } string DisplayName { get; } }
public interface IWidget { string Id { get; } string Title { get; } string ModuleId { get; } }
public record SystemInfo(double CpuPercent, double UsedRamGb, double TotalRamGb, double UsedDiskGb, double TotalDiskGb, string Network, TimeSpan Uptime);
public record WeatherInfo(double TemperatureF, double FeelsLikeF, string Condition, string TimeZoneId);
public record PlaceInfo(double Latitude, double Longitude, string Label, string? TimeZoneId);
