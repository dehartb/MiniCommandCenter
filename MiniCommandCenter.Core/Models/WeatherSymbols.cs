namespace MiniCommandCenter.Core;
public static class WeatherSymbols
{
 public static string For(int code,bool day=true)=>code switch
 {0 or 1=>day?"☀":"☾",2=>day?"⛅":"☾",3=>"☁",45 or 48=>"≋",51 or 53 or 55 or 56 or 57 or 61 or 63 or 65 or 66 or 67 or 80 or 81 or 82=>"☂",71 or 73 or 75 or 77 or 85 or 86=>"❄",95 or 96 or 99=>"⚡",_=>"◇"};
}
