# Dual Momentum — her şey

Bu dosya oyunun 26 Kasım 2026 hâlinin dökümüdür. Kaynak `main` dalındaki `d22a951` commit’i ve onun üstündeki yerelde duran, git’e konmamış ayar dosyalarıdır. Eski `README.md` bir tasarım taslağıdır; zıplamayı Space’e bağlar ve hıza tavan koyar. Oyunda ikisi de yoktur. Aşağısı çalışan koda göredir.

Unity **6000.4.2f1**. Render **URP 17.4 / 2D**. Girdi yalnız **yeni Input System**. Izgara hücresi **0.1** dünya birimi. Tileset **PPU 80**, yani 8 piksel bir karo ve 0.1 birimdir. Kenney Pico-8 paleti (`tilemap_packed`). Bu palette yeşil yoktur.

Depo: https://github.com/Fovuk/DUAL_MOMENTUM.git — dal `main`.

Unity sahneyi yeniden yüklemek isterse diskteki hâl seçilir. Script, shader, doku veya ses değişince Unity penceresine tıklanır ki içeri alsın.

---

## Oyun

Üç bölümlük 2D platform. İki kural vardır ve sırayla öğretilir.

1. **Seviye 1 — swap.** W’ye her basışta turuncu ve pembe zemin yer değiştirir. Hız sabittir.
2. **Seviye 2 — momentum.** Zemin değişmez. Koştukça hız birikir, tavan yoktur.
3. **Seviye 3 — ikisi.** Swap da açık, hız da tavansız. Çıkış kapısı oyunu bitirir. Ekranda **The end** yazar.

Amaç kapıya varmaktır. Ölünce bölümün başına dönülür. R ile de başa dönülür; bu ölüm sayılmaz.

Sahne sırası: `Main_Menu` → `Level_01` → `Level_02` → `Level_03`. `SampleScene` build listesinde durur ama menüden açılmaz.

---

## Kontroller

| Tuş | Ne yapar |
| --- | --- |
| A / D | Sol / sağ |
| W | Zıpla. Swap açıksa aynı basış zemini de değiştirir. Basış başına bir swap. |
| S | Havada quick drop. Aşağı hız 3.2, yerçekimi 2.6. |
| R | Bölümü başa sar. Kamera kayarak gelir. Ölüm sesi çalmaz. |
| Esc | Duraklat / devam. |
| Sol tık | Seviye 1 ve 2’deki kâğıt notu kapatır. İlk 2 saniye tıklama işlemez. |

Space zıplatmaz. Eski “zıplama başarılı olunca swap” bağı yoktur. Swap, W’ye basıldığı anda olur.

---

## Hareket

Karakter kırmızı, sıralama 10. Gövde yaklaşık 0.044 × 0.064, kenar yarıçapı 0.005. `Rigidbody2D.linearVelocity`.

Sabit hız (seviye 1): **0.4**. Zıplama hızı **1.55**. Coyote **0.12** sn. Zıplama tamponu **0.1** sn. Çıkış yerçekimi **0.35** (yukarı hız 0.45’in üstündeyken), düşüş yerçekimi **0.9**. Yürüyüş karesi **0.12** sn. İki koşu karesi vardır; idle karesi yürüyüş dizisinin başındadır ve adım sayılmaz.

Momentum (seviye 2 ve 3, sahne adına göre açılır):

- Yer ivmesi 1.8, fren 2.2, ters yöne dönüş 1.5. Havada bunların 0.65’i.
- `turnCarry` ters yöne basınca hızın büyüklüğünü korur.
- Hız tavanı yok.
- `|hız| > 0.12` iken yüz, hızın baktığı yöne döner.
- `MomentumAmount = Clamp01(hız / 1.6)`. Bu bir tavan değildir. Animasyon ve adım sesinin perdesi bunu okur.
- Yürüyüş temposu `0.12 / Lerp(1, 2.4, MomentumAmount)`.

Quick drop inişi “ağır iniş” sayılır: daha çok toz, daha tok iniş sesi.

Kafa bir karoya alttan giriyorsa o karo kafa geçene kadar geçilebilir kalır (`heldOpen`). İçinde sıkışmış ve yükselmiyorsa gövde karo üstüne konur (`PopSpeed` 0.45, `PopSkin` 0.02). Bu olursa o W zıplama da yapmaz; tuş bırakılana kadar beklenir. Swap hiç geri alınmaz.

