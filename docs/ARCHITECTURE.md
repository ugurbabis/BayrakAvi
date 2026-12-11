# Bayrak Avı: Kod Yapısı

Bu belge, kodu mülakatta anlatmak için kısa bir rehberdir.

## Tek cümlede

**Kurallar `Models/` içinde, kayıt ve ses `Services/` içinde, ekran `MainPage` ve `Controls/` içinde.**
Her katman yalnızca kendinden alttakini kullanır:

```
 Ekran (UI)          MainPage.*.cs, MainPage.xaml, Controls/
      │  çağırır
 Servisler           Services/  (GameSettings, BestScore, Achievements, Sfx)
      │  çağırır
 Kurallar (Model)    Models/    (GameEngine, GameSession, RecordRules, AchievementRules)
```

Kurallar MAUI'ye bağlı değildir. Bu yüzden `BayrakAvi.Tests` onları pencere açmadan test eder.

## Klasörler ve dosyalar

| Dosya | Görevi |
|---|---|
| `Models/GameEngine.cs` | **Tek tur.** Bayrak hangi delikte, kaçıncı denemede bulundu, puan, tahmin, joker kuralları. |
| `Models/GameSession.cs` | **Bir oyuncunun oyunu.** İsim, tur puanları, toplam, jokerlerin kalan hakları. |
| `Models/RecordRules.cs` | Yeni rekor kuralı: daha yüksek puan, ya da eşit puan ve daha kısa süre. |
| `Models/AchievementRules.cs` | Hangi başarımın ne zaman kazanıldığı (yalnızca kural, kayıt yok). |
| `Models/FlagDesign.cs`, `PlayerResult.cs` | Bayrak çizimleri, sonuç listesinin satırları. |
| `Services/GameSettings.cs` | Ayarlar (zorluk, tur, ses, bayrak), cihazda `Preferences` ile saklanır. |
| `Services/BestScore.cs` | Her mod için rekoru saklar. Kararı `RecordRules`'a sorar. |
| `Services/Achievements.cs` | Açılan başarımları saklar. Kararı `AchievementRules`'a sorar. |
| `Services/Sfx.cs` | Ses efektleri (Windows'ta çalar). |
| `MainPage.xaml` | Bütün ekranın düzeni: oyun alanı ve üstündeki kartlar. |
| `MainPage.xaml.cs` | Ortak durum, açılış, hangi kartın görüneceği, klavye eylemleri. |
| `MainPage.Round.cs` | Tur akışı: isim → karıştırma → tahmin → kapak açma → bayrak bulundu. Jokerler. |
| `MainPage.Board.cs` | Delikleri dizme ve üstteki göstergeleri (ödül, deneme, rekor) güncelleme. |
| `MainPage.Results.cs` | Sonuç kartı, başarım bildirimi, sonuç listesi, Sıfırla. |
| `MainPage.Menus.cs` | Menü, Kurallar, Ayarlar, Başarımlar, Geliştiriciler kartları. |
| `Platforms/Windows/MainPage.Windows.cs` | Klavye: 1-9 kapak açar, Esc geri döner. |
| `Controls/` | Yeniden kullanılan görünümler: `HoleView` (kapak), `FlagView` (dalgalanan bayrak), `ChoiceRow`, `FlagPicker`, `LanguagePicker`, `SpriteView`. |
| `Localization/` | `Loc` sınıfı ve 4 dildeki metinler. XAML'de `{l:T Anahtar}` ile kullanılır. |
| `Tools/` | Piksel sanatı, Blender sprite'larını ve sesleri üreten Python betikleri. |

`MainPage` tek bir sınıftır. C#'ın `partial class` özelliğiyle görevlerine göre dosyalara bölünmüştür.

## Bir tur nasıl akar?

1. **Başla** (`OnStartClicked`): `session.Start(isim, turSayısı)` çağrılır. Saat sıfırlanır.
2. **Tur başlar** (`StartRound`):
   - `game.NewRound(delikSayısı)` bayrağı rastgele bir deliğe saklar.
   - Kapaklar sallanır, sonra saat başlar.
3. **Tahmin** (isteğe bağlı): `game.SetGuess(n)`. İlk kapak açılınca kilitlenir.
4. **Kapak açma** (`OpenHoleAsync`):
   - `game.Open(n)` bayrak orada mı söyler.
   - Tek kapak kalırsa oyun onu kendisi açar.
5. **Bayrak bulundu** (`FinishRoundAsync`):
   - `session.EndRound(game.Score)` turun puanını kaydeder.
   - Başarımlar kontrol edilir.
   - Son tursa sonuç listeye eklenir ve `BestScore.TrySave` rekoru dener.
6. **Sonuç kartı** (`ShowResultCardAsync`) çıkar. Ardından ya **sonraki tur** ya da **sonraki oyuncu** gelir.

Puan = deneme puanı (1. deneme 100, son deneme 25) ± 50 tahmin bonusu.

## Tasarım kararları (neden böyle?)

- **Kural ile ekran ayrı.** `GameEngine` ve `GameSession` hiçbir buton veya etiket bilmez. Böylece:
  - Kurallar birim testiyle doğrulanır.
  - Ekran değişse de kural değişmez.
- **Kural ile kayıt ayrı.** Örneğin `RecordRules` rekorun ne olduğunu söyler; `BestScore` onu cihaza yazar.
- **`flow` sayacı.** Animasyonlar `await` ile bekler. Oyuncu bu sırada menüye dönerse `flow` artar ve eski bekleyen kod durur. Böylece menüdeyken sonuç kartı açılmaz.
- **`busy` bayrağı.** Animasyon sürerken gelen tıklamalar yok sayılır.
- **Kartlar.** Her ekran oyun alanının üstünde bir `Border` olarak durur ve `ShowCard` aynı anda yalnızca birini gösterir. Sayfa geçişi gerekmez.
- **Windows'a özel kod** (`Platforms/Windows`) `partial` metotlarla eklenir; diğer platformlar derlenmeye devam eder.

## Testler

`dotnet test BayrakAvi.Tests`

| Test sınıfı | Neyi doğrular |
|---|---|
| `GameEngineTests` | Puan tablosu, tahmin, jokerler, son kapak |
| `GameSessionTests` | Tur toplamı, oyunun bitişi, jokerlerin oyun boyu tek kullanımı |
| `RecordRulesTests` | Rekor ve eşitlikte süre kuralı |
| `AchievementRulesTests` | Seri sayacı ve başarım koşulları |

## Mülakatta sorulabilecekler

**Oyunun kuralları nerede?**
`Models/GameEngine.cs` (tur) ve `Models/GameSession.cs` (oyuncunun oyunu).

**Neden `MainPage` birden çok dosyada?**
Tek sınıf, ama her dosyanın bir görevi var (`partial class`). Tur akışı, tahta, sonuçlar ve menüler ayrı okunur.

**Veriler nerede saklanıyor?**
MAUI `Preferences` ile cihazda, `Services/` içindeki sınıflarda. Sonuç listesi yalnızca bellekte tutulur, Sıfırla ile silinir. Rekorlar ise kalıcıdır.

**Dil değişince ne oluyor?**
`Loc.Instance` dili değiştirir ve `PropertyChanged` yayar. XAML'deki metinler kendiliğinden yenilenir. Koddan yazılan metinleri `OnLanguageChanged` yeniler.

**Yeni bir zorluk eklemek için?**
`GameEngine.HoleCounts` dizisine sayı eklenir. Delik boyutu `MainPage.Board.cs` içindeki `BuildBoard` metodunda ayarlanır.

**Yeni bir başarım eklemek için?**
`AchievementRules` içine id ve koşul eklenir, `Loc.Texts.cs` içine adı ve açıklaması yazılır.
