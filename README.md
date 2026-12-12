# Pakt

**Canlı:** https://mmerteser.github.io/Pakt/

> **In English.** Pakt takes an e-commerce order and the boxes a seller keeps in stock, and finds the box, or mix of
> boxes, with the lowest chargeable weight (the larger of volumetric "desi" and kilograms). It shows the packing in 3D,
> step by step, and how much it saves against the seller's usual box. One deterministic C# engine runs in three places:
> in the browser as WebAssembly, behind an MCP server for Claude, and under property-based tests. Everything stays in
> the browser; a share link carries the order in the URL fragment.

Pakt, siparişteki ürünleri elindeki kolilere yerleştirir ve **ücretlendirilen ağırlığı en düşük** koliyi, gerekirse birkaç
koliyi birlikte bulur. Kargo firması kolinin desisine ve kilosuna bakar, hangisi büyükse ücreti ondan alır; Pakt her koli
çeşidini dener, ürünlerin koliye nasıl dizileceğini üç boyutlu gösterir ve genelde kullandığın koliye göre ne kadar
kazandırdığını söyler.

![Pakt, koyu tema: örnek siparişin önerisi, tasarruf cümlesi ve üç boyutlu yerleşim](docs/img/pakt-desktop-dark.png)

<img src="docs/img/pakt-phone-light.png" alt="Pakt, telefonda açık tema" width="300">

Ekran görüntüleri uygulamanın kendisinden Playwright ile alınır (`web/scripts/screenshots.mjs`).

## Ne yapar

- **Girdi:** ürünler (ölçü, ağırlık, adet, "bu taraf yukarı"; Excel'den yapıştırılabilir), koliler (iç ve dış ölçü,
  dara, azami ağırlık; hazır ölçüler "örnek" diye etiketli), desi hesabı (bölen ve yuvarlama; varsayılan 3000, yukarı
  tam sayıya) ve genelde kullandığın koli.
- **Sonuç:** önerilen koli ya da koliler; desi, brüt kg, ücretlendirilen ağırlık, doluluk oranı; her koli çeşidinin tek
  başına sonucu; tasarruf cümlesi; sığmayan ürünler ve nedenleri.
- **3D:** döndür, yakınlaştır (klavyeyle de: oklar ve +/-), birimleri tek tek yerleştiren oynatma. Ürünler renk ve
  numarayla ayrılır. `prefers-reduced-motion`'da animasyon yok.
- **Paylaşım:** sipariş adresin `#s=` parçasında durur. Parça sunucuya gönderilmez; çerez, analitik, dış istek yok.

Pakt hiçbir kargo firmasının tarifesine dayanmaz: desi bölenini ve yuvarlamayı kullanıcı belirler.

## Mimari

Tek motor, üç yerde:

```mermaid
flowchart LR
  subgraph engine["Pakt.Engine (C#, .NET 10)"]
    contract["Contracts.cs<br/>sözleşme"]
    packer["Packer<br/>extreme point + ışın araması"]
    json["JsonBridge<br/>kaynak üretilmiş JSON"]
  end
  tests["Pakt.Engine.Tests<br/>xUnit + FsCheck"] --> packer
  json --> wasm["Pakt.Engine.Wasm<br/>[JSExport], WebAssembly"]
  wasm --> worker["Web Worker"]
  worker --> web["web/ · Angular + three.js"]
  packer --> mcp["Pakt.Mcp<br/>MCP sunucusu (Claude)"]
  packer --> json
```

