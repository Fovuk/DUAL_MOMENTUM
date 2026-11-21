# Dual Momentum — 5 Günlük Faz Planı

**Ekip:** 1 senior + 1 junior geliştirici  
**Süre:** 5 gün  
**Hedef:** README kapsamındaki üç seviyeli, baştan sona oynanabilir ilk prototip.

## Fazlar ve teslimatlar

| Faz | Gün | Çıktı |
| --- | --- | --- |
| 1. Temel oynanış | 1 | Hareket, zıplama, kamera ve düşüşte yeniden başlatma çalışır. |
| 2. Mekanikler ve ilk bölüm | 2 | Alternating Ground ve Level 1 baştan sona oynanır. |
| 3. Momentum ve ikinci bölüm | 3 | Sürekli hızlanma, hız kontrolü ve Level 2 tamamlanır. |
| 4. Birleşim ve üçüncü bölüm | 4 | İki mekanik birlikte çalışır; Level 3 ve çıkış/oyun bitişi eklenir. |
| 5. Birleştirme ve iyileştirme | 5 | Baştan sona test edilmiş prototip, temel geri bildirimler ve bilinen sorun listesi. |

## Rol dağılımı

**Senior geliştirici — teknik lider ve oynanış sistemleri**
- Oyuncu hareketi, zıplama, çarpışma, Alternating Ground ve momentum kodunun sahibi.
- Kod mimarisi, ortak ayarlar, bölüm geçişi/yeniden başlatma ve ana sahne entegrasyonunu yürütür.
- Junior'ın hazırladığı seviye ve görsel işleri oyuna bağlamak için gerekli basit arayüzleri ve teknik yönlendirmeyi sağlar.
- Her gün sonunda çalışan sürümü birleştirir; kritik oynanış hatalarını önceliklendirir.

**Junior geliştirici — seviye içeriği ve oynanış sunumu**
- Senior'ın belirlediği platform/kapı/oyuncu kurulumunu kullanarak Level 1–3 yerleşimlerini hazırlar.
- Kamera, geçici görseller, renk kodları ve temel UI/geri bildirimleri kurar.
- Seviye tasarımlarını oynayıp boşlukları ve iniş alanlarını ayarlar; bulduğu hataları kaydeder.
- Senior'ın tanımladığı entegrasyon noktalarına uyar; temel mekaniklerin mimarisini değiştirmeden görsel ve seviye işlerini tamamlar.

**Birlikte çalışma:** Junior önce ilk gün test sahnesini ve bir örnek platform dizilimini hazırlar. Senior aynı gün oyuncu kurulumunu ve kontrol prototipini tamamlar. Platform, çıkış kapısı, seviye başlangıcı ve bitişi için ortak prefab/kurulum kararı 1. gün sonunda netleştirilir. Bu, sonraki seviyelerin her iki makinede de aynı kurallarla çalışmasını sağlar.

## Gün gün iş bölümü

### 1. Gün — Temel hareket

**Senior — Oynanış kodu**
- Oyuncu sağ/sol hareketi ve zıplama.
- Zemin kontrolü ve temel fizik ayarları.
- R ile bölümü yeniden başlatma, düşme sınırı.

**Junior — Sahne ve görsel temel**
- Proje klasör düzeni, başlangıç sahnesi ve geçici 2D görseller.
- Test platformu, kamera ve oyuncu görünümü.
- A/B platformları için ayırt edilebilir geçici renkler.

**Gün sonu kontrolü:** Oyuncu test sahnesinde hareket eder, zıplar ve düşerse yeniden başlayabilir. İki geliştirici aynı Unity sahne dosyasında eşzamanlı çalışmamalı; sahne entegrasyonu tek kişide tutulmalı.

### 2. Gün — Alternating Ground ve Level 1

**Senior**
- Her zıplamada aktif zemin türünü değiştirme.
- Yalnızca aktif türün çarpışmasını sağlama.
- Aktif tür bilgisini UI veya basit bir metin göstergesiyle gösterme.

**Junior**
- Level 1 platform dizilimi, boşluklar ve çıkış kapısı.
- Zıplama değişimini gösteren basit görsel geri bildirim.
- Bölüm tamamlanma tetikleyicisi.

**Gün sonu kontrolü:** Oyuncu platform sırasını öğrenerek Level 1 çıkışına ulaşabilir.

### 3. Gün — Momentum ve Level 2

**Senior**
- Hareket ettikçe artan hız, maksimum hız ve durma/ters yöne gitme davranışı.
- Momentumun Level 2'de çalışması, Alternating Ground'ın burada kapalı kalması.
- Ayarlanabilir ivme ve hız değerleri.

