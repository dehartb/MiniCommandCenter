namespace MiniCommandCenter.Core;
public record MarketQuote(string Symbol,string Name,double? Price,double? Change,double? ChangePercent,string Source);
public record MarketInfo(IReadOnlyList<MarketQuote> Indices,IReadOnlyList<MarketQuote> Stocks,IReadOnlyList<MarketQuote> Crypto,DateTimeOffset Updated,string StockStatus,string CryptoStatus);