---

## Swap

`DualPhaseController`. `AlternatingEnabled`, sahne adı `Level_02` değilse doğrudur. Seviye 2’de kapalıdır. Seviye 1 ve 3’te açıktır.

Turuncu (A) başta katıdır. `aActive` true ile başlar. W her basışta A ve B yer değiştirir. Geçiş **0.08** sn. Sönük renk `(0.55, 0.55, 0.55, 0.28)`.

Karolar:

- A: `tilemap_packed_19`, guid `3e4960960fe12904da80c672d590fd7c`
- B: `tilemap_packed_26`, guid `921a909aec19e1445a564e2c2260de33`

Seviye 3’ün karo dizisinde indeks 0 düz zemin, 2 B, 4 A’dır. Seviye 2’nin indeks 7’si seviye 3’e taşınmaz; diziler aynı değildir.

Parallax ve backdrop taranmaz (`ParallaxLayer.IsBackground`).

---

## Seviyeler

Hücre 0.1 birimdir. Kapı karoları görünür, çarpışmaz. Kapının ortasına girilince bölüm biter.

### Seviye 1

Swap açık, momentum kapalı. Oyun zemini kabaca x −10…152, y −13…21. Başta kâğıt not: hareket, swap, quick drop, tıkla. Çizim `Resources/LevelTutorial.png`.

Parallax, ilk beğenilen dolu düzenin kendisidir. Üst sıra çim, altı taş. Ada ada turuncu ya da pembe.

Yakın katman (x, alt y, genişlik, yükseklik, renk):

- ada −18, 16, 20×7, turuncu
- sütun 8, −8, 5×24, pembe
- taş 22, 2, 13×11, turuncu
- ada 42, 20, 24×8, pembe
- sütun 72, −12, 6×28, turuncu
- taş 86, 4, 15×12, pembe
- ada 108, 14, 18×8, turuncu

Uzak katman:

- ada −10, 24, 28×9, pembe
- sütun 22, −16, 8×32, turuncu
- taş 38, 4, 18×14, pembe
- ada 60, 18, 22×8, turuncu

Yakında 3, uzakta 2 bulut. Toplam beş.

### Seviye 2

Momentum açık, swap kapalı. Faz karosu boyanmaz. Zemin karoları kök −8, −7, boyut 919×24. Yani x −8…910. Kapı dünya x ≈ 90.9. Başta yalnız momentumu anlatan kâğıt: basılı tutulan D ve hızlanan kırmızı karakter. Çizim `Resources/LevelTutorialMomentum.png`.

Parallax, seviye 1’deki dolu ada / sütun / taş dilindedir ama ölçüleri ve aralıkları rastgeledir, döngüye girmez. İki katman da x ≈ 980’e kadar gider, zeminin sonunu geçer.

### Seviye 3

Swap ve momentum birlikte. Baş zemin düz ve bitişiktir: x −8…62, y −6, 71 karo, düz turuncu çim. Ondan sonrası uzun swap platformlarıdır. Aralıklar çoğunlukla 3–5 hücre, ara sıra 6–8. Yükseklik gezer, birkaç merdiven ve çift kalınlık vardır. A ve B sırayla değişir; boşluk atlanırken swap gerekir. Baştan sonraki ilk platform A’dır ve aynı yüksekliktedir, arada 3 hücre boşluk vardır, swap’sız girilir.

Oyun karolarının kökü −8, −12, boyutu 11008×18. x −8…10999. Kapı dünya `(1099.55, −1.0)` civarı, A fazında, başta katı. Ölüm şeridi seviyenin altına kendi yerleşir. Yer düşmanı başta durur.

Parallax yine dolu bloklardır, her birinin boyu ve arası ayrı rastgeledir. x ≈ 11120’ye kadar gider. Aynı yedi şekil tekrar etmez.

Seviye 3 sahnesi büyüktür (parallax ile yaklaşık 50 MB). Unity içeri alırken beklenir.

---

## Kamera

Oyun ortografik boy **0.8**. Arka plan şeftali `(1, 0.7960785, 0.6745098)`, yaklaşık `#FFCBAC`.

Momentum varken hız 0’dan 4’e smoothstep ile boy 0.8’den 2.5’e çıkar (`+1.7`). `SmoothDamp` 0.55 sn. Bakış, hız yönüne, ekran yarı genişliğinin 0.34’ü kadar kayar; smoothstep hız/4, `SmoothDamp` 0.45 sn. Hız 0.08’in altındaysa bakış ortaya döner. Konum, ekran piksel ızgarasına yapışır.

Hız çizgisi shader’ı yalnız momentumda `_SpeedStretch` ve `_SpeedSign` yollar. `DualMomentum/SpeedStretch`, URP’de post-process sonrası.

Menünün kendi kamerası vardır. `MainCamera.prefab` menüye takılmaz.

Bölüm bitince perde şeftali renkte kapanır (0.32 sn) ve yenisinde açılır (0.38 sn). Süre ölçeğinden bağımsızdır, tutorial donukken de işler.

R ile başa dönüş: kamera 0.32–0.8 sn kayar. Eski görüntü yerinde bir hayalet olarak kalır ve solar.

---

## Ölüm, kapı, düşman

Ölüm (`Respawn`): ölüm şeridine düşmek, şeridin üstünden aşağı geçmek, yer düşmanına değmek. `Death.wav` çalar. Müzik 1.15 sn boğuklaşır ve perde 0.62’ye iner. R bunu yapmaz.

`KillZone` seviyenin en alt karosunun 0.32 birim altına, 6 birim yüksekliğinde, yanlara 4 birim taşarak oturur.

Yer düşmanı siyahtır, A ve B noktası arasında 0.28 hızla yürür, değince `Respawn`.

Kapı karoları: `tilemap_packed_103, 104, 118, 119`. Görünür, çarpışmaz. Giriş kapısı varış noktasıdır (`SpawnDoor`, kapının 0.14 birim dışında). Çıkış kapısının ortasına 0.025 birim yaklaşınca `FinishLevel`.

Bitiş: düşüş sesi kesilir, kapı sesi çalar, müzik kısılır (0.2’ye, 0.6 sn). Sonraki sahne varsa perdeyle yüklenir. Seviye 3’te `GameFinished` yazar: **The end**.

---

## Tutorial

Yalnız seviye 1 ve 2, sahneye ilk girince. Oyun donar (`timeScale` 0). Not 0.45 sn belirir, 0.35 sn solar. 2 saniye tıklanamaz. Tıklanınca not ve arkadaki karartma birlikte gider, oyun açılır. Karartma siyah, alfa 0.4. Not 540×902, en-boy korunur. Pause, not açıkken kapalıdır. Pause’un `Awake`’i timeScale’i 1 yapmasın diye tutorial `Start`’ta yeniden 0’lar.

Yazılar İngilizcedir. Tuşlar klavye kapağıdır: ince çerçeve, içi boş ya da iki ton kurşun kalem tarama. İskelet anahtar ve plastik tuş yoktur.

Seviye 1 notu: MOVE, SWAP, QUICK DROP, CLICK. Seviye 2 notu: yalnız HOLD + D ve hızlanan karakter.

---

## Pause

Esc veya kamera üstündeki ikon. Perde 0.14 sn’de kararır, çıkınca aynı hızda açılır. Perde alfa tavanı 0.45. Butonlar bir `CanvasGroup` ile birlikte solar. Perde, butonların arkasındadır (`SetAsFirstSibling`). Zaman, perde tamamen inene kadar donuk kalır. Esc, perde hedefi açıksa kapatır; böylece fade tersine dönebilir.

Butonlar: devam, önceki bölüm, sonraki bölüm, ana menü. Bölüm atlama ve eve dönüş perdeyi anında kapatıp sahne yükler.

Altta müzik sürgüsü. Ses 0 hoparlör çizili, 0.5’in altı kısık, üstü açık. İkonlar Lucid Speaker-Crossed, Speaker-0, Speaker-1. Bu üç png tek sprite modundadır (`spriteMode` 1). Müzik pause’ta çalmaya devam eder, sürgü duyulsun diye. Pause müziği boğuklaştırır, yavaşlatmaz.

---

## Ses

Müzik `Resources/Music.mp3`. Parça: 2 Mello — Trunk Fiction — Foot Traffic. Döngüde, streaming. `DontDestroyOnLoad`. Menüde parça baştan başlamaz, ses yükselir.

| | |
| --- | --- |
| Oyuncu sesi | PlayerPrefs `dual.music.volume`, varsayılan 0.6 |
| Bölüm girişi | 0.04’ten 1’e, 1.8 sn, tutorial donukken de |
| Bölüm bitişi | 0.2’ye, 0.6 sn. Seviye 3 sonunda kısık kalır |
| Perde, dururken | 0.84 |
| Perde, yürüyüşten koşuya | hız 0.25…7 arası 1’den 1.32’ye, smoothstep, SmoothDamp 0.45 sn |
| Ölüm | 1.15 sn perde 0.62 ve su altı filtresi |
| Distortion | tanh, drive 1.65 |
| Su altı | iki kutup lowpass, ıslak 560 Hz, açık 17000 Hz, 0.28 sn. Islak katsayı 0.35 Hz nefes alır. Yalnız pause veya ölüm. |

Efektler `GameSfx`. Ayrı kaynaklar: oneshot, impact, falling, enter, üç adım sesi. `Play` varsayılan ±%6 perde. Adım sesi bunu kapalı kullanır, kendi ±%12’sini verir.

| Ses | Dosya | Ses | Perde |
| --- | --- | --- | --- |
| Zıplama | Jump | 1 | 1 |
| İniş | Landing | 1 | 2.15 |
| Quick drop inişi | Landing | 1.65 | 1.85 |
| Quick drop | Quickdrop | 0.3 | 1 |
| Adım | Step | 0.7 | Lerp(1, 2.4, momentum) × 0.88…1.12. Yalnız tek karede bir |
| Kapı | Enter | kaynağın kendi | ±%6. Sahne yüklenince değil, kapıya girince |
| Düşüş | Fall | 0.04’ten 1.4 sn’de en fazla 0.38. İnişte 0.4 sn solar | ±%6, döngü |
| Ölüm | Death | kendi objesi | düz, ters çevrilmiş kopya yok |

Düşüş sesi sentetik kalın bir rüzgârdır. Tavan kodda, dosyada değil. Adım, eaglaxle generic footstep’ten kırpılmıştır; baştaki sessizlik atılmıştır. Seviye 1’de momentum kapalı olduğu için adım perdesi 1 civarıdır.

---

## Görüntü

Sıralama, önden arkaya:

| | Sıra |
| --- | --- |
| Hız çizgileri | 12 |
| Karakter | 10 |
| Hız izi | 9 |
| Yürüme tozu | 8 |
| Backdrop | 1 |
| Oyun karoları | 0 |
| Parallax yakın | −8, faktör 0.62, renk tutma 0.72 |
| Parallax uzak | −16, faktör 0.28, renk tutma 0.34 |

**Toz.** Beyaz piksel, PPU 80, FullRect, point. Havuz 160. Yürüyüşte her iki karede bir, arkada 3–6 tane. İnişte 7, quick drop inişinde 14, gövdenin soluna ve sağına. Baş alfa 0.28–0.45, ömür 0.7–1.15 sn, yaşın karesiyle solar ve dağılır. Yer ışını yoktur; ayaktan doğar.

**İz ve rüzgâr.** Yalnız momentumda. İz sıralama 9. Rüzgâr 12.

**Backdrop.** `PassableGrid`. Alfa 1, sıralama 1, çarpışma yok. Seviye 1, 2, 3’te vardır. Menüde ve SampleScene’de boyanmaz. Boş olduğu için parallax görünür. Dolu ve opak olsaydı parallax’ı kapatırdı.

**Parallax.** Katman, kameradan yavaş kayar. `takip = 1 - faktör`. Yakın 0.38, uzak 0.72 izler. Ekranda görünen kayma yaklaşık `kamera × faktör`’dür. Çarpışma yok.

Uzaklaştıkça saydamlaşmaz. `ParallaxFade` rengi şeftali sise çeker. Sis kabaca `(1 - renk tutma) × 0.7`. Yakın hafif, uzak daha sisli. Ekran kenarında biraz daha sis vardır. Karo alfası durur.

Her sütunun en üst karosu çimdir: turuncu `tilemap_packed_34` veya pembe `tilemap_packed_41`. Gövde taş `tilemap_packed_2`, her dört hücrede bir damar `tilemap_packed_17`. Bulut `tilemap_packed_81`, azdır: seviye başına yakında 3, uzakta 2.

Her sahnede iki parallax çifti vardır. Biri oyun ızgarasında (`Grid`), biri backdrop ızgarasında. Boyanan, oyun ızgarasındakidir. Backdrop çifti boştur. `ParallaxSetup` boş katman ekler, `Main_Menu`’yü atlar. İkinci kez çalışmasın diye oturum anahtarı `DUAL_MOMENTUM.ParallaxLayersReady`.