- **Motor** (`src/Pakt.Engine`): milimetre ve gram, hepsi tam sayı; deterministik. Tek kutu extreme-point sezgiseliyle
  doldurulur (her birim, üst yüzü en alçakta kalacak nokta ve yönelime; tabanının en az %60'ı desteklenmeden konmaz).
  Çoklu kutu için kutu tipleri üzerinde ışın araması yapılır; her kutu tipi ayrıca tek başına denenir ve öneri hiçbir
  tek tipten kötü olamaz. Kurallar ve gerekçeler: [`docs/sozlesme.md`](docs/sozlesme.md).
- **WebAssembly** (`src/Pakt.Engine.Wasm`): `JsonBridge`'i iki `[JSExport]` ile açar; trim'e uygun, Brotli ile 1102 KB.
  Web Worker içinde yüklenir, arayüz donmaz.
- **Web** (`web/`): Angular 22 (standalone bileşenler, signals), three.js. Metinler tek dosyada
  (`web/src/app/i18n/tr.ts`), yazı tipleri pakete gömülü.
- **MCP** (`src/Pakt.Mcp`): aynı motoru Claude'a araç olarak açar; ayrıntı `docs/mcp.md`.

## Yerelde çalıştırma

Gerekenler: .NET 10 SDK ve `wasm-tools` iş yükü (`dotnet workload install wasm-tools`), Node.js 22.

```bash
# Motor ve testleri
dotnet test Pakt.slnx

# Web
cd web
npm ci
npm run engine        # motoru WebAssembly'ye derler, public/engine'e koyar
npm start             # http://localhost:4200

# Uçtan uca testler (alt yolda sunulmuş üretim derlemesiyle)
npm run build:lab
npx playwright install chromium
npm run e2e
# GitHub Pages'teki alt yolla: npx ng build --base-href /Pakt/ && PAKT_BASE=/Pakt/ npm run e2e
```

## Statik yayın

`web/` derlemesi düz statik dosyadır; sunucu kodu yoktur.

- GitHub Pages: `.github/workflows/pages.yml` main'e her push'ta `--base-href /Pakt/` ile derleyip
  https://mmerteser.github.io/Pakt/ adresine yayınlar.
- Kökte yayın: `npm run build`. Alt yolda yayın: `npx ng build --base-href /lab/pakt/` (ya da `npm run build:lab`).
  Motor dosyaları `document.baseURI`'ye göre yüklendiği için alt yol yalnız bu derleme ayarıdır.
- Çıktı: `web/dist/web/browser/`. `.wasm` dosyaları `application/wasm` türüyle sunulmalı.
- Motor klasöründe her dosyanın `.br` ve `.gz` hâli de vardır; sunucu önceden sıkıştırılmış dosya veriyorsa
  (`brotli_static`, `gzip_static`) indirme küçülür.

## Nasıl yapıldı

Pakt, Mert Eser'in yönettiği iki Claude Code oturumuyla tek günde (2026-12-12) yapıldı: bu oturum motor, WebAssembly
ve web; ikinci oturum MCP sunucusu. Ayrıntılı günlük: [`docs/gunluk.md`](docs/gunluk.md).

- **Ölçülenler:** 47 .NET testi (16 elle hesaplanmış vaka, 4 FsCheck özelliği her koşuda 300'er rastgele sipariş,
  doğrulama, JSON köprüsü, desi, paralel çağrı); 18 Playwright senaryosu masaüstü ve telefonda (27 koşu), iki temada axe WCAG 2.1 AA.
  50 birim ve 10 kutu tipi: yerelde yaklaşık 3 ms, 5 birim ve 1 kutu tipi 0,05 ms; tarayıcıda (Web Worker, WebAssembly yorumlayıcı) ısınma sonrası ilk çağrı
  200 ms, sonrakiler 60–145 ms. İlk yük ~61 KB sıkıştırılmış JavaScript ve CSS; 3D parçası ~120 KB, motor 1102 KB.
- **Yapay zekânın hızlandırdığı yer:** sezgiselin iskeleti, JSON köprüsü, worker yükleyicisi, bileşenler ve testlerin
  çoğu ilk denemede çalıştı.
- **Düzeltme gereken yerler:** özellik testi, öneriyle alternatifleri yanlış ölçütle karşılaştıran bir hatayı ilk koşuda
  buldu. Ekran görüntüsünde defterlerin boşluklarda dik durduğu görülünce yerleşim kuralı değişti; sabit örnekte toplam
  maliyet %0,75 düştü. axe, yanlış bir ARIA rolünü ve açık temada düşük kontrastı yakaladı. Telefonda sayfanın yana
  taşması ve ara genişliklerde rakamları kesen ölçü kutuları ekranda görülüp düzeltildi. İlk arayüz metinleri
  İngilizceden düz çevrilmiş gibi duruyordu ("U × G × Y", "Yerleşmeyen", "Kargo kuralı"); Mert'in geri
  bildirimiyle satıcının ve kargocunun kullandığı Türkçeye çevrildi ("E × B × Y", "Sığmayan", "Desi hesabı", "koli").
