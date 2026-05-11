using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Xml.XPath;

class Program
{
    private const string AemetUrl = "https://www.aemet.es/xml/municipios_h/localidad_h_20076.xml";

    private const string CarpetaFitxategiak = @"C:\Eguraldia\Fitxategiak";
    private const string CarpetaLogak = @"C:\Eguraldia\Log-ak";

    private const string FitxategiIzena = "GaurkoEguraldia.txt";

    private static readonly Dictionary<string, string> EgoeraKlimatikoKodeak = new Dictionary<string, string>
    {
        { "11", "Oskarbi" },
        { "12", "Hodei gutxi" },
        { "13", "Hodei-tarteak" },
        { "14", "Hodeitsu" },
        { "15", "Oso hodeitsu" },
        { "16", "Estalia" },
        { "17", "Hodei altuak" },

        { "23", "Hodei-tarteak eta euri txikia" },
        { "24", "Hodeitsu, euri txikiarekin" },
        { "25", "Oso hodeitsu, euri txikiarekin" },
        { "26", "Estalia, euri txikiarekin" },
        { "43", "Hodei-tarteak eta euria" },
        { "44", "Hodeitsu, euriarekin" },
        { "45", "Oso hodeitsu, euriarekin" },
        { "46", "Estalia, euriarekin" },

        { "51", "Hodei-tarteak eta ekaitza" },
        { "52", "Hodeitsu, ekaitzarekin" },
        { "53", "Oso hodeitsu, ekaitzarekin" },
        { "54", "Estalia, ekaitzarekin" },
        { "71", "Hodei-tarteak, euria eta ekaitza" },
        { "72", "Hodeitsu, euria eta ekaitzarekin" },
        { "73", "Oso hodeitsu, euria eta ekaitzarekin" },
        { "74", "Estalia, euria eta ekaitzarekin" },

        { "33", "Hodei-tarteak eta elur txikia" },
        { "34", "Hodeitsu, elur txikiarekin" },
        { "35", "Oso hodeitsu, elur txikiarekin" },
        { "36", "Estalia, elur txikiarekin" },
        { "63", "Hodei-tarteak eta elurra" },
        { "64", "Hodeitsu, elurrarekin" },
        { "65", "Oso hodeitsu, elurrarekin" },
        { "66", "Estalia, elurrarekin" },

        { "81", "Lainoa" },
        { "82", "Behelainoa" },
        { "83", "Kalima" }
    };

    static async Task Main()
    {
        try
        {
            Directory.CreateDirectory(CarpetaFitxategiak);
            Directory.CreateDirectory(CarpetaLogak);

            string xmlContent = await DeskargatuXmlAsync();

            XDocument dokumentua = XDocument.Parse(xmlContent);

            string herria = dokumentua.XPathSelectElement("//nombre")?.Value.Trim() ?? "Ordizia";

            DateTime gaur = DateTime.Today;
            string gaurAemetFormatua = gaur.ToString("yyyy-MM-dd");

            XElement? gaurkoEguna = dokumentua.XPathSelectElement(
                $"//dia[@fecha={XPathLiteral(gaurAemetFormatua)}]"
            );

            if (gaurkoEguna == null)
            {
                throw new Exception($"Ez da aurkitu gaurko eguraldiaren daturik: {gaurAemetFormatua}");
            }

            string edukia = SortuFitxategiEdukia(gaur, herria, gaurkoEguna);

            string fitxategiBidea = Path.Combine(CarpetaFitxategiak, FitxategiIzena);

            await File.WriteAllTextAsync(fitxategiBidea, edukia, Encoding.UTF8);

            string logBidea = Path.Combine(CarpetaLogak, "exekuzioak.log");

            await File.AppendAllTextAsync(
                logBidea,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Fitxategia sortu edo berridatzi da: {fitxategiBidea}{Environment.NewLine}",
                Encoding.UTF8
            );

            Console.WriteLine($"Fitxategia sortu edo berridatzi da: {fitxategiBidea}");
        }
        catch (Exception ex)
        {
            Directory.CreateDirectory(CarpetaLogak);

            string errorFitxategia = Path.Combine(CarpetaLogak, "erroreak.log");

            string mezua =
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROREA: {ex.Message}{Environment.NewLine}";

            await File.AppendAllTextAsync(errorFitxategia, mezua, Encoding.UTF8);

            Console.WriteLine("Errorea gertatu da. Begiratu C:\\Eguraldia\\Log-ak\\erroreak.log");
        }
    }

    private static async Task<string> DeskargatuXmlAsync()
    {
        using HttpClient client = new HttpClient();

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 OrdiziaEguraldiaApp/1.0"
        );

        return await client.GetStringAsync(AemetUrl);
    }

    private static string SortuFitxategiEdukia(DateTime data, string herria, XElement eguna)
    {
        string tenperaturaMin = LortuTenperaturaMinimoa(eguna);
        string tenperaturaMax = LortuTenperaturaMaximoa(eguna);

        string egoeraKlimatikoa = LortuEgoeraKlimatikoNagusiaKodearekin(eguna);

        string euriProbabilitatea = LortuEgunekoBatezbestekoProbabilitatea(
            eguna,
            "prob_precipitacion"
        );

        string elurProbabilitatea = LortuEgunekoBatezbestekoProbabilitatea(
            eguna,
            "prob_nieve"
        );

        HaizeEmaitza haizea = LortuHaizeNagusia(eguna);

        StringBuilder sb = new StringBuilder();

        sb.AppendLine($"Eguna: {data:dd-MM-yyyy}");
        sb.AppendLine($"Herria: {herria}");
        sb.AppendLine();

        sb.AppendLine("Tenperatura:");
        sb.AppendLine($"Minimoa: {tenperaturaMin}");
        sb.AppendLine($"Maximoa: {tenperaturaMax}");
        sb.AppendLine();

        sb.AppendLine($"Egoera klimatikoa: {egoeraKlimatikoa}");
        sb.AppendLine();

        sb.AppendLine($"Euri probabilitatea: {euriProbabilitatea}");
        sb.AppendLine($"Elur probabilitatea: {elurProbabilitatea}");
        sb.AppendLine();

        sb.AppendLine("Haizea:");
        sb.AppendLine($"Norabidea -> {haizea.Norabidea}");
        sb.AppendLine($"Batezbesteko abiadura -> {haizea.BatezbestekoAbiadura}");

        return sb.ToString();
    }

    private static string LortuTenperaturaMinimoa(XElement eguna)
    {
        var tenperaturak = eguna
            .XPathSelectElements("temperatura")
            .Select(t => t.Value.Trim())
            .Where(v => int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();

        if (!tenperaturak.Any())
        {
            return "Ez dago daturik";
        }

        return tenperaturak.Min() + "ºC";
    }

    private static string LortuTenperaturaMaximoa(XElement eguna)
    {
        var tenperaturak = eguna
            .XPathSelectElements("temperatura")
            .Select(t => t.Value.Trim())
            .Where(v => int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();

        if (!tenperaturak.Any())
        {
            return "Ez dago daturik";
        }

        return tenperaturak.Max() + "ºC";
    }

    private static string LortuEgoeraKlimatikoNagusiaKodearekin(XElement eguna)
    {
        var kodeak = eguna
            .XPathSelectElements("estado_cielo")
            .Select((e, index) => new
            {
                Kodea = GarbituEgoeraKodea(e.Value),
                Index = index
            })
            .Where(e => !string.IsNullOrWhiteSpace(e.Kodea))
            .ToList();

        if (!kodeak.Any())
        {
            return "Ez dago daturik";
        }

        var kodeNagusia = kodeak
            .GroupBy(e => e.Kodea)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Min(e => e.Index))
            .First()
            .Key;

        if (EgoeraKlimatikoKodeak.TryGetValue(kodeNagusia, out string? testua))
        {
            return testua;
        }

        return $"Kode ezezaguna: {kodeNagusia}";
    }

    private static string GarbituEgoeraKodea(string balioa)
    {
        if (string.IsNullOrWhiteSpace(balioa))
        {
            return "";
        }

        string kodea = new string(
            balioa
                .Trim()
                .Where(char.IsDigit)
                .ToArray()
        );

        return kodea;
    }

    private static string LortuEgunekoBatezbestekoProbabilitatea(XElement eguna, string elementuIzena)
    {
        var balioak = Enumerable
            .Range(0, 24)
            .Select(ordua => LortuProbabilitateaZenbakiz(ordua, eguna, elementuIzena))
            .Where(balioa => balioa.HasValue)
            .Select(balioa => balioa!.Value)
            .ToList();

        if (!balioak.Any())
        {
            return "Ez dago daturik";
        }

        double batezbestekoa = balioak.Average();

        return FormateatuZenbakia(batezbestekoa) + "%";
    }

    private static double? LortuProbabilitateaZenbakiz(int ordua, XElement eguna, string elementuIzena)
    {
        XElement? elementua = eguna
            .XPathSelectElements($"{elementuIzena}[@periodo]")
            .FirstOrDefault(e =>
            {
                string? periodo = e.Attribute("periodo")?.Value;

                if (string.IsNullOrWhiteSpace(periodo))
                {
                    return false;
                }

                return OrduaPeriodoanDago(ordua, periodo);
            });

        if (elementua == null)
        {
            return null;
        }

        string balioa = elementua.Value.Trim();

        if (double.TryParse(
            balioa,
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out double zenbakia))
        {
            return zenbakia;
        }

        return null;
    }

    private static HaizeEmaitza LortuHaizeNagusia(XElement eguna)
    {
        var haizeak = eguna
            .XPathSelectElements("viento")
            .Select((v, index) => new
            {
                Norabidea = (v.XPathSelectElement("direccion")?.Value ?? "").Trim(),
                AbiaduraTestua = (v.XPathSelectElement("velocidad")?.Value ?? "").Trim(),
                Index = index
            })
            .Where(v => !string.IsNullOrWhiteSpace(v.Norabidea))
            .ToList();

        if (!haizeak.Any())
        {
            return new HaizeEmaitza
            {
                Norabidea = "Ez dago daturik",
                BatezbestekoAbiadura = "Ez dago daturik"
            };
        }

        var norabideNagusia = haizeak
            .GroupBy(h => h.Norabidea, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Min(h => h.Index))
            .First();

        string norabidea = norabideNagusia.Key;

        var abiadurak = norabideNagusia
            .Select(h => h.AbiaduraTestua)
            .Where(v => double.TryParse(
                v,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out _))
            .Select(v => double.Parse(
                v,
                NumberStyles.Any,
                CultureInfo.InvariantCulture))
            .ToList();

        if (!abiadurak.Any())
        {
            return new HaizeEmaitza
            {
                Norabidea = norabidea,
                BatezbestekoAbiadura = "Ez dago daturik"
            };
        }

        double batezbestekoa = abiadurak.Average();

        return new HaizeEmaitza
        {
            Norabidea = norabidea,
            BatezbestekoAbiadura = FormateatuZenbakia(batezbestekoa) + " Km/H"
        };
    }

    private static bool OrduaPeriodoanDago(int ordua, string periodo)
    {
        if (periodo.Length != 4)
        {
            return false;
        }

        string inicioTexto = periodo.Substring(0, 2);
        string finTexto = periodo.Substring(2, 2);

        bool inicioCorrecto = int.TryParse(
            inicioTexto,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out int inicio
        );

        bool finCorrecto = int.TryParse(
            finTexto,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out int fin
        );

        if (!inicioCorrecto || !finCorrecto)
        {
            return false;
        }

        if (inicio < 0 || inicio > 23 || fin < 0 || fin > 23)
        {
            return false;
        }

        if (inicio < fin)
        {
            return ordua >= inicio && ordua < fin;
        }

        if (inicio > fin)
        {
            return ordua >= inicio || ordua < fin;
        }

        return true;
    }

    private static string FormateatuZenbakia(double zenbakia)
    {
        if (Math.Abs(zenbakia - Math.Round(zenbakia)) < 0.0001)
        {
            return Math.Round(zenbakia).ToString("0", CultureInfo.InvariantCulture);
        }

        return zenbakia.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static string XPathLiteral(string value)
    {
        if (!value.Contains("'"))
        {
            return $"'{value}'";
        }

        if (!value.Contains("\""))
        {
            return $"\"{value}\"";
        }

        return "concat('" + value.Replace("'", "',\"'\",'") + "')";
    }

    private class HaizeEmaitza
    {
        public string Norabidea { get; set; } = "";
        public string BatezbestekoAbiadura { get; set; } = "";
    }
}