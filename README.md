# Dual Momentum

İki hareket kuralını ayrı ayrı öğretip son seviyede birleştiren, üç bölümlük bir 2D puzzle / precision platformer.

Oyuncu her zıplayışta basabileceği zemin türünü değiştirir ve hareket ettikçe hızlanır. Amaç, engelleri aşıp çıkış kapısına ulaşmak ve üç seviyeyi tamamlamaktır. Asıl motivasyon bitiş çizgisi değil, bu iki kuralı ustalıkla kullanmayı öğrenmektir.

| | |
| --- | --- |
| Tür | 2D puzzle platformer / precision platformer |
| Platform | PC |
| Motor | Unity 6000.4.2f1 |
| Seviye | 3 |
| Süre | 5–10 dakika (ilk prototip) |
| Kitle | Platform ve beceri oyunlarını seven oyuncular |
| Belge | Game Design Document v0.1 |

## Oynanış

1. Oyuncu önündeki engelleri inceler.
2. Platform konumunu ve o an aktif olan kuralı değerlendirir.
3. Hareket eder, hız kazanır veya zıplar.
4. Doğru platforma inmeye çalışır.
5. Düşerse yeniden deneyip hareketini düzeltir.
6. Engeli aşıp çıkışa ilerler.

İlk seviyede platform sırası, ikincide hız kontrolü, üçüncüde ikisi birlikte önem kazanır.

## Kontroller

| Tuş | İşlev |
| --- | --- |
| A / D | Sola / sağa hareket |
| Space | Zıplama |
| R | Bölümü yeniden başlat |
| Esc | Duraklat |

Level 1 ve Level 3'te her başarılı zıplama aktif zemin türünü değiştirir. Level 2'de zıplama normal çalışır; zemin değiştirme kapalıdır.

## Mekanikler

### Alternating Ground

Sahnede A ve B olmak üzere iki platform türü vardır. Karakter aynı anda yalnızca bir türle çarpışır. Her zıplamada aktif tür değişir; aktif olmayan platformların içinden geçilir.

Örnek: oyuncu A platformundayken zıplarsa B platformları katı olur, A platformları geçilebilir hale gelir. Sonraki zıplama bunu tekrar tersine çevirir.

Oyuncu yalnızca zıplama mesafesini değil, zıplama sırasını da hesaplar.

### Continuous Acceleration

Karakter hareket ettikçe hızı kademeli artar ve bir üst sınıra kadar çıkar. Daha yüksek hız, daha uzak platformlara ulaşmayı sağlar; aynı hızda zıplama zamanlaması zorlaşır.

İlk prototip kuralı: oyuncu durursa veya ters yöne giderse hızını kaybeder. Maksimum hız ve ivme, playtest sırasında ayarlanır.

## Seviyeler

### Level 1 — SWITCH

Alternating Ground. Kolay. Hız sabittir; oyuncu yalnızca zıplama ve zemin değişimine odaklanır.

- Başlangıç A platformundadır.
- İlk boşluk zıplamayla aşılır ve iniş B platformuna olur.
- Sonraki zıplamada tekrar A platformları aktif olur.
- Yükseklik ve mesafe giderek değişir.
- Doğru zıplama sırası çıkışa götürür.

Başarı: çıkış kapısına ulaşmak. Hedef, ekstra açıklama olmadan “her zıplama basılacak zemini değiştirir” kuralının öğrenilmesidir.

### Level 2 — MOMENTUM

Continuous Acceleration. Orta. Zemin değiştirme kapalıdır; bütün platformlar katıdır.

- Uzun ve düz bir alanda başlanır.
- Sürekli hareket hızı artırır.
- İlk küçük boşluk normal hızla geçilir.
- Daha geniş boşluklar için hız biriktirmek gerekir.
- Son bölümde hız korunup doğru anda zıplanır.

Başarı: yeterli hızla son boşluğu aşıp çıkışa varmak.

### Level 3 — SYNERGY

İki mekanik birlikte. Zor.

- Hız biriktirilebilen bir başlangıç alanı vardır.
- İlk engel doğru platform türüne zıplamayı ister.
- Uzak platforma ulaşmak için momentum gerekir.
- Hız korunurken bir sonraki zıplamada hangi zeminin aktif olacağı hesaplanır.
- Son engel, yeterli hız ile doğru platform sırasını birlikte ister.
- Son çıkış kapısı oyunu bitirir.

Açık tasarım sorunu: yanlış türe zıplayan oyuncunun kurtulabileceği bir yol bırakılmazsa bölüm adil hissettirmez. Level yerleşiminde bu çıkışlar planlanmalıdır.

## Tasarım kararları

**Mekanikler sırayla öğretilir.** İki kural aynı anda verilmez. Önce zemin değişimi, sonra hızlanma, sonda birleşim. Her kural ayrı anlaşılır; finalin zorluğu da bu yüzden okunabilir kalır.

**Zıplama bir karardır.** Space yalnızca yer değiştirme değildir. Her zıplama, bir sonraki aktif zemini seçer. Düz platform engeli, planlanması gereken bir duruma döner.

**Hız hem avantaj hem risktir.** Yüksek hız uzağa taşır, zamanlamayı zorlaştırır. Oyuncu “hep daha hızlı” yerine “bu boşluk için ne kadar hız” sorusunu öğrenir. Son seviyede bu karar zemin değişimiyle birleşir.

## Geri bildirim

Oyuncu hangi kuralın açık olduğunu her an görebilmelidir.

- A ve B platformları farklı renklerdedir.
- Aktif zemin türü ekranda gösterilir.
- Zıplamada zemin değişimi görsel bir efektle belli olur.
- Hız arttıkça hareket animasyonu hızlanır.
- Yüksek hızda karakterin arkasında iz kalır.
- İsteğe bağlı bir hız göstergesi mevcut hızı yazar.
- Her seviyenin sonunda belirgin bir çıkış kapısı vardır.
- Bölüm bitince kısa bir başarı animasyonu oynar.
- Son seviyenin bitişi, oyunun bittiğini açıkça gösterir.

## Zorluk ve başarısızlık

Zorluk yeni bir sistem eklemekten değil, öğrenilen kuralları birleştirmekten gelir.

- Level 1: doğru platform sırası.
- Level 2: yeterli hız ve zıplama zamanı.
- Level 3: ikisini aynı anda yönetmek.

Düşüşte oyuncu seviye başına veya bir kontrol noktasına döner. Hızlı yeniden deneme, öğrenmenin parçasıdır.

## Test planı

İlk oynanabilir sürümden sonra 3–5 platform oyuncusuyla, mümkün olduğunca az açıklama yapılarak test edilir. Bu bölüm bir plandır; sonuçlar prototip oynandıktan sonra ayrıca yazılacaktır.

Sorulacaklar:

- İlk seviyede zemin değişimi anlaşılıyor mu?
- İkinci seviyede hızlanma fark ediliyor mu?
- Üçüncü seviyede iki kural birlikte kullanılabiliyor mu?
- Hangi platforma inileceği kolay okunuyor mu?
- Yüksek hızda kontrol rahat mı?
- Zorluk artışı doğal ve adil mi?

Kaydedilecekler: tamamlama süresi, başarısız deneme sayısı, takılma noktaları, kuralı anlama süresi, oyun sonu yorumu.

Olası düzeltmeler: platform renkleri ve efektler, ivme ve maksimum hız, platform aralıkları, Level 3 zorluk eğrisi, gerekirse kontrol noktaları. Her değişiklikten sonra aynı sorularla yeniden test edilip önceki sonuçla karşılaştırılır.

## Kapsam

İlk oynanabilir sürüm:

- 2D hareket ve zıplama
- İki platform türü ve zıplamayla tür değiştirme
- Sürekli hareketle hızlanma
- Üç seviye, çıkış kapıları ve bölüm geçişi
- Düşüş ve yeniden başlatma
- Temel ses ve görsel geri bildirim

Geliştirme sırası: temel hareket, Alternating Ground, Level 1, momentum, Level 2, iki mekaniğin birleşimi, Level 3, oyuncu testi, teste göre iyileştirme.

## Bu depoyu açmak

Unity **6000.4.2f1** ile `DUAL MOMENTUM_` klasörünü açın. `Library`, `Temp`, `Logs` ve `UserSettings` yerelde üretilir; repoda yoktur.