**Junior**
- Uzun başlangıç alanı, kolay ilk boşluk ve hız gerektiren sonraki boşluklarla Level 2.
- Hız göstergesi veya hız arttıkça belirginleşen iz gibi temel geri bildirim.
- Çıkış ve bölüm geçişinin bağlanması.

**Gün sonu kontrolü:** Oyuncu hız biriktirmenin uzun boşlukları aşmaya yaradığını anlayıp Level 2'yi tamamlayabilir.

### 4. Gün — İki mekaniği birleştirme ve Level 3

**Senior**
- Level 3'te zemin değiştirme ve momentumun birlikte çalışmasını sağlama.
- Seviye geçişleri, Esc duraklatma ve son oyun bitişi akışını birleştirme.
- Hatalı düşüşte hızlı yeniden deneme davranışını gözden geçirme.

**Junior**
- Güvenli başlangıç/hızlanma alanı, artan zorluk ve final engeliyle Level 3 yerleşimi.
- Yanlış zemin seçimi sonrası mümkünse kurtarma alanı veya adil yeniden deneme noktası.
- Kapı ve seviye sonu geri bildirimi.

**Gün sonu kontrolü:** Üç bölüm de aynı oynanış akışı içinde açılır ve son kapı oyunu bitirir.

### 5. Gün — Entegrasyon ve oynanış düzeltmeleri

**Senior**
- Tüm seviyelerde hareket, çarpışma, zıplama, yeniden başlatma ve geçiş hatalarını düzeltme.
- İvme, maksimum hız ve zıplama değerlerini ayarlama.

**Junior**
- Platform okunabilirliği, renkler, temel ses ve görsel geri bildirimleri tamamlama.
- Başlangıç ve bitiş ekranı/mesajı ile son sunum düzenlemeleri.

**Birlikte**
- Oyunu baştan sona birkaç kez oynayıp takılma noktalarını not etme.
- Mümkünse 3–5 oyuncuya kısa deneme yaptırma; zaman yetmezse ekip içi test ve eksiklerin kaydı.
- Son çalışır sürümü sabitleme ve kalan bilinen sorunları listeleme.

**Gün sonu kontrolü:** Temiz açılıştan başlayarak Level 1 → Level 2 → Level 3 → oyun sonu akışı çalışır; kritik ilerlemeyi engelleyen hata kalmaz.

## Ekip çalışma kuralları

- Kod ve sahne sahipliğini ayırın: Senior oyuncu/mekanik kodunu ve ana entegrasyonu, Junior seviye/sunum içeriğini üstlensin.
- Ana sahne ve mekanik kodunda son entegrasyon Senior'da olsun. Junior seviyeleri ayrı sahne veya prefab olarak hazırlasın; ortak sahne dosyasını aynı anda düzenlemeyin.
- Her gün sonunda çalışan değişiklikleri birleştirip ana akışı açarak kontrol edin. Entegrasyonu son güne bırakmayın.
- İlk prototip için geçici şekiller ve basit UI kullanın. Özel sanat, kapsamlı animasyon ve ekstra içerik ancak temel akış erken biterse eklenmeli.
- Zorunlu kapsam: hareket/zıplama, iki mekanik, üç kısa seviye, çıkış ve geçiş, düşüşte yeniden deneme, temel geri bildirim.

## Öncelik sırası ve kapsam kesintisi

Zaman daralırsa şu sırayla ilerleyin:

1. Oyuncu hareketi ve iki mekaniğin doğru çalışması.
2. Üç seviyenin başlangıçtan çıkışa tamamlanabilmesi.
3. Düşüşte hızlı yeniden deneme ve açık bölüm geçişi.
4. Aktif zemin/hız geri bildirimi.
5. Ses, efekt ve görsel cilalama.

İlk dört madde tamamlanmadan kapsam dışı yeni özellik eklemeyin. Level 3'ü adil kılmak için kurtarma yolu veya hızlı yeniden başlatma mutlaka düşünülmeli.

## Tamamlanma ölçütü

- A/D, Space, R ve Esc temel işlevlerini yerine getirir.
- Level 1'de her zıplama aktif platform türünü değiştirir; Level 2'de bu özellik kapalıdır.
- Hareket hızı ivmelenir ve durma/ters yönle azalır.
- Level 3 iki mekaniği beraber kullanır.
- Düşüşten sonra oyuncu kısa sürede yeniden deneyebilir.
- Üç seviye ve oyun sonu akışı baştan sona oynanabilir.
