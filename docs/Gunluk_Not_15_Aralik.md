# TÜBİTAK 2209-A Proje Günlüğü — 15 Aralık

## 1. Projemizin Ana Mantığı Ne? (Biz Neyi Çözüyoruz?)

* **Sorun (Shadow AI / Gölge Yapay Zekâ):** Şirket çalışanları işlerini hızlandırmak için kurumun veya bilgi işlem departmanının haberi olmadan ChatGPT, Claude gibi dış yapay zekâ araçlarına metin yapıştırıyor ("şu maili düzelt", "şu şikayeti özetle" gibi). Bunu yaparken farkında olmadan müşterilerin veya personelin **T.C. kimlik, telefon ve e-posta** bilgilerini dış sunuculara sızdırıyorlar.
* **Bizim Çözümümüz:** Kullanıcının kendi bilgisayarında yerel çalışan (internete veya dış yapay zekâ servisine metin göndermeyen) hafif bir **C# uygulaması** geliştireceğiz. Kullanıcı metni yapay zekâya atmadan önce bizim programa verecek; program T.C. kimlik, telefon ve e-posta bilgilerini yakalayıp `[TC_KIMLIK_1]`, `[TELEFON_1]`, `[EPOSTA_1]` şeklinde maskeleyecek.
* **Bilimsel Sorumuz:** Sadece düzenli ifade (Regex) kullanıldığında program, 11 haneli kargo kodunu T.C. kimlik sanıp yanlış alarm verebiliyor. Biz şunu ölçüyoruz: Regex'in üstüne **biçim doğrulama** (örneğin T.C. kimlik matematik kontrolü) ve **yakın sözcük bağlamı** (yanında "kargo" mu yazıyor yoksa "kimlik" mi yazıyor) eklersek yanlış alarmlar azalır mı ve gerçek kişisel verileri yakalama başarısı korunur mu?
* **Neden Veri Seti Hazırlıyoruz?** Geliştireceğimiz C# motorunu test etmek ve bilimsel olarak kanıtlamak için gerçek insan verisi kullanmamız hem yasal hem de etik açıdan uygun değil. Bu yüzden projede söz verdiğimiz gibi en az **1.200 adet sahte (sentetik) Türkçe metin** üretiyoruz. İlk ay hedefimiz bunun yarısı olan **600 metin**.

---

## 2. Bugün Bilgisayarda ve GitHub'da Ne Kurduk?

1. **GitHub'da Private (Gizli) Repo Açtık (`tubitak-pii-projesi`):**
   * **Neden Private?** Veri seti dışarıya açılmasın diye.
   * **Neden sadece Ömer'i ekledik, Enes'i eklemedik?** Bilimsel bir kural gereği, tespit motorunu kodlayan kişi (Enes) kapalı test kümesini önceden görmemeli. Eğer görürse kurallarını o metinlere göre ezberletmiş olur ve deney geçersiz sayılır. Bu yüzden veri reposunda sadece Emir (üreten) ve Ömer (kontrol eden) var; Enes kendi ayrı reposunda çalışacak.

2. **Bilgisayara Git Kurduk ve Projeyi `C:\Projeler` İçine Çektik:**
   * Masaüstü OneDrive'a bağlı olduğu için dosya senkronizasyon çakışması yaşanmasın diye repoyu temiz bir dizin olan `C:\Projeler\tubitak-pii-projesi` içine klonladık.
   * `git config` ile GitHub commit kimliğini tanımladık.

3. **4 Temel Klasör Oluşturduk:**
   * `docs`: Projenin kuralları ve günlük notları burada duruyor. Bugün içine `Etiketleme_Rehberi_v1.md` dosyasını ekledik. Bu rehber Emir ve Ömer'in ortak kurallarını belirler (örneğin: e-posta sonundaki nokta aralığa dahil edilmez, `+90` dahil edilir, biçim hatalı T.C. yine etiketlenir ama `bicimGecerliligi: false` olur, kargo/sipariş kodu etiketlenmez).
   * `veri_ham`: İçinde `{TC_GECERLI}`, `{TEL}`, `{KARGO}` gibi yer tutucular barındıran ham şablon dosyalarımız bulunuyor (`sablonlar.json`, `parti_02.json` ... `parti_07.json`).
   * `araclar/VeriUretici`: Bugün yazdığımız, ham şablonları otomatik olarak işlenmiş veri setine çeviren C# konsol uygulaması (`Program.cs`).
   * `veri_islenmis`: C# aracının Ek 1 şemasına birebir uygun şekilde ve hatasız karakter indeksleriyle ürettiği nihai veri dosyası (`istemler_v1.json`) buraya kaydediliyor.

---

## 3. C# Aracı (`Program.cs`) Arka Planda Ne Yapıyor?

600 metindeki her verinin kaçıncı karakterde başlayıp kaçıncı karakterde bittiğini elle saymak hem çok zaman alır hem de indeks kayması hatalarına yol açar. Yazdığımız C# programı bunu otomatik ve hatasız yapıyor:

1. **Tüm Ham Dosyaları Birleştirir:** `veri_ham` klasöründeki bütün `.json` dosyalarını sırayla okur (şu an 7 dosya = 300 şablon).
2. **Sabit Tohum (`new Random(42)`) Kullanır:** Rastgele değerleri sabit bir tohumla ürettiği için program yarın başka bir bilgisayarda çalıştırılsa bile birebir aynı sahte veriler oluşur (tekrar üretilebilirlik).
3. **Yer Tutucuları Sahte Veriye Dönüştürür:**
   * `{TC_GECERLI}`: T.C. Kimlik Numarası 10. ve 11. hane kontrol algoritmasına uyan, rastgele sahte 11 haneli numara üretir.
   * `{TC_HATALI}`: Son hanesi kasıtlı olarak bozulmuş 11 haneli numara üretir ve `bicimGecerliligi: false` işaretler.
   * `{TEL}`: Türkiye cep telefonu numaralarını farklı biçimlerde (`0532 111 22 33`, `+90 532 ...`, bitişik veya tireli) çeşitlendirir. `{TEL_HATALI}` eksik haneli hatalı numara üretir.
   * `{EPOSTA}`: Yalnızca örnek alan adlarıyla (`ornek.com`, `deneme.org`, `testmail.tr`) sahte e-posta üretir.
   * Tekrarlı etiketler (`{TC_GECERLI_1}`, `{TEL_1}`, `{EPOSTA_1}`): Aynı metinde birden fazla geçiyorsa ilk üretilen değeri hafızada tutup ikinci yere de aynısını yazar.
   * `{KARGO}` (11 hane) ve `{SIPARIS}` (10 hane): Metnin içine sayı yazar ancak `varliklar` listesine **eklemez**. Bunlar tespit motorunu sınamak için eklenen zor negatif (tuzak) örneklerdir.
4. **Milimetrik İndeks Hesaplar:** Her sahte veriyi metne eklemeden hemen önce başlangıç (`baslangic`), ekledikten hemen sonra bitiş (`bitis`) karakter konumunu kaydeder. Böylece `metin.Substring(baslangic, bitis - baslangic)` her zaman tam varlığı verir.
5. **Çıktı ve Özet Üretir:** Tüm kayıtları `veri_islenmis/istemler_v1.json` dosyasına yazar ve ekranda kaç temiz metin, kaç T.C. kimlik, kaç telefon ve kaç e-posta üretildiğini özetler.

---

## 4. Şu An Neredeyiz ve Sıradaki Adımlar Neler?

* **Bugünkü Kazanç:** 5 günlük sıkıştırılmış planın hem **1. gününü (kurulum, rehber ve veri üretici)** hem de **2. gününü (ilk 300 istem)** tek gecede tamamladık. Şu an GitHub'a yedeklenmiş, 4 farklı senaryoyu ve tüm uç durumları kapsayan **300 adet Ek 1 uyumlu Türkçe istem** hazır.
* **Emir'in Sıradaki İşleri:**
  1. `istemler_v1.json` içindeki metinleri hızlıca gözden geçirip gerçek kişi/hesap bilgisi bulunmadığını doğrulamak.
  2. Ömer'e ilk 300 istemin hazır olduğunu bildirip bağımsız kontrol sürecini başlatmak.
  3. 6 yeni 50'lik parti (`parti_08.json` – `parti_13.json`) daha ekleyerek toplamı 1. ay hedefi olan **600 isteme** tamamlamak.
* **Ömer'in İşleri:** Rehberi onaylamak, 600 istemi bağımsız olarak kontrol edip uzlaştırma öncesi uyuşma oranını (%95+ hedefi) hesaplamak, kopya kontrolü yapmak ve şablon ailelerine göre `%50 geliştirme / %25 doğrulama / %25 kapalı test` şeklinde bölüp kapalı testi kilitlemek.
* **Enes'in İşleri:** Kendi ayrı reposunda C#/.NET çözümünü kurmak, Sürüm A (Yalnız Regex) ve Sürüm B (Regex + Biçim Doğrulama) kodlarını tamamlamak ve Python + Microsoft Presidio (Sürüm D) ortamını hedef 3 tür için sabitlemek.