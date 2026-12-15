# TÜBİTAK 2209-A — Kişisel Veri Etiketleme Rehberi (v1.0)

## 1. Kapsam ve Veri Türleri
Yalnızca aşağıdaki 3 veri türü etiketlenir. Ad-soyad, adres, plaka, IBAN vb. kapsam dışındadır:
- `TC_KIMLIK`: 11 haneli T.C. Kimlik Numaraları
- `TELEFON`: Türkiye cep/sabit telefon numaraları
- `EPOSTA`: E-posta adresleri

## 2. Karakter Aralığı Kuralı
- Başlangıç ve bitiş indeksleri `[baslangic, bitis)` standardındadır (`baslangic` dahil, `bitis` hariç).
- Örnek: `metin.Substring(baslangic, bitis - baslangic)` doğrudan varlığın kendisini verir.

## 3. Sınır ve Noktalama Kuralları
1. **Noktalama İşaretleri:** Varlığın hemen sonundaki nokta (`.`), virgül (`,`), iki nokta (`:`), soru işareti (`?`) veya parantezler aralığa **dahil edilmez**.
2. **Telefon Bütünlüğü:** `+90`, `0` ön eki ve numaralar arasındaki boşluk/tireler tek bir `TELEFON` aralığı olarak alınır (ör. `+90 532 111 22 33`).
3. **Biçim Hatalı Kişisel Veri:** Metinde açıkça kimlik/telefon olarak belirtilen ancak yazım hatası veya kontrol basamağı hatası içeren değerler yine de etiketlenir; `maskeleme_gereksinimi: true`, `bicim_gecerliligi: false` olarak işaretlenir.
4. **Zor Negatifler (Sipariş / Kargo Kodu):** 10–11 haneli olsa bile bağlamdan sipariş, kargo, takip veya belge numarası olduğu anlaşılan sayılar `varliklar` listesine **eklenmez**.
5. **Gerçek Veri Yasağı:** Gerçek kişi, kurum veya hesap bilgisi kesinlikle kullanılmaz. E-postalarda yalnızca örnek alan adları (`ornek.com`, `deneme.org`, `testmail.tr`) kullanılır.

## 4. Kontrol ve Uzlaştırma
- Tüm istemler Emir tarafından üretilip etiketlenir, Ömer tarafından bağımsız olarak kontrol edilir.
- Uzlaştırma öncesi tam aralık ve tür uyuşma oranı kaydedilir (Hedef: >= %95).
- Uyuşmazlıklar `uyusmazlik_notu` alanına yazılır ve rehber güncellenerek çözülür.