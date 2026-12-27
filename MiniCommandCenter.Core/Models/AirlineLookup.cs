namespace MiniCommandCenter.Core;
/// <summary>Small offline callsign-prefix lookup. A match is indicative, not verified ownership.</summary>
public static class AirlineLookup
{
 private static readonly IReadOnlyDictionary<string,string> Known=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
 {
  ["DAL"]="Delta Air Lines",["SWA"]="Southwest Airlines",["UAL"]="United Airlines",
  ["AAL"]="American Airlines",["JBU"]="JetBlue",["ASA"]="Alaska Airlines",
  ["FFT"]="Frontier Airlines",["NKS"]="Spirit Airlines",["SKW"]="SkyWest Airlines",
  ["RPA"]="Republic Airways",["ENY"]="Envoy Air",["EDV"]="Endeavor Air",
  ["BAW"]="British Airways",["ACA"]="Air Canada",["DLH"]="Lufthansa",

  ["AAY"]="Allegiant Air",["HAL"]="Hawaiian Airlines",["FDX"]="FedEx Express",
  ["UPS"]="UPS Airlines",["GTI"]="Atlas Air",["ABX"]="ABX Air",
  ["EIN"]="Aer Lingus",["AFL"]="Aeroflot",["AMX"]="Aeromexico",
  ["AVA"]="Avianca",["CCA"]="Air China",["AIC"]="Air India",
  ["ANZ"]="Air New Zealand",["ANA"]="All Nippon Airways",["AAR"]="Asiana Airlines",
  ["AUA"]="Austrian Airlines",["AZU"]="Azul Brazilian Airlines",["BEL"]="Brussels Airlines",
  ["CPA"]="Cathay Pacific",["CAL"]="China Airlines",["CES"]="China Eastern Airlines",
  ["CSN"]="China Southern Airlines",["CMP"]="Copa Airlines",["EZY"]="easyJet",
  ["MSR"]="EgyptAir",["ELY"]="El Al",["UAE"]="Emirates",
  ["ETH"]="Ethiopian Airlines",["ETD"]="Etihad Airways",["EWG"]="Eurowings",
  ["EVA"]="EVA Air",["FIN"]="Finnair",["GIA"]="Garuda Indonesia",
  ["GLO"]="GOL Linhas Aereas",["GFA"]="Gulf Air",["CHH"]="Hainan Airlines",
  ["HVN"]="Vietnam Airlines",["IBE"]="Iberia",["ICE"]="Icelandair",
  ["KAL"]="Korean Air",["SIA"]="Singapore Airlines",["THY"]="Turkish Airlines",
  ["QTR"]="Qatar Airways",["WJA"]="WestJet",["VIR"]="Virgin Atlantic",
  ["AFR"]="Air France",["KLM"]="KLM",["QFA"]="Qantas"
 };
 public static string? Identify(string? callsign)
 {
  if(string.IsNullOrWhiteSpace(callsign))return null;
  string text=callsign.Trim().ToUpperInvariant();
  if(text.Length<4||!char.IsDigit(text[3]))return null;
  return Known.TryGetValue(text[..3],out var name)?name:null;
 }
}
