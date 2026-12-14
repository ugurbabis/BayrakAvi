# Bayrak Avı

Kapakların altına saklanan bayrağı bulma oyunu. .NET MAUI ile Windows için yazıldı.
BIL205 dönem ödevi, 2026.

**Geliştiriciler:** Uğur Yalçın, Ömer Kızıl, Yunus Emre Kaba, İsmail Efe Telli

## Nasıl oynanır

1. Bayrak kapaklardan birinin altına saklanır.
2. İstersen ilk kapağı açmadan önce yerini tahmin et: doğruysa **+50**, yanlışsa **-50** puan.
3. Kapakları tek tek aç. Bayrağı ne kadar erken bulursan o kadar çok puan alırsın.
4. Tek kapak kalınca bayrak orada olmak zorundadır; o kapak kendiliğinden açılır.

Puanlar ilk denemede 100'den son denemede 25'e eşit adımlarla düşer:

| Kapak | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|---|---|---|---|---|---|---|---|---|---|
| 4 (Kolay) | 100 | 75 | 50 | 25 | | | | | |
| 6 (Orta) | 100 | 85 | 70 | 55 | 40 | 25 | | | |
| 9 (Zor) | 100 | 90 | 80 | 70 | 65 | 55 | 45 | 35 | 25 |

**Jokerler** (her oyunda birer kez):
- *Boş kapak ele:* boş bir kapağı hak harcamadan oyundan çıkarır.
- *Tek mi çift mi?:* bayrağın tek mi çift numaralı bir kapakta olduğunu söyler.

Joker kullanıldıktan sonra o turda tahmin yapılamaz; önceden yapılan tahmin geçerli kalır.

**Klavye:** oyun baştan sona klavyeyle oynanır.

| Tuş | Ne yapar |
|---|---|
| Yukarı / Aşağı | Ekrandaki butonlar ve bayraklar arasında sırayla gezinir; döngüdür: en alttayken aşağı basınca en üste, en üstteyken yukarı basınca en alta döner (her kart açılınca ilk butonu seçili gelir) |
| Sol / Sağ, Tab | Aynı satırdaki butonlar arasında gezinir |
| Enter, Space | Seçili butona basar, seçili bayrağı seçer |
| 1–9 | Kapak açar |
| Shift + 1–9 | O kapağı tahmin eder (tekrar basınca tahmin kalkar) |
| J | Joker: boş kapak ele |
| H | Joker: tek mi çift mi? |
| Esc | Geri döner (tur sırasında menüye çıkar) |

## Özellikler

- Zorluk (4, 6 veya 9 kapak) ve tur sayısı (1, 3, 5 ya da 1–20 arası yazılarak); çok turda puanlar toplanır.
- Birden fazla oyuncu sırayla oynar. İsim bir hesaptır: aynı isimle (büyük/küçük harf fark etmez) giren oyuncu kendi oyunlarından ve başarımlarından devam eder.
- **Liderlik tablosu:** bütün oyunlar cihaza kaydedilir, uygulama kapansa da kalır. Her zorluk ve tur sayısı için ayrı sıralama, her oyuncu en iyi oyunuyla bir kez: puana, eşitlikte süreye göre. Birincinin yanında kupa durur; her satırda o oyunda aranan bayrak görünür.
- Rekor, o modun liderlik tablosundaki birincidir. Rekor için puan 0'dan büyük olmalı; eşit puanda daha kısa süre rekoru alır.
- 8 başarım (rozet). Tahmin serisi her oyuncu için ayrı sayılır.
- Oyuna başlarken, isimden sonra aranacak bayrak seçilir (7 bayrak): Türkiye, ABD, Almanya, Fransa, İtalya, Ukrayna, Japonya.
- 4 dil: Türkçe, English, Русский, Deutsch.
- Piksel sanat tasarımı: kapak, toz ve kupa animasyonları Blender'da çizildi; ses efektleri koddan üretildi.
- 5 renk teması (yeşil, mavi, mor, pembe, turkuaz): uygulama her açılışta birini rastgele seçer; bütün vurgu renkleri ona göre değişir.
- Bayrak bulununca sade bir kutlama animasyonu (halka, kıvılcımlar, parıltılar) oynar. Remotion ile üretildi (`Tools/celebration`), temanın renginde.

## Derste çalıştırma

Windows 10/11 x64 bilgisayarda repoyu klonla ve klasörün içindeki **BayrakAvi.cmd** dosyasına çift tıkla. İlk açılışta hazır oyunu GitHub'dan indirir. Sonraki açılışlarda aynı klasördeki kopyayı çevrimdışı çalıştırır. Bu yol Visual Studio, NuGet ve yönetici yetkisi gerektirmez.

İnternet kısıtlıysa [Windows ZIP dosyasını](https://github.com/ugurbabis/BayrakAvi/releases/latest/download/BayrakAvi-Windows-x64.zip) önceden indirip **BayrakAvi.cmd** dosyasının yanına koy. ZIP'in tamamını ayrı bir klasöre çıkarıp **BayrakAvi.exe** dosyasını açmak da yeterli.

## Visual Studio ile geliştirme

Gerekenler: Windows 10/11 x64, [.NET 10 SDK](https://dotnet.microsoft.com/download) ve Visual Studio 2026 içinde ".NET MAUI" iş yükü. Proje paketleri klonun içindeki `.nuget/packages` klasörüne geri yükler.

Visual Studio'da `BayrakAvi.sln` dosyasını aç, hedef olarak **Windows Machine** seç ve **F5**'e bas.
Komut satırından:

```powershell
dotnet build BayrakAvi.csproj -f net10.0-windows10.0.19041.0
dotnet run --project BayrakAvi.csproj -f net10.0-windows10.0.19041.0
```

## Testler

Oyun kuralları (puan tablosu, tahmin, jokerler, tur toplamı, rekor kuralı, sıralama, isim eşleştirme, başarım koşulları) `BayrakAvi.Tests` projesinde birim testlerle denenir:

```powershell
dotnet test BayrakAvi.Tests/BayrakAvi.Tests.csproj
```

## Proje yapısı

Ayrıntılı anlatım (mülakat için): [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

| Klasör / dosya | İçerik |
|---|---|
| `Models/` | Saf kurallar (MAUI yok, test edilir): `GameEngine` (tur), `GameSession` (oyuncunun oyunu), `RecordRules`, `AchievementRules`, `Ranking` (sıralama, isimden hesap); ayrıca bayrak çizimleri (`FlagDesign`) ve tablo satırları (`LeaderboardRow`) |
| `Services/` | Cihaza kayıt ve ses: `GameSettings`, `Leaderboard`, `Achievements`, `Sfx` |
| `MainPage.xaml` + `MainPage.*.cs` | Ekran; görevine göre bölünmüş: `Round` (tur akışı), `Board` (tahta), `Results` (sonuç kartı), `Leaderboard` (liderlik tablosu), `Menus` (menüler) |
| `Controls/` | Kapak, dalgalanan bayrak, seçim satırları gibi görünümler |
| `Localization/` | 4 dildeki bütün metinler |
| `Tools/` | Piksel sanat, Blender sprite'ları ve ses efektlerini üreten betikler; `Tools/celebration` kutlama animasyonu (Remotion) |
| `BayrakAvi.Tests/` | Birim testleri |

## Lisanslar

Yazı tipi: [Pixelify Sans](https://fonts.google.com/specimen/Pixelify+Sans), SIL Open Font License (`Licenses/PixelifySans-OFL.txt`).
