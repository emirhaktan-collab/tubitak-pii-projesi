using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

var rng = new Random(42);

string projeKoku = ProjeKokunuBul();
string hamKlasor = Path.Combine(projeKoku, "veri_ham");
string ciktiDosya = Path.Combine(projeKoku, "veri_islenmis", "istemler_v1.json");

var hamDosyalar = Directory.GetFiles(hamKlasor, "*.json").OrderBy(f => f).ToList();
if (hamDosyalar.Count == 0)
{
    Console.WriteLine($"HATA: {hamKlasor} içinde hiç .json dosyası bulunamadı.");
    return;
}

var jsonAyar = new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNameCaseInsensitive = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

var sablonlar = new List<SablonKaydi>();
foreach (var dosya in hamDosyalar)
{
    var parca = JsonSerializer.Deserialize<List<SablonKaydi>>(File.ReadAllText(dosya, Encoding.UTF8), jsonAyar);
    if (parca != null) sablonlar.AddRange(parca);
}

var sonuclar = new List<IstemKaydi>();
var etiketRegex = new Regex(@"\{(TC_GECERLI|TC_HATALI|TEL|TEL_HATALI|EPOSTA|KARGO|SIPARIS)(_\d+)?\}");

int sayac = 1;
foreach (var s in sablonlar)
{
    var sb = new StringBuilder();
    var varliklar = new List<VarlikEtiketi>();
    var tekrarOnbellek = new Dictionary<string, (string Deger, string? Tur, bool Gecerli)>();

    int sonIndeks = 0;
    foreach (Match m in etiketRegex.Matches(s.Metin))
    {
        sb.Append(s.Metin.AsSpan(sonIndeks, m.Index - sonIndeks));

        string tamEtiket = m.Value;
        string anaTur = m.Groups[1].Value;
        bool tekrarli = m.Groups[2].Success;

        (string deger, string? veriTuru, bool gecerli) uretilen;
        if (tekrarli && tekrarOnbellek.TryGetValue(tamEtiket, out var kayitli))
            uretilen = kayitli;
        else
        {
            uretilen = DegerUret(anaTur, rng);
            if (tekrarli) tekrarOnbellek[tamEtiket] = uretilen;
        }

        int baslangic = sb.Length;
        sb.Append(uretilen.deger);
        int bitis = sb.Length;

        if (uretilen.veriTuru != null)
            varliklar.Add(new VarlikEtiketi(baslangic, bitis, uretilen.veriTuru, true, uretilen.gecerli));

        sonIndeks = m.Index + m.Length;
    }

    sb.Append(s.Metin.AsSpan(sonIndeks));

    sonuclar.Add(new IstemKaydi(
        $"ISTEM_{sayac:D4}",
        sb.ToString(),
        s.Senaryo,
        s.SablonAilesi,
        "atanmadi",
        s.UretimBicimi,
        varliklar,
        new KontrolBilgisi("Emir", "Omer", "", "v1.0", "")
    ));
    sayac++;
}

File.WriteAllText(ciktiDosya, JsonSerializer.Serialize(sonuclar, jsonAyar), Encoding.UTF8);

int temizSayisi = sonuclar.Count(x => x.Varliklar.Count == 0);
int tcSayisi = sonuclar.SelectMany(x => x.Varliklar).Count(v => v.VeriTuru == "TC_KIMLIK");
int telSayisi = sonuclar.SelectMany(x => x.Varliklar).Count(v => v.VeriTuru == "TELEFON");
int epostaSayisi = sonuclar.SelectMany(x => x.Varliklar).Count(v => v.VeriTuru == "EPOSTA");

Console.WriteLine($"Tamamlandı! Toplam {sonuclar.Count} istem ({hamDosyalar.Count} dosyadan) -> {ciktiDosya}");
Console.WriteLine($"Dağılım -> PII içermeyen: {temizSayisi} | TC_KIMLIK: {tcSayisi} | TELEFON: {telSayisi} | EPOSTA: {epostaSayisi}");

static (string Deger, string? Tur, bool Gecerli) DegerUret(string etiket, Random rng) => etiket switch
{
    "TC_GECERLI" => (TcUret(rng, gecerli: true), "TC_KIMLIK", true),
    "TC_HATALI"  => (TcUret(rng, gecerli: false), "TC_KIMLIK", false),
    "TEL"        => (TelefonUret(rng, gecerli: true), "TELEFON", true),
    "TEL_HATALI" => (TelefonUret(rng, gecerli: false), "TELEFON", false),
    "EPOSTA"     => (EpostaUret(rng), "EPOSTA", true),
    "KARGO"      => (RastgeleRakam(rng, 11), null, true),
    "SIPARIS"    => (RastgeleRakam(rng, 10), null, true),
    _ => ("", null, true)
};

static string TcUret(Random rng, bool gecerli)
{
    int[] d = new int[11];
    d[0] = rng.Next(1, 10);
    for (int i = 1; i < 9; i++) d[i] = rng.Next(0, 10);

    int tek = d[0] + d[2] + d[4] + d[6] + d[8];
    int cift = d[1] + d[3] + d[5] + d[7];
    d[9] = (((tek * 7 - cift) % 10) + 10) % 10;
    d[10] = (tek + cift + d[9]) % 10;

    if (!gecerli) d[10] = (d[10] + 1) % 10;
    return string.Concat(d);
}

static string TelefonUret(Random rng, bool gecerli)
{
    string[] operatorler = ["530", "532", "535", "542", "544", "552", "555"];
    string op = operatorler[rng.Next(operatorler.Length)];
    string p1 = rng.Next(100, 1000).ToString();
    string p2 = rng.Next(10, 100).ToString();
    string p3 = rng.Next(10, 100).ToString();

    if (!gecerli) return $"0{op} {p1} {p2}";

    return rng.Next(4) switch
    {
        0 => $"0{op} {p1} {p2} {p3}",
        1 => $"+90 {op} {p1} {p2} {p3}",
        2 => $"0{op}{p1}{p2}{p3}",
        _ => $"{op}-{p1}-{p2}{p3}"
    };
}

static string EpostaUret(Random rng)
{
    string[] adlar = ["ahmet", "mehmet", "ayse", "fatma", "can", "elif", "burak", "zeynep", "emre", "selin", "murat", "deniz", "kerem", "melis"];
    string[] soyadlar = ["yilmaz", "kaya", "demir", "celik", "sahin", "ozkan", "aydin", "arslan", "koc", "kurt", "aksoy", "polat", "dogan", "yildiz"];
    string[] alanlar = ["ornek.com", "deneme.org", "testmail.tr"];

    return $"{adlar[rng.Next(adlar.Length)]}.{soyadlar[rng.Next(soyadlar.Length)]}{rng.Next(1, 99)}@{alanlar[rng.Next(alanlar.Length)]}";
}

static string RastgeleRakam(Random rng, int uzunluk)
{
    var sb = new StringBuilder(uzunluk);
    sb.Append(rng.Next(1, 10));
    for (int i = 1; i < uzunluk; i++) sb.Append(rng.Next(0, 10));
    return sb.ToString();
}

static string ProjeKokunuBul()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "veri_ham")))
            return dir.FullName;
        dir = dir.Parent;
    }
    return Directory.GetCurrentDirectory();
}

record SablonKaydi(string Metin, string Senaryo, string SablonAilesi, string UretimBicimi);
record VarlikEtiketi(int Baslangic, int Bitis, string VeriTuru, bool MaskelemeGereksinimi, bool BicimGecerliligi);
record KontrolBilgisi(string Etiketleyen, string KontrolEden, string UyusmazlikNotu, string Surum, string DosyaOzeti);
record IstemKaydi(string Id, string Metin, string Senaryo, string SablonAilesi, string Kume, string UretimBicimi, List<VarlikEtiketi> Varliklar, KontrolBilgisi Kontrol);