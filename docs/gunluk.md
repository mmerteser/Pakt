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
