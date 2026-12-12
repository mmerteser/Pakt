# Geliştirme günlüğü

Her kilometre taşında: tarih, oturum, ne yapıldı, ölçülen rakamlar, yapay zekânın hızlandırdığı ve düzeltme gereken yerler.

## 2026-12-12 · orkestratör

- Repo iskeleti: .NET 10 çözümü, merkezi paket sürümleri, motor sözleşmesi (`Contracts.cs`), desi hesabı ve 7 test.
- WebAssembly denemesi: `[JSExport]` ile boş bir .NET projesi `dotnet publish` ile derlendi; Brotli ile yaklaşık 2 MB.

## 2026-12-12 · Pakt · 1. kilometre taşı: motor

- `Packer` (`IPacker`'ın gerçek uygulaması): tek kutu için extreme-point yerleştirme, çoklu kutu için genişliği 4 olan
  ışın araması, her kutu tipi için ayrı bir "yalnız bu tip" çözümü. Öneri bunların en iyisi.
- Sözleşme bozulmadan genişledi: `PackResult.Alternatives` (init özelliği, kurucu ve `Deconstruct` aynı kaldı),
  `PackAlternative`, `RequestValidator`. Kararlar `docs/sozlesme.md`'de: brüt ağırlık sınırı daraya dahil, `Unit` 1'den
  başlar, en az %60 taban desteği, 500 birim ve 20 kutu sınırı.
- Testler: 38 (7 desi, 16 elle hesaplanmış vaka, 10 doğrulama, 4 özellik, 1 performans). Özellik testleri FsCheck ile
  rastgele sipariş ve kutu setleri üretir (her koşuda 300'er örnek, bir kez 5000 örnekle de denendi) ve her sonuçta
  çakışma, taşma, ağırlık sınırı, havada birim, birim korunumu, desi hesabı, belirlenimcilik ve "hiçbir tek kutu tipinden
  kötü değil" koşullarını denetler.
- Performans (bu konteyner, 4 çekirdek, .NET 10 Release, JIT): 50 birim, 8 satır, 10 kutu tipi senaryosu paket başına
  15–20 ms. Tarayıcıdaki WebAssembly ölçümü 2. kilometre taşında.
- Işın genişliği: aynı rastgele sipariş örneğinde genişlik 1, 4 ve 16 için toplam ücretlendirilen ağırlık 11765,
  11656 ve 11573 (genişlik 1'e göre %0,9 ve %1,6 iyileşme). Genişlik 4 başlangıç seçimi; WebAssembly süresi ölçülünce
  gözden geçirilecek.
- Yapay zekânın hızlandırdığı yer: sezgiselin iskeleti ve testlerin büyük kısmı ilk denemede derlendi. Düzeltme gereken
  yer: özellik testi ilk koşuda gerçek bir hata buldu. Öneri ile alternatifler karşılaştırılırken "kutuya hiç sığmayan"
  ve "kutu sınırı yüzünden kalan" birimler ayrı sayılıyordu; aynı sayıda yerleşmemiş birimi olan daha pahalı bir çözüm
  seçilebiliyordu. Karşılaştırma yerleşmemiş birimlerin toplamına göre yapılacak şekilde düzeltildi.

## 2026-12-12 · Pakt MCP

- **Sunucunun temeli** (`src/Pakt.Mcp`): resmî C# MCP SDK'sı `ModelContextProtocol` 2.4.1, Generic Host, stdio üzerinden
  (standart girdi/çıktı) haberleşme; kayıtlar (log) stderr'e yazılır. .NET aracı (dotnet tool) olarak paketlenir (`pakt-mcp`) ve
  `McpServer` paket türüyle `.mcp/server.json` dosyasını içerir; bu yapı SDK'nın resmî şablonundan
  (`Microsoft.McpServer.ProjectTemplates` 1.2.1) alındı. `dotnet pack` çıktısı 1 473 020 bayt; paket yerel klasörden
  `dotnet tool install` ile kuruldu ve `pakt-mcp` komutuyla stdio üzerinden denendi.
- **Araçlar**: `calculate_desi`, `pack_order`, `compare_boxes`, `recommend_box_set`; "örnek" etiketli 6 kutuyu veren
  `pakt://boxes/samples` kaynağı (resource) ve `shipping_cost_analysis` hazır komutu (prompt). Bütün ölçüler mm, ağırlıklar g;
  açıklamalar cm ve kg'ın nasıl çevrileceğini söyler. Girdi hataları bir arada, hangi alanda olduğuyla (`items[1].weightG ...`)
  ve nasıl düzeltileceğiyle döner. Sonuçlar hem yapılı veri (structured content, çıktı şemasıyla) hem de okunabilir JSON metni.
- **Planlayıcı** (`src/Pakt.Planning`): sipariş geçmişi CSV (virgül, noktalı virgül ya da sekmeyle ayrılmış) ya da JSON; aday
  kutu verilmezse adaylar siparişlerden çıkarılır. Her sipariş her aday kutuya ayrı ayrı yerleştirilir (maliyet tablosu), sonra
  açgözlü (greedy) seçim ve kutu değiştirerek yerel iyileştirme yapılır. Bir siparişte farklı kutu ölçülerini birlikte kullanmak
  planlamada hesaba katılmaz; bu bilerek yapılmış bir sadeleştirme.
- **Ölçüm**: 1000 sipariş × 30 aday kutu, k = 4, motor 30 000 kez çağrılıyor, 4 çekirdekli bulut makinesi:
  - testteki basit raf yerleştiricisiyle (Debug): 300 ms.
  - gerçek motorla (`pakt-web` dalındaki `Packer`, geçici bir çalışma kopyasında birleştirilerek, Release): ilk çalıştırma 922 ms
    (JIT dahil), sonraki iki çalıştırma 382 ms ve 353 ms.
- **Testler**: planlayıcı 33, MCP 37 (7'si sunucuyu ayrı bir süreç olarak başlatıp SDK'nın istemcisiyle stdio üzerinden konuşur).
  Elle hesaplanan örneklerin hepsi gerçek motorla da geçti (yine geçici çalışma kopyasında). `.github/workflows/mcp.yml` testleri
  ve `dotnet pack`'i çalıştırır; yalnız PR'da ve main'de.
- **Yapay zekâ nerede hızlandırdı**: SDK'nın 2.x belgeleri sitede yoktu (yalnız 1.x vardı). API'yi paketin XML belgelerinden ve
  resmî şablondan çıkarmak, araç sınıflarını ve elle doğrulanmış test örneklerini yazmak dakikalar sürdü.
- **Nerede düzeltme gerekti**: yazdığım `snake_case` enum dönüştürücüsü SDK'nın varsayılan dönüştürücüsünün gerisinde kaldığı
  için şemada `UpToWhole` göründü (dönüştürücü listenin başına alındı); bir testte siparişlerin sırası yanlış beklenmişti; bir
  test yorumunda kutu sayısı yanlış hesaplanmıştı. Hepsi testler ilk çalıştırıldığında yakalandı.

## 2026-12-12 · Pakt MCP · motorla birleşme

- Dal, motor PR'ının (#1) son commit'i `02e6a5b` üzerine rebase edildi; sunucuda geçici yer tutucunun yerine motorun `Packer`'ı
  geldi. Ortak dosyalarda (`docs/gunluk.md`) iki oturumun bölümleri de korundu.
- Orkestratörün önerisiyle planlayıcı motoru daha az çağırıyor: bir ürünün hiçbir duruşta giremediği ya da tek başına ağırlık
  sınırını aştığı kutular motor çağrılmadan elenir, içeriği aynı olan siparişler bir kez hesaplanır, paralel hesap isteğe
  bağlıdır (`IPacker` arayüzü aynı anda birden çok thread'den çağrılabileceğini garanti etmez; sunucu, motorun `Packer`'ı buna
  uygun olduğu için işlemci sayısı kadar paralel çalışır).
- **Ölçüm** (gerçek motor, Release, 4 çekirdek, JIT için küçük bir ısınma çalıştırmasından sonra; üç ayrı süreç): 1000 sipariş ×
  30 aday kutu, k = 4. 30 000 çiftin 12 780'i elendi, motor 17 220 kez çağrıldı. Sıralı hesap 690, 753, 745 ms; 4 thread ile 170,
  174, 153 ms. Plan iki durumda da aynı (toplam 14 575). Önceki ölçümden (353–382 ms) farkı: o rakamlar aynı süreçte tam bir
  1000'lik çalıştırmadan sonraki ikinci ve üçüncü çalıştırmalardı; bu ölçümde ısınma yalnız 50 siparişti, JIT henüz en hızlı kodu
  üretmemiş olabilir.
- Örnek konuşma (`docs/mcp.md`) sunucuya stdio üzerinden gerçekten gönderilen çağrılarla yazıldı. 120 siparişlik uydurma örnek
  geçmişte 3 960 çiftten 1 144'ü motora gitti; planlama 64 ms sürdü.
- `dotnet pack` çıktısı artık 1 499 960 bayt (motor dahil).
- Sipariş kalemlerine ve kutulara kimlik verilmemişse, adları benzersizse kimlik olarak adları kullanılıyor; sonuçlarda `item-1`
  yerine `Kupa` görünüyor.
- **Testler**: motor 38, planlayıcı 41 (4'ü gerçek motorla), MCP 41 (10'u sunucuyu ayrı bir süreç olarak başlatır).
- **Düzeltme gereken yer**: motor çağrılarını sayan bir testte beklenen sayı, ön eleme gelince 20'den 14'e indi; beklenti elle
  yeniden sayıldı ve açıklaması yazıldı.

## 2026-12-12 · Pakt · 2. kilometre taşı: WebAssembly köprüsü

- `Pakt.Engine.Json`: System.Text.Json kaynak üreteciyle `EngineJson` (camelCase, enum'lar metin, `volumeMm3` yazılmaz)
  ve `JsonBridge` (`Pack`, `CalculateDesi`; JSON alır, `{"result"}` ya da `{"error"}` verir, hiç fırlatmaz).
  Köprü motor projesinde durduğu için testlenebilir; `Pakt.Engine.Wasm` yalnız iki `[JSExport]` satırıdır.
- Testler: 45 (köprü için 7 yeni).
- Paket boyutu (`dotnet publish`, trim tam, ölçüm `web/scripts/build-engine.mjs` çıktısı): 3623 KB ham, **1102 KB Brotli**.
  AOT ile denendi: 2.2 MB Brotli.
- Tarayıcı süresi (Playwright Chromium, headless, bu konteyner; Web Worker içinde, 50 birim / 10 kutu senaryosu):
  - Yorumlayıcı: ısınma çağrısından sonraki ilk gerçek çağrı 205 ms, sonraki çağrılar 60–145 ms. Isınmasız ilk çağrı 564 ms.
  - AOT: ısınmadan sonra ilk çağrı 101 ms, sonra 24–48 ms.
  - Karar: yorumlayıcı. 300 ms hedefi ısınmayla karşılanıyor, indirme yarı yarıya küçük. İşçi yüklenince tek birimlik
    bir siparişle motoru ısıtıyor.
- Not: 1. taştaki "paket başına 15–20 ms" JIT'in ısınmadığı ölçümdü; 50 ısınma koşusundan sonra yerel süre 3,9 ms.
- Yapay zekânın hızlandırdığı yer: kaynak üreteci ayarları ve işçi yükleyicisi ilk denemede çalıştı. Düzeltme: seçenek
  nesnesine bağlanan bir bağlam (context) seçenekleri salt okunur yapıp tip başlatıcısını düşürdü; test yakaladı.

## 2026-12-12 · Pakt · 3. ve 4. kilometre taşı: web, E2E ve CI

- Angular 22.3 (standalone, signals, zone'suz), three.js 0.187. Motor Web Worker'da; 3D sahne `@defer` ile yalnız
  görünür olunca yüklenir. Üretim derlemesi: ilk yük 217 KB ham / ~61 KB sıkıştırılmış (Angular CLI tahmini), 3D parçası
  577 KB ham / ~120 KB, motor 1102 KB Brotli.
- Durum URL parçasında (`#s=`, deflate-raw + base64url): paylaşım bağlantısı sunucuya hiçbir şey göndermez.
- Playwright: 13 senaryo, masaüstü ve telefon projelerinde 22 koşu yeşil (4'ü bilerek tek projede). Uygulama
  `/lab/pakt/` alt yolunda sunularak test edilir. axe-core ile iki temada WCAG 2.1 A/AA denetimi.
- CI (`ci.yml`): .NET build + test, `wasm-tools` kurulumu, WASM publish, alt yol için Angular build, E2E. İlk koşuda
  iki iş de yeşil.
- Sezgisel düzeltmesi: ekranda defterlerin boşluklarda dik durduğu görülünce yerleşim kuralı "ilk uyan nokta" yerine
  "üst yüzü en alçakta kalan nokta ve yönelim" yapıldı. Sabit tohumlu 50 rastgele siparişte toplam ücretlendirilen
  ağırlık 1256,67'den 1247,30'a, yerleşmeyen birim 280'den 279'a indi; 50 birimlik senaryo yerelde 4–5 ms, tarayıcıda
  ısınma sonrası ilk çağrı 200 ms ile aynı kaldı.
- Yapay zekânın hızlandırdığı yer: bileşenler, worker köprüsü ve testler kısa sürede çalışır hâle geldi. Düzeltme
  gerekenler: telefonda tek sütunlu ızgara içeriğe göre genişleyip sayfayı yana taşırdı (`minmax(0, 1fr)`); ürün
  satırında ad alanı sıfıra çöktü; axe, kutu listesindeki yanlış `radiogroup` rolünü ve açık temada üst üste binen
  zemin tonlarındaki düşük etiket kontrastını yakaladı; ilk paylaşım testi hesap bitmeden toplamı okuyordu.

## 2026-12-12 · Pakt · planlayıcı için ölçüm ve hızlı yol

- Orkestratörün isteğiyle iki ölçüm (bu konteyner, 4 çekirdek, .NET 10 Release, 50 ısınma + 200 koşu ortalaması, üç tekrar):
  - 50 birim × 10 kutu tipi: paket başına 2,8–3,0 ms.
  - 5 birim × 1 kutu tipi: paket başına 0,05 ms. Tek kutu tipinde karma arama ile o tipin alternatifi aynı iş olduğundan
    artık bir kez yapılıyor; bu vaka 0,09 ms'den 0,05 ms'ye indi.
- Sığmayacağı belli birimler zaten erken eleniyor: tek başına hiçbir kutuya sığmayan ya da ağır gelen birim aramaya hiç
  girmez; doldurmada hacmi ya da ağırlığı kalan yeri aşan birim geometriye bakılmadan geçilir; aynı satırın reddedilen
  biriminden sonrakiler yeniden denenmez.
- `Packer` durumsuzdur (yalnız salt okunur ışın genişliği); her doldurma kendi nesnesini kurar. Tek bir örneği 32 paralel
  çağrıyla paylaşan test aynı sonucu doğrular. Test sayısı 47.

## 2026-12-12 · Pakt MCP · motorun son hâliyle

- Dal, #1'in son commit'i `b6f108b` üzerine yeniden rebase edildi. `Pakt.slnx`'te bütün proje satırları (Engine.Wasm dahil, #1'deki
  sırasıyla) korundu; bu günlükte bölümler commit saatine göre sıralandı.
- Motor yerleştirme kuralını değiştirdiği için ("üst yüzü en alçakta kalan yer") örnek konuşmadaki planlama çıktısı yeniden
  kaydedildi: önerilen kutu setinin toplamı 782'den 786'ya, şu an kullanılan kutularınki 1260'tan 1267'ye çıktı; kazanç 481
  (%38,0). Diğer çağrıların çıktısı değişmedi. Planlama bu çalıştırmada 56 ms sürdü.
- 1000 × 30 ölçümü yeniden yapıldı (aynı yöntem, üç ayrı süreç): sıralı 670, 616, 663 ms; 4 thread ile 128, 142, 124 ms; motor
  17 220 kez çağrıldı, plan iki durumda da aynı (toplam 14 491).
- Testler: motor 47, planlayıcı 41, MCP 41; hepsi geçti. `dotnet pack` çıktısı 1 575 270 bayt.

## 2026-12-12 · Pakt · ara genişliklerde sayı kutuları

- Orkestratörün yayın öncesi kontrolü: 1200 px'te iki sütunlu düzende "Sipariş" kartı daralınca ölçü kutuları rakamları
  kesiyordu. Satır düzeni pencere genişliğine (`@media`) bakıyordu, kartın genişliğine değil.
- Düzeltme: satırlar container query ile kartın genişliğine göre diziliyor (ürün 620 px, kutu 520 px eşiği); ölçü
  sütunları en az 4,25rem, bu da mono yazıda dört haneye yetiyor.
- Yeni E2E kontrolü 720, 900, 1040, 1200 ve 1300 px'te her sayı kutusuna olay tetiklemeden "8888" yazıp
  `scrollWidth ≤ clientWidth` denetliyor. Eski derlemede 1040, 1200 ve 1300 px'te düştü (her birinde 14 kutu), yenisinde
  geçiyor. Playwright: 27 koşu yeşil, 9'u bilerek tek projede.

## 2026-12-12 · Pakt · arayüz Türkçesi

- Mert'in geri bildirimi: arayüz metinleri İngilizceden düz çevrilmiş gibi okunuyordu. `tr.ts`'teki bütün metinler,
  `index.html`, örnek koli adları ve README'nin Türkçe kısmı, satıcının ve kargocunun kullandığı Türkçeyle yeniden
  yazıldı. Başlıcaları: "kutu" → "koli" (kargoya verilen karton
  kutunun sektördeki adı), "U × G × Y" → "E × B × Y" (yalnız etiket; motorun alanları ve sırası aynı, desi sıradan
  etkilenmez), "Kargo kuralı" → "Desi hesabı", "Yerleşmeyen" → "Sığmayan", "Tablodan yapıştır" → "Excel’den yapıştır".
- Ders: arayüz metni İngilizce düşünülüp çevrilmemeli; önce kullanıcının bu işi nasıl anlattığına bakılmalı.
- Mert'in kararıyla "ücretlendirilen ağırlık" olduğu gibi kaldı; önerilen "ücrete esas ağırlık" uygulanmadı.

## 2026-12-12 · Pakt MCP · Türkçe metinler ve 1.0.0 paketi

- Mert'in geri bildirimiyle sunucunun Türkçe metinleri (`Texts.cs`), `docs/mcp.md`, NuGet sayfası ve bu günlükteki Pakt MCP
  bölümleri, satıcının ve kargocunun kullandığı dille yeniden yazıldı: "en × boy × yükseklik", "sığmayan ürünler", "kutu ölçüsü",
  "stokta tutmak" gibi. Mert'in kararıyla "ücretlendirilen ağırlık" olduğu gibi kaldı.
- Paket NuGet yayınına hazırlandı: sürüm 1.0.0, etiketler, proje ve depo adresleri; `.mcp/server.json`'daki sürüm ve paket adı
  aynı. İkisinin birbirinden ayrılmadığını yeni bir test denetliyor. Lisans alanı Mert'in kararını bekliyor.
- Lisans MIT (Mert'in kararı): repo kökünde `LICENSE`, pakette `PackageLicenseExpression`. Yayın için `.github/workflows/nuget.yml`:
  `mcp-v*` etiketiyle ya da elle tetiklenir; etiketteki sürüm proje dosyasıyla uyuşmazsa açık bir hatayla durur (yerelde betikle
  denendi), sonra testler, paket ve `dotnet nuget push --skip-duplicate`. Kurulum
  belgeleri NuGet adıyla (`dnx Pakt.Mcp`, `dotnet tool install -g Pakt.Mcp`) yazıldı; `dnx` ve `dotnet tool` .NET 10 SDK ile gelir.
- Testler: motor 47, planlayıcı 41, MCP 43; hepsi geçti.

## 2026-12-12 · Pakt · GitHub Pages

- Mert'in kararı: repo herkese açılacak, web uygulaması GitHub Pages'ten https://mmerteser.github.io/Pakt/ adresinde yayınlanacak.
- `.github/workflows/pages.yml`: main'e push'ta ve elle; motoru WebAssembly'ye derler, `--base-href /Pakt/` ile
  Angular derler, `.br` ve `.gz` kopyalarını atar (Pages kendisi sıkıştırır, onları sunmaz), Pages'e yükler. Aynı anda
  tek yayın.
- E2E'nin alt yolu artık `PAKT_BASE` ile seçiliyor. `/Pakt/` ve `/lab/pakt/` derlemelerinin ikisinde de 27 koşu yeşil.

## 2026-12-12 · Pakt MCP · Trusted Publishing

- Mert'in itirazıyla yayın yöntemi değişti: nuget.org uzun ömürlü API anahtarlarını önermiyor, GitHub Actions için Trusted
  Publishing öneriyor. Yayın artık Trusted Publishing ile yapılıyor (nuget.org policy: repo mmerteser/Pakt, workflow nuget.yml).
- `.github/workflows/nuget.yml`: `permissions: id-token: write, contents: read`; paketten sonra `NuGet/login@v1`
  (`user: merteser`) iş akışının OIDC belirteciyle kısa ömürlü bir anahtar alır, `dotnet nuget push` onu kullanır. Repo sırrı ve
  onu denetleyen adım kaldırıldı. Etiket ile sürüm denetimi, testler ve `mcp-v*` / elle tetikleme olduğu gibi kaldı.
- İş akışı yalnız etiketle ya da elle çalıştığı için GitHub'da henüz koşmadı; ilk yayında doğrulanacak.