---

## Dosyalar

Scriptler `Assets/Scripts`. Hepsinde özet:

| Dosya | İş |
| --- | --- |
| `PlayerWalk.cs` | Hareket, zıplama, quick drop, kamera, bitiş, ölüm, R |
| `DualPhaseController.cs` | Swap |
| `DualPhaseSet.cs` | A/B karo ve sönük renk |
| `ParallaxLayer.cs` | Yavaş kayan karo katmanı |
| `PassableGrid.cs` | Çarpışmasız backdrop |
| `KillZone.cs` | Alt ölüm şeridi |
| `GroundEnemy.cs` | Yürüyen düşman |
| `Doorway.cs` | Kapı karosunu geçilir yapar |
| `SpawnDoor.cs` | Girişin önüne koyar |
| `LevelExit.cs` | Çıkış kapısı |
| `LevelFade.cs` | Bölüm perdesi |
| `LevelTutorial.cs` | Seviye 1 ve 2 notu |
| `PauseMenu.cs` | Duraklatma ve ses sürgüsü |
| `MainMenu.cs` | Oyna / çık, turuncu-pembe vignette |
| `GameMusic.cs` | Müzik, perde, su altı, ölüm |
| `GameSfx.cs` | Zıplama, iniş, düşüş, adım, kapı |
| `DeathSound.cs` | Ölüm vuruşu |
| `WalkDust.cs` | Piksel toz |
| `MomentumTrail.cs` | Hız izi |
| `SpeedWind.cs` | Hız çizgisi |
| `GameFinished.cs` | The end |
| `Editor/ParallaxSetup.cs` | Boş parallax katmanı ekler |
| `Editor/PauseMenuWire.cs` | Pause ikonlarını prefaba yazar |
| `Editor/SharedPrefabSetup.cs` | Ortak prefab |
| `Editor/RedCharacterWalkSetup.cs` | Kırmızı karakter |

Kaynaklar `Assets/Resources`: `Music.mp3`, `Jump`, `Landing`, `Quickdrop`, `Fall`, `Enter`, `Death`, `Step`, `LevelTutorial.png`, `LevelTutorialMomentum.png`, `ParallaxFade.mat`, `DualPhaseSet.asset`.

Shader: `Assets/Shaders/ParallaxFade.shader`, `Assets/Shaders/SpeedStretch.shader`.

Prefab: `Assets/Prefabs/MainCamera.prefab`. Kamera rengi şeftali. Pause ikonları bunun üstündedir.

Sahneler: `Main_Menu`, `Level_01`, `Level_02`, `Level_03`, `SampleScene`.

---

## Bilerek olmayanlar

- Hız tavanı.
- Space ile zıplama.
- Swap’ın geri alınması, ya da zıplama olayına ikinci bir swap.
- Seviye 2’de faz karosu.
- Saydam backdrop.
- Ölüm sesinin ters çevrilmiş hâli.
- Sahne açılınca çalan giriş müziği. Giriş sesi kapıdadır.
- Pause perdesinin 0.4 saniye sürmesi. 0.14’tür.
- Parallax’ın alfayla yok olması.
- Düşüş sesinin 1.0’a çıkması. Tavan 0.38’dir.
- İniş sesinin kalın, yavaş veya üç oktav tiz hâli. Perde 2.15 ve 1.85’tir.

---

## Git’e konmayanlar

Bunlar yerelde durur, son push’a girmedi:

- `ProjectSettings/ShaderGraphSettings.asset`
- `ProjectSettings/SceneTemplateSettings.json`
- `Assets/Asset kaynakları.txt` ve meta’sı
- `Assets/_Recovery/`

Push, GitHub kimliği `gh` üzerinden gider. `main`’e zorla push edilmez.

---

## Eski taslakla fark

`README.md` şunları söyler ve oyunda yoktur: Space zıplama, başarılı zıplamada swap, hızın bir tavana kadar artması, durunca hızın silinmesi, ekranda aktif zemin yazısı, hız göstergesi, bölüm sonu kutlama animasyonu. Öğrenme sırası (önce swap, sonra hız, sonra ikisi) taslakla aynıdır. Seviye 3’ün “kurtuluş yolu bırak” notu tasarım uyarısıdır; uzun swap parkuru bunun yerine geçti.
