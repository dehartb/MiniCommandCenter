namespace MiniCommandCenter.Core;
public record NetworkInfo(string Adapter,string Type,string Ip,string Gateway,double LinkMbps,double DownMbps,double UpMbps,string WifiSignal);
