using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
namespace MiniCommandCenter;
public sealed record WeatherInfo(double Temperature, double FeelsLike, string Condition, string? TimeZone);
public static class WeatherService
{
 private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(12) };
 public static async Task<WeatherInfo> GetAsync(LocationInfo location)
 {
  string lat = location.Latitude.ToString(CultureInfo.InvariantCulture), lon = location.Longitude.ToString(CultureInfo.InvariantCulture);
  string url = $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,apparent_temperature,weather_code&temperature_unit=fahrenheit&timezone=auto&forecast_days=1";
  using var doc = JsonDocument.Parse(await Client.GetStringAsync(url));
  var root = doc.RootElement; var current = root.GetProperty("current");
  int code = current.GetProperty("weather_code").GetInt32();
  return new WeatherInfo(current.GetProperty("temperature_2m").GetDouble(), current.GetProperty("apparent_temperature").GetDouble(), Describe(code), root.GetProperty("timezone").GetString());
 }
 private static string Describe(int code) => code switch { 0 => "Clear", 1 => "Mostly clear", 2 => "Partly cloudy", 3 => "Cloudy", 45 or 48 => "Fog", 51 or 53 or 55 => "Drizzle", 56 or 57 => "Freezing drizzle", 61 or 63 or 65 => "Rain", 66 or 67 => "Freezing rain", 71 or 73 or 75 or 77 => "Snow", 80 or 81 or 82 => "Rain showers", 85 or 86 => "Snow showers", 95 or 96 or 99 => "Thunderstorm", _ => "Unknown" };
}
