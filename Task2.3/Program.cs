using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;

public class IpData
{
    [JsonProperty("ip")]
    public string Ip { get; set; }

    [JsonProperty("city")]
    public string City { get; set; }

    [JsonProperty("region")]
    public string Region { get; set; }

    [JsonProperty("country")]
    public string Country { get; set; }

    [JsonProperty("loc")]
    public string Location { get; set; }

    [JsonProperty("org")]
    public string Organization { get; set; }

    [JsonProperty("postal")]
    public string Postal { get; set; }

    [JsonProperty("timezone")]
    public string Timezone { get; set; }
}

class Program
{
    private static readonly HttpClient httpClient = new HttpClient();

    static async Task Main(string[] args)
    {
        // 1. Загружаем IP из хардкода (Cloud.Mail.Ru не даёт прямой доступ)
        var ipAddresses = new List<string>
        {
            "5.18.233.41",
            "46.147.120.9",
            "91.203.56.188",
            "89.163.214.77",
            "138.201.95.12",
            "54.182.91.203",
            "51.158.102.66",
            "133.242.187.19",
            "3.120.54.98",
            "177.72.34.90",
            "203.12.89.45"
        };

        Console.WriteLine($" Загружено {ipAddresses.Count} IP-адресов.");

        // 2. Анализируем
        await AnalyzeIpAddressesAsync(ipAddresses);

        Console.WriteLine("\nНажмите любую клавишу для выхода...");
        Console.ReadKey();
    }

    static async Task<IpData> GetIpDataAsync(string ip)
    {
        string url = $"https://ipinfo.io/{ip}/json";

        try
        {
            string json = await httpClient.GetStringAsync(url);

            // Проверяем, не вернулась ли ошибка (например, {"error":{...}})
            if (json.Contains("\"error\":"))
            {
                Console.WriteLine($"API ошибка для {ip}");
                return null;
            }

            var data = JsonConvert.DeserializeObject<IpData>(json);
            if (data == null)
            {
                Console.WriteLine($" Не удалось десериализовать IP {ip}");
                return null;
            }

            // Исправление для C# 7.3: вместо data.Ip ??= ip;
            if (string.IsNullOrEmpty(data.Ip))
            {
                data.Ip = ip;
            }

            return data;
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($" Ошибка сети для {ip}: {ex.Message}");
            return null;
        }
        catch (JsonException ex)
        {
            Console.WriteLine($" Ошибка JSON для {ip}: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($" Исключение для {ip}: {ex.Message}");
            return null;
        }
    }

    static async Task AnalyzeIpAddressesAsync(List<string> ips)
    {
        var countryCounts = new Dictionary<string, int>();
        var countryCities = new Dictionary<string, HashSet<string>>();

        Console.WriteLine("\n Обработка IP-адресов...");

        foreach (var ip in ips)
        {
            Console.Write($"  {ip} → ");
            var data = await GetIpDataAsync(ip);

            if (data == null || data.Country == null)
            {
                Console.WriteLine("нет данных");
                continue;
            }

            string country = data.Country.Trim();
            if (!string.IsNullOrEmpty(country))
            {
                // Исправление для C# 7.3: вместо GetValueOrDefault
                if (countryCounts.ContainsKey(country))
                {
                    countryCounts[country] = countryCounts[country] + 1;
                }
                else
                {
                    countryCounts[country] = 1;
                }

                if (!string.IsNullOrEmpty(data.City))
                {
                    if (!countryCities.ContainsKey(country))
                        countryCities[country] = new HashSet<string>();

                    countryCities[country].Add(data.City.Trim());
                }
            }

            Console.WriteLine($"Страна: {country}, Город: {data.City ?? "—"}");
        }

        // 3. Вывод стран и количества
        Console.WriteLine("\n СТРАНЫ И КОЛИЧЕСТВО IP:");

        if (countryCounts.Count == 0)
        {
            Console.WriteLine("Нет данных о странах.");
            return;
        }

        // Сортируем по убыванию количества
        var sortedCountries = countryCounts.OrderByDescending(x => x.Value).ToList();

        foreach (var kv in sortedCountries)
        {
            Console.WriteLine($"{kv.Key} — {kv.Value}");
        }

        // 4. Самая частая страна
        var mostCountry = sortedCountries.First().Key;
        Console.WriteLine($"\n Самая частая страна: {mostCountry} ({countryCounts[mostCountry]} IP)");

        // Города этой страны
        if (countryCities.ContainsKey(mostCountry) && countryCities[mostCountry].Count > 0)
        {
            Console.WriteLine($"  Города в {mostCountry}:");
            foreach (var city in countryCities[mostCountry].OrderBy(c => c))
                Console.WriteLine($"   {city}");
        }
        else
        {
            Console.WriteLine($"  Города для {mostCountry} не указаны.");
        }
    }
}