namespace MiniCommandCenter.Core;
public record Aircraft(string Callsign,string Icao24,double DistanceMiles,double? AltitudeFeet,double? SpeedMph,double? HeadingDegrees);
public record AircraftInfo(IReadOnlyList<Aircraft> Nearby,int RadiusMiles,DateTimeOffset Updated);
public record IssInfo(double Latitude,double Longitude,double AltitudeMiles,double SpeedMph,double DistanceMiles,string Visibility,DateTimeOffset Updated);
