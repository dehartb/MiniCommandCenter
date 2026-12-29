namespace MiniCommandCenter.Core;
public sealed class MarketOptions
{
 public bool Enabled {get;set;}=true;
 public string FmpApiKey {get;set;}="";
 public string CoinGeckoApiKey {get;set;}="";
 public string Symbols {get;set;}="AAPL,MSFT,GOOGL";
 public string IndexSymbols {get;set;}="^GSPC,^DJI,^IXIC";
 public string CryptoIds {get;set;}="bitcoin,ethereum";
}
