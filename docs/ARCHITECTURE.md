# Bayrak Avı: Kod Yapısı

Bu belge, kodu mülakatta anlatmak için kısa bir rehberdir.

## Tek cümlede

**Kurallar `Models/` içinde, kayıt ve ses `Services/` içinde, ekran `MainPage` ve `Controls/` içinde.**
Her katman yalnızca kendinden alttakini kullanır:

```
 Ekran (UI)          MainPage.*.cs, MainPage.xaml, Controls/
      │  çağırır
 Servisler           Services/  (GameSettings, Leaderboard, Achievements, Sfx)
      │  çağırır
 Kurallar (Model)    Models/    (GameEngine, GameSession, RecordRules, Ranking, AchievementRules)
```

Kurallar MAUI'ye bağlı değildir. Bu yüzden `BayrakAvi.Tests` onları pencere açmadan test eder.

## Klasörler ve dosyalar

| Dosya | Görevi |
|---|---|
| `Models/GameEngine.cs` | **Tek tur.** Bayrak hangi delikte, kaçıncı denemede bulundu, puan, tahmin, joker kuralları. |
| `Models/GameSession.cs` | **Bir oyuncunun oyunu.** İsim, tur puanları, toplam, jokerlerin kalan hakları. |
| `Models/RecordRules.cs` | Yeni rekor kuralı: daha yüksek puan, ya da eşit puan ve daha kısa süre. |
| `Models/AchievementRules.cs` | Hangi başarımın ne zaman kazanıldığı (yalnızca kural, kayıt yok). |
| `Models/PlayerResult.cs` | Biten bir oyun (isim, puan, süre, mod, tarih, aranan bayrak) ve `Ranking`: sıralama, modun rekoru, iki ismin aynı oyuncu olup olmadığı. |
| `Models/FlagDesign.cs`, `LeaderboardRow.cs` | Bayrak çizimleri, liderlik tablosunun ekrandaki satırları. |
| `Services/GameSettings.cs` | Ayarlar (zorluk, tur, ses), son seçilen bayrak ve son oyuncu; cihazda `Preferences` ile saklanır. |
| `Services/Leaderboard.cs` | Bütün oyunları JSON olarak cihaza yazar, uygulama kapansa da kalır. Rekor = modun birincisi. Eski sürümün rekorlarını ilk açılışta tabloya taşır. |
| `Services/Achievements.cs` | Her oyuncunun açtığı başarımları ayrı saklar. Kararı `AchievementRules`'a sorar. |
| `Services/Sfx.cs` | Ses efektleri (Windows'ta çalar). |
| `Services/ColorTheme.cs` | 5 renk teması (yeşil, mavi, mor, pembe, turkuaz). Uygulama her açılışta birini rastgele seçer (bir önceki açılıştakini tekrar seçmez) ve `Accent` renklerini kaynaklara yazar. Windows'un odak çizgisi rengini `Platforms/Windows/WinAccent.cs` ayarlar. |
| `MainPage.xaml` | Bütün ekranın düzeni: oyun alanı ve üstündeki kartlar. |
| `MainPage.xaml.cs` | Ortak durum, açılış, hangi kartın görüneceği, klavye eylemleri. |
| `MainPage.Round.cs` | Tur akışı: isim → karıştırma → tahmin → kapak açma → bayrak bulundu. Jokerler. |
| `MainPage.Board.cs` | Delikleri dizme ve üstteki göstergeleri (ödül, deneme, rekor) güncelleme. |
| `MainPage.Results.cs` | Sonuç kartı ve başarım bildirimi. |
| `MainPage.Leaderboard.cs` | Liderlik tablosu kartı (zorluk ve tur filtreli, dönen kupa), satırdaki ✕ ile tek oyuncuyu silme ve Sıfırla. |
| `MainPage.Menus.cs` | Menü, Kurallar, Ayarlar, Başarımlar, Geliştiriciler kartları. |
| `Platforms/Windows/MainPage.Windows.cs` | Klavye kısayolları: 1-9 kapak açar, Shift+1-9 tahmin, J ve H jokerler, Esc geri. Ok tuşlarıyla gezinme (WinUI XY focus) burada açılır. |
| `Platforms/Windows/KeyboardFocus.cs` | Buton olmayan bayrak kutucuklarını Tab ve ok tuşlarıyla seçilebilir yapar; Enter/Space dokunma gibi çalışır. |
| `Controls/` | Yeniden kullanılan görünümler: `HoleView` (kapak), `FlagView` (dalgalanan bayrak), `ChoiceRow`, `FlagPicker` (oyun öncesi bayrak seçimi), `FlagBadge` (liderlik satırındaki küçük bayrak), `LanguagePicker`, `SpriteView`. |
| `Localization/` | `Loc` sınıfı ve 4 dildeki metinler. XAML'de `{l:T Anahtar}` ile kullanılır. |
| `Tools/` | Piksel sanatı, Blender sprite'larını ve sesleri üreten Python betikleri. `Tools/celebration`: bayrak bulununca oynayan kutlama animasyonu (Remotion, React). Her renk teması için 30 saydam PNG kare üretir. |

`MainPage` tek bir sınıftır. C#'ın `partial class` özelliğiyle görevlerine göre dosyalara bölünmüştür.

## Bir tur nasıl akar?

1. **Başla** (`OnStartClicked`): isim boşsa oyun başlamaz. İsim daha önce oynadıysa o hesaptan devam edilir (ilk yazıldığı biçimiyle). Ardından **bayrak kartı** gelir: oyuncu aranacak bayrağı seçer (`FlagPicker`, seçim `GameSettings.FlagCode`'a yazılır) ve BAŞLA'ya basar (`OnFlagStartClicked`). Sonra `session.Start(isim, turSayısı)` çağrılır ve saat sıfırlanır.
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
   - Son tursa oyun `Leaderboard.Add` ile cihaza kaydedilir; o modun rekorunu geçtiyse "yeni rekor" olur.
6. **Sonuç kartı** (`ShowResultCardAsync`) çıkar. Ardından ya **sonraki tur** ya da **sonraki oyuncu** gelir.

Puan = deneme puanı (1. deneme 100, son deneme 25) ± 50 tahmin bonusu.

## Tasarım kararları (neden böyle?)

- **Kural ile ekran ayrı.** `GameEngine` ve `GameSession` hiçbir buton veya etiket bilmez. Böylece:
  - Kurallar birim testiyle doğrulanır.
  - Ekran değişse de kural değişmez.
- **Kural ile kayıt ayrı.** Örneğin `Ranking` sıralamayı ve rekoru söyler; `Leaderboard` oyunları cihaza yazar.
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
| `RankingTests` | Sıralama, modun rekoru, aynı isim = aynı oyuncu |
| `AchievementRulesTests` | Seri sayacı ve başarım koşulları |

## Mülakatta sorulabilecekler

**Oyunun kuralları nerede?**
`Models/GameEngine.cs` (tur) ve `Models/GameSession.cs` (oyuncunun oyunu).

**Neden `MainPage` birden çok dosyada?**
Tek sınıf, ama her dosyanın bir görevi var (`partial class`). Tur akışı, tahta, sonuçlar ve menüler ayrı okunur.

**Veriler nerede saklanıyor?**
MAUI `Preferences` ile cihazda, `Services/` içindeki sınıflarda. Liderlik tablosu JSON olarak saklanır ve uygulama kapansa da kalır; yalnızca Sıfırla veya Rekorları Sıfırla siler. Liderlik tablosundaki ✕ tek bir oyuncuyu siler: bütün modlardaki oyunları (`Leaderboard.RemovePlayer`) ve başarımları (`Achievements.ForgetPlayer`), onay sorulduktan sonra.

**Aynı isimle girince ne oluyor?**
İsim bir hesaptır. `Ranking.NameKey` ismi boşlukları sadeleştirip küçük harfe çevirir; I, ı, İ ve i aynı harf sayılır. Böylece "İsmail", "ISMAIL" ve "ismail" aynı oyuncudur. Oyuncunun oyunları liderlik tablosunda, başarımları ve tahmin serisi de kendi anahtarlarında (`achievements_ismail` gibi) devam eder. Tabloda her oyuncu en iyi oyunuyla bir kez görünür.

**Renk teması nasıl değişiyor?**
`App` açılırken `ColorTheme.Current.Apply(Resources)` çağrılır; daha hiçbir sayfa kurulmadan `Accent`, `AccentSoft` ve `OnAccent` renkleri seçilen temayla değişir. XAML bu renkleri `DynamicResource` ile okur (`StaticResource` stil yüklenirken değeri sabitlerdi). Kodda `Res("Accent")` ile okunan renkler de aynı kaynaktan gelir. Kutlama animasyonu da temanın rengindeki kareleri (`celebrate_<renk>_NN.png`) oynatır.

**Bayrak bulununca ne oynuyor?**
`HoleView.OpenAsync` kapak açılırken o temanın 30 karesini yükler, bayrak yükselirken `PlayCelebration` ile oynatır. Kareler Remotion ile çizildi (`Tools/celebration`). Animasyon deliğin dışına taşar; bu sırada delik `ZIndex = 1` ile komşu deliklerin üstüne alınır.

**Klavyeyle nasıl oynanıyor?**
Kısayollar sayfaya `KeyboardAccelerator` olarak eklenir (`MainPage.Windows.cs`) ve `TryOpenHole`, `TryGuess`, `TryRemoveJoker`, `TryHintJoker`, `GoBack` metotlarını çağırır. Bu metotlar kısayol o an geçerli değilse `false` döner; o zaman tuş normal yoluna devam eder (ör. isim kutusuna "J" yazılır). Bir kart açılınca `ShowCard` ilk butonuna odak verir ve arkadaki oyun alanını (`GameArea`) devre dışı bırakır; böylece odak kartın altındaki butonlara kaçmaz. Tur başlayınca odak tahmin butonlarına geçer. Yukarı/Aşağı oklarını `MoveFocus` yakalar: açık kartın (turda oyun alanının) içindeki odaklanabilir öğeleri çizim sırasıyla listeler (`CollectFocusStops`) ve bir sonrakine/öncekine geçer; sondan başa, baştan sona sarar (sonsuz döngü). Sol/Sağ WinUI'nin XY odak gezinmesiyle satır içinde kalır.

**Dil değişince ne oluyor?**
`Loc.Instance` dili değiştirir ve `PropertyChanged` yayar. XAML'deki metinler kendiliğinden yenilenir. Koddan yazılan metinleri `OnLanguageChanged` yeniler.

**Yeni bir zorluk eklemek için?**
`GameEngine.HoleCounts` dizisine sayı eklenir. Delik boyutu `MainPage.Board.cs` içindeki `BuildBoard` metodunda ayarlanır.

**Yeni bir başarım eklemek için?**
`AchievementRules` içine id ve koşul eklenir, `Loc.Texts.cs` içine adı ve açıklaması yazılır.
