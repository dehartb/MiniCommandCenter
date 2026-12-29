using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Modules;
public sealed class MarketProvider : IDataProvider<MarketInfo>
{
 private readonly HttpClient http;
 private readonly Func<MarketOptions> options;
 public string Id=>"Markets";
 public TimeSpan Interval=>TimeSpan.FromMinutes(60);
 public MarketProvider(HttpClient client,Func<MarketOptions> settings){http=client;options=settings;}
 public static string[] Parse(string? input,int max=8)=> (input??"").Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Where(x=>x.Length>0&&x.Length<=24&&x.All(c=>char.IsAsciiLetterOrDigit(c)||c is '.' or '^' or '-' or '_')).Distinct(StringComparer.OrdinalIgnoreCase).Take(max).ToArray();
 public async Task<MarketInfo> FetchAsync(CancellationToken ct)
 {
  var o=options();var stocks=new List<MarketQuote>();var indices=new List<MarketQuote>();var crypto=new List<MarketQuote>();
  string stockStatus="FMP key not configured",cryptoStatus="CoinGecko key not configured";
  if(!string.IsNullOrWhiteSpace(o.FmpApiKey))
  {
   stockStatus="Available";
   foreach(var (symbol,isIndex) in Parse(o.IndexSymbols).Select(x=>(x,true)).Concat(Parse(o.Symbols).Select(x=>(x,false))))
   {
    try
    {
     var url="https://financialmodelingprep.com/stable/quote?symbol="+Uri.EscapeDataString(symbol)+"&apikey="+Uri.EscapeDataString(o.FmpApiKey);
     using var req=new HttpRequestMessage(HttpMethod.Get,url);
     using var res=await http.SendAsync(req,ct);res.EnsureSuccessStatusCode();
     using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
     if(doc.RootElement.ValueKind!=JsonValueKind.Array||doc.RootElement.GetArrayLength()==0)continue;
     var row=doc.RootElement[0];
     static double? N(JsonElement r,string k)=>r.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetDouble():null;
     static string S(JsonElement r,string k)=>r.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
     var quote=new MarketQuote(symbol,S(row,"name"),N(row,"price"),N(row,"change"),N(row,"changePercentage")??N(row,"changesPercentage"),"FMP");
     if(isIndex)indices.Add(quote);else stocks.Add(quote);
    }
    catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}
    catch(Exception ex){stockStatus="Some quotes unavailable: "+ex.Message.Split('\n')[0];}
   }
  }
  if(!string.IsNullOrWhiteSpace(o.CoinGeckoApiKey))
  {
   try
   {
    var ids=Parse(o.CryptoIds,10).Select(x=>x.ToLowerInvariant()).ToArray();
    if(ids.Length>0)
    {
     var url="https://api.coingecko.com/api/v3/simple/price?ids="+Uri.EscapeDataString(string.Join(',',ids))+"&vs_currencies=usd&include_24hr_change=true";
     using var req=new HttpRequestMessage(HttpMethod.Get,url);req.Headers.TryAddWithoutValidation("x-cg-demo-api-key",o.CoinGeckoApiKey);
     using var res=await http.SendAsync(req,ct);res.EnsureSuccessStatusCode();
     using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
     foreach(var id in ids)if(doc.RootElement.TryGetProperty(id,out var item))
     {
      double? price=item.TryGetProperty("usd",out var p)&&p.ValueKind==JsonValueKind.Number?p.GetDouble():null;
      double? pct=item.TryGetProperty("usd_24h_change",out var c)&&c.ValueKind==JsonValueKind.Number?c.GetDouble():null;
      crypto.Add(new MarketQuote(id.ToUpperInvariant(),id,price,null,pct,"CoinGecko"));
     }
    }
    cryptoStatus="Available";
   }
   catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}
   catch(Exception ex){cryptoStatus="Crypto unavailable: "+ex.Message.Split('\n')[0];}
  }
  return new(indices,stocks,crypto,DateTimeOffset.UtcNow,stockStatus,cryptoStatus);
 }
}
