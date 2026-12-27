namespace MiniCommandCenter.Core;
public record ForecastHour(string Time,double Temperature,double PrecipitationProbability,int WeatherCode=-1,bool IsDay=true);
public record ForecastDay(string Date,double High,double Low,double Uv,string Sunrise,string Sunset,int WeatherCode=-1);
public record WeatherInfo(double Temp,double Feels,string Condition,string Zone,
 double? Humidity=null,double? DewPoint=null,double? WindMph=null,double? WindDirection=null,double? PressureHpa=null,
 IReadOnlyList<ForecastHour>? Hours=null,IReadOnlyList<ForecastDay>? Days=null,int WeatherCode=-1,bool IsDay=true);
public record AirQualityInfo(double? UsAqi,double? Pm25);
