# Pakt MCP

Pakt'ın paketleme motorunu Claude'a araç olarak açan MCP sunucusu. Satıcı Claude Code'a ya da Claude Desktop'a kurar ve
"Şu üç ürünü hangi kutuya koyayım?", "Bu kutularla desi farkım ne?", "Geçen ayki siparişlerime bakarak hangi 4 kutu boyunu
stoklamalıyım?" diye sorar; Claude cevabı Pakt'ın araçlarını çağırarak verir.

- Kod: `src/Pakt.Mcp` (sunucu), `src/Pakt.Planning` (kutu envanteri planlayıcısı).
- Testler: `tests/Pakt.Mcp.Tests`, `tests/Pakt.Planning.Tests`. CI: `.github/workflows/mcp.yml`.
- NuGet paket sayfası metni: `src/Pakt.Mcp/README.md`.

## Kurulum

Gereken: .NET 10 çalışma zamanı (SDK, paketi derlemek için). Sunucu yerel çalışır, ağa çıkmaz, hiçbir şey kaydetmez.

Paket henüz NuGet'te yayımlanmadı; yayın Mert'in kararıdır. O güne kadar paket kaynaktan üretilir:

```bash
dotnet pack src/Pakt.Mcp -c Release -o ./artifacts
```

### Claude Code

Kurmadan, `dnx` ile (paket her seferinde yerel klasörden çözülür):

```bash
claude mcp add pakt -- dnx Pakt.Mcp --add-source /tam/yol/Pakt/artifacts --yes
```

Ya da .NET aracı olarak kurup komut adıyla:

```bash
dotnet tool install --global Pakt.Mcp --add-source ./artifacts
claude mcp add pakt -- pakt-mcp
```

Bütün projelerde görünsün istenirse `claude mcp add --scope user ...`.

### Claude Desktop

`claude_desktop_config.json` (macOS: `~/Library/Application Support/Claude/`, Windows: `%APPDATA%\Claude\`):

```json
{
  "mcpServers": {
    "pakt": {
      "command": "dnx",
      "args": ["Pakt.Mcp", "--add-source", "/tam/yol/Pakt/artifacts", "--yes"]
    }
  }
}
```

Araç olarak kurulduysa `"command": "pakt-mcp"` yeterli. Claude Desktop `PATH`'i her zaman kabuktan almaz; komut bulunamazsa
tam yolu yazın (`~/.dotnet/tools/pakt-mcp`, Windows'ta `%USERPROFILE%\.dotnet\tools\pakt-mcp.exe`).

NuGet'e yayımlandıktan sonra `--add-source` kısmı düşer: `dnx Pakt.Mcp --yes`. Paket bu yol için hazır: `McpServer` paket
tipini ve `.mcp/server.json` dosyasını taşır.

## Araçlar

Bütün uzunluklar **milimetre (mm)**, bütün ağırlıklar **gram (g)**, tam sayı. Kullanıcı cm ya da kg söylerse dönüştürmeyi
modelin yapacağı açıklamalarda yazar (cm × 10, kg × 1000). Desi = dış U × G × Y (cm) / bölen; ücretlendirilen ağırlık =
max(desi, brüt kg). Bölen (varsayılan 3000) ve yuvarlama (`up_to_whole`, `up_to_half`, `none`) her araçta parametredir;
Pakt hiçbir gerçek kargo firmasının tarifesini bilmez ve iddia etmez.

| Araç | Ne yapar | Ana girdiler |
| --- | --- | --- |
| `calculate_desi` | Tek koli için desi, kg ve ücretlendirilen ağırlık; hesabı yazıyla da verir. | dış ölçü (mm), brüt ağırlık (g) |
| `pack_order` | Bir sipariş için en düşük toplam ücretlendirilen ağırlığı veren kutu ya da kutular; her kutunun içeriği, desisi, kg'ı, doluluğu; sığmayan birimler gerekçesiyle. İstenirse birimlerin x/y/z konumları. | `items`, `boxes` (verilmezse örnek kutular) |
| `compare_boxes` | Siparişi her kutu boyuna ayrı ayrı koyar, boyları sıralar ve en iyisine göre farkı verir; boyların karışabildiği sonucu da ekler. | `items`, `boxes` |
| `recommend_box_set` | Sipariş geçmişinden stoklanacak k kutu boyunu seçer; her siparişin hangi kutuya gittiğini, hiçbir kutuya sığmayanları ve mevcut kutu düzenine göre tasarrufu verir. | `boxCount`, `history` ya da `historyFile`, isteğe bağlı `candidateBoxes`, `currentBoxes` |

Kaynak: `pakt://boxes/samples`, "örnek" etiketli 6 kutu ölçüsü (gerçek bir üreticinin ürünü değil; dış ölçü = iç + her yönde
5 mm duvar; dara bilinmediği için 0). Biçimi `boxes` parametresiyle aynıdır, doğrudan verilebilir.

İstem: `shipping_cost_analysis` (Kargo maliyeti analizi). Sipariş geçmişini ve kutu sayısını alır, Claude'u adım adım
analize yönlendirir.

Bütün araçlar salt okunurdur (`readOnlyHint`), dış dünyaya dokunmaz (`openWorldHint: false`) ve aynı girdiye aynı cevabı
verir. Sonuç hem yapılandırılmış içerik (çıktı şemasıyla) hem de JSON metni olarak döner.

### Hatalar

Girdi hataları araç hatası (`isError: true`) olarak döner ve modelin tek denemede düzeltebileceği biçimdedir: bütün sorunlar
birlikte, alan yoluyla, yanlış değerle ve nasıl düzeleceğiyle. Örnek (gerçek çıktı, stdio testinden):

```
items[0].heightMm is -5 but must be a positive whole number of millimetres (cm × 10).
```

10 m'den uzun ölçü ya da 1 t'dan ağır ağırlık "iki kez çarpılmış olabilir mi?" diye sorar. Dış ölçü verilmemiş kutuda desi iç
ölçüden hesaplanır ve sonuç bunu not olarak söyler.

## Sipariş geçmişi biçimi

Her satır bir sipariş kalemidir. Aynı `order_id`'yi taşıyan satırlar tek sipariştir.

| Sütun | Zorunlu | Anlam |
| --- | --- | --- |
| `order_id` | evet | sipariş no |
| `product` | evet | ürün adı ya da kodu |
| `length_mm`, `width_mm`, `height_mm` | evet | bir birimin ölçüsü, mm |
| `weight_g` | evet | **bir** birimin ağırlığı, g |
| `quantity` | hayır | adet, varsayılan 1 |
| `keep_upright` | hayır | `true` ise ürün dik kalır (yalnız dikey eksende döner) |

CSV virgül, noktalı virgül ya da sekmeyle ayrılabilir (başlık satırından anlaşılır), alanlar çift tırnakla sarılabilir, sütun
sırası serbesttir. JSON aynı anahtarlarla satır dizisi ya da `{ "order_id": ..., "items": [ ... ] }` dizisidir. Hatalı satır,
satır numarasıyla bildirilir. `historyFile` mutlak yol ister ve en çok 20 MB okur.

```csv
order_id;product;length_mm;width_mm;height_mm;weight_g;quantity
1001;Kupa;120;90;100;350;2
1001;Mum;80;80;100;200;1
1002;Kitap;240;170;30;500;1
```

## Planlayıcı nasıl çalışır

`Pakt.Planning.BoxSetPlanner`, motoru yalnız `IPacker` üzerinden kullanır ve değiştirmez.

1. **Maliyet tablosu.** Her sipariş, her aday kutuya tek başına paketlenir (aynı boydan birden çok kutuya izin vardır).
   Hücre: toplam ücretlendirilen ağırlık ya da "sığmaz".
2. **Puan.** Bir kutu kümesinde her sipariş, kümedeki en ucuz boyuna gider. Önce hiçbir boya sığmayan sipariş sayısı, sonra
   toplam ücretlendirilen ağırlık karşılaştırılır.
3. **Açgözlü başlangıç**, k kez puanı en çok iyileştiren adayı ekler. **Yerel iyileştirme**, seçili bir boyu seçilmemiş biriyle
   takas etmek puanı iyileştirdiği sürece takas eder.
4. **Gereksiz çağrı yok.** Bir birim bir kutuya izin verilen hiçbir yönde girmiyorsa (sıralanmış kenarlar; dik ürünlerde
   yükseklik ve taban) ya da tek başına kutunun taşıyabileceğinden ağırsa, o çift motor çağrılmadan "sığmaz" sayılır. Aynı
   içerikli siparişler (ölçü, ağırlık, adet, yönelim; sipariş no ve ürün adı fark etmez) bir kez paketlenir. Motorun `Packer`'ı
   durumsuz ve thread-safe olduğundan sunucu siparişleri işlemci sayısı kadar paralel paketler; sonuçlar konumlarına yazıldığı
   için plan paralellikten bağımsızdır.
5. **Tasarruf**, mevcut kutu düzeni verilmişse aynı yöntemle hesaplanır ve yalnız iki kümenin de gönderebildiği siparişler
   üzerinden karşılaştırılır.

Adaylar verilmezse siparişlerden üretilir (`CandidateGrid`): her siparişin zarfı (en uzun ve en geniş birim tabanı; yükseklik
en uzun birimle, hacmin %80 doluluk verdiği yükseklik arasında büyük olanı, düz istifi geçmeden) ızgaraya (varsayılan 20 mm)
yukarı yuvarlanır. Çok fazlaysa hacme göre eşit aralıklı seçilir, en küçük ve en büyük korunur, hepsini kapsayan bir kutu
eklenir. Dış ölçü varsayılan 5 mm duvarla hesaplanır; gerçek karton kalınlığı biliniyorsa `wallMm` ile verilmelidir.

Aynı girdi her zaman aynı planı verir: adaylar sırayla denenir, eşitlikte önceki kalır, motor deterministiktir.

**Ölçüm** (gerçek motor, Release, 4 çekirdekli bulut makinesi; `RealEngineTests`): 1000 rastgele sipariş ve 30 üretilmiş aday,
k = 4. 30 000 çiftin 12 780'i motor çağrılmadan elendi, 17 220 paketleme çağrısı kaldı. Seri 690–753 ms, 4 iş parçacığıyla
153–174 ms (üç koşu); iki ayarda plan aynı. Örnek konuşmadaki 120 siparişlik geçmişte 3 960 çiftten 1 144'ü motora gitti.
Ayrıntı: `docs/gunluk.md`.

## Sınırlar

- Bir sipariş en çok 500 birim; bir paketlemede en çok 20 kutu (motorun sınırları).
- Planlayıcı bir siparişin içinde kutu boylarını karıştırmaz; her sipariş tek bir boya (gerekirse o boydan birkaç kutuya) gider.
  `pack_order` ise karıştırabilir.
- Üretilen adaylarda dara bilinmez, 0 sayılır; duvar kalınlığı bir varsayımdır.
- Geçmiş en çok 20 000 sipariş, aday en çok 100 kutu, k en çok 20.
- Kutu maliyeti (`UnitCost`) ve stok sınırları planlamaya girmez; ölçüt yalnız ücretlendirilen ağırlıktır.
- Desi kuralı kullanıcı ayarıdır; gerçek bir kargo tarifesi yerine geçmez.

## Örnek konuşma

Aşağıdaki çağrılar `pakt-mcp` sunucusuna stdio üzerinden gerçekten gönderildi; çıktılar sunucunun döndürdüğü JSON metnidir.
Yer kazanmak için kısaltılan yerler `…` ile ya da parantez içinde belirtildi. Kullanıcı soruları ve kutular örnektir: K1, K2, K3
ölçüleri ve daraları (180, 300, 450 g) uydurmadır; sipariş geçmişi `tests/Pakt.Mcp.Tests/Data/ornek-siparisler.csv`'deki
uydurma örnek veridir (120 sipariş). Claude'un bu rakamlarla yazdığı cevap modele göre değişeceği için buraya alınmadı.

### "40 × 30 × 25 cm, 2,5 kg bir koli kaç desi tutar?"

`calculate_desi`

```json
{
  "lengthMm": 400,
  "widthMm": 300,
  "heightMm": 250,
  "weightG": 2500
}
```

```json
{
  "desi": 10,
  "actualKg": 3,
  "chargeableWeight": 10,
  "chargedBy": "desi",
  "divisor": 3000,
  "rounding": "up_to_whole",
  "working": "40 × 30 × 25 cm / 3000 = 10 → desi 10; 2500 g → 3 kg; chargeable = max(10, 3) = 10"
}
```

### "Kupa (12 × 9 × 10 cm, 350 g) iki tane, mum (8 × 8 × 10 cm, 200 g) ve kitap (24 × 17 × 3 cm, 500 g). Hangi kutuya koyayım?"

Satıcının kutuları: K1 iç 25 × 20 × 15 cm, K2 iç 35 × 25 × 20 cm, K3 iç 45 × 35 × 30 cm; dış ölçüler her yönde 1 cm büyük.

`pack_order`

```json
{
  "items": [
    {
      "name": "Kupa",
      "lengthMm": 120,
      "widthMm": 90,
      "heightMm": 100,
      "weightG": 350,
      "quantity": 2
    },
    {
      "name": "Mum",
      "lengthMm": 80,
      "widthMm": 80,
      "heightMm": 100,
      "weightG": 200
    },
    {
      "name": "Kitap",
      "lengthMm": 240,
      "widthMm": 170,
      "heightMm": 30,
      "weightG": 500
    }
  ],
  "boxes": [
    {
      "id": "K1",
      "innerLengthMm": 250,
      "innerWidthMm": 200,
      "innerHeightMm": 150,
      "outerLengthMm": 260,
      "outerWidthMm": 210,
      "outerHeightMm": 160,
      "tareWeightG": 180
    },
    {
      "id": "K2",
      "innerLengthMm": 350,
      "innerWidthMm": 250,
      "innerHeightMm": 200,
      "outerLengthMm": 360,
      "outerWidthMm": 260,
      "outerHeightMm": 210,
      "tareWeightG": 300
    },
    {
      "id": "K3",
      "innerLengthMm": 450,
      "innerWidthMm": 350,
      "innerHeightMm": 300,
      "outerLengthMm": 460,
      "outerWidthMm": 360,
      "outerHeightMm": 310,
      "tareWeightG": 450
    }
  ]
}
```

```json
{
  "boxSource": "given",
  "totalChargeableWeight": 3,
  "boxCount": 1,
  "boxes": [
    {
      "boxId": "K1",
      "boxName": "K1",
      "inner": "250×200×150 mm",
      "outer": "260×210×160 mm",
      "contents": [
        {
          "itemId": "Kitap",
          "units": 1
        },
        {
          "itemId": "Kupa",
          "units": 2
        },
        {
          "itemId": "Mum",
          "units": 1
        }
      ],
      "grossWeightG": 1580,
      "desi": 3,
      "actualKg": 2,
      "chargeableWeight": 3,
      "chargedBy": "desi",
      "fillPercent": 53.6
    }
  ],
  "unplaced": [],
  "notes": []
}
```

Elle sağlama: K1 dış 26 × 21 × 16 cm = 8736 cm³ / 3000 = 2,91 → 3 desi; brüt 2 × 350 + 200 + 500 + 180 (dara) = 1580 g → 2 kg.

### "Büyük kutuya koysam farkı ne olur?"

`compare_boxes` (satır alanları kısaltıldı)

```json
{
  "items": "(aynı üç kalem)",
  "boxes": "(aynı K1, K2, K3)"
}
```

```json
{
  "boxSource": "given",
  "bestBoxId": "K1",
  "rows": [
    {
      "rank": 1,
      "boxId": "K1",
      "fitsAll": true,
      "boxesUsed": 1,
      "totalChargeableWeight": 3,
      "differenceFromBest": 0,
      "desiPerBox": 3,
      "averageFillPercent": 53.6
    },
    {
      "rank": 2,
      "boxId": "K2",
      "fitsAll": true,
      "boxesUsed": 1,
      "totalChargeableWeight": 7,
      "differenceFromBest": 4,
      "desiPerBox": 7,
      "averageFillPercent": 23
    },
    {
      "rank": 3,
      "boxId": "K3",
      "fitsAll": true,
      "boxesUsed": 1,
      "totalChargeableWeight": 18,
      "differenceFromBest": 15,
      "desiPerBox": 18,
      "averageFillPercent": 8.5
    }
  ],
  "mixed": {
    "totalChargeableWeight": 3,
    "boxIds": [
      "K1"
    ],
    "unplacedUnits": 0,
    "differenceFromBest": 0
  },
  "notes": []
}
```

### "Bu 120 siparişe bakarak hangi 3 kutu boyunu stoklamalıyım? Elimde K1, K2, K3 var."

`recommend_box_set`

```json
{
  "boxCount": 3,
  "historyFile": "/…/tests/Pakt.Mcp.Tests/Data/ornek-siparisler.csv",
  "currentBoxes": "(önceki çağrıdaki K1, K2, K3)"
}
```

```json
{
  "orders": 120,
  "candidates": 30,
  "candidateSource": "generated",
  "recommended": {
    "totalChargeableWeight": 782,
    "ordersThatFit": 120,
    "unfitOrderIds": [],
    "boxes": [
      {
        "boxId": "120x120x300",
        "inner": "120×120×300 mm",
        "outer": "130×130×310 mm",
        "orders": 27,
        "chargeableWeight": 74
      },
      {
        "boxId": "200x160x280",
        "inner": "200×160×280 mm",
        "outer": "210×170×290 mm",
        "orders": 55,
        "chargeableWeight": 252
      },
      {
        "boxId": "260x200x400",
        "inner": "260×200×400 mm",
        "outer": "270×210×410 mm",
        "orders": 38,
        "chargeableWeight": 456
      }
    ]
  },
  "current": {
    "totalChargeableWeight": 1260,
    "ordersThatFit": 120,
    "unfitOrderIds": [],
    "boxes": [
      {
        "boxId": "K1",
        "inner": "250×200×150 mm",
        "outer": "260×210×160 mm",
        "orders": 52,
        "chargeableWeight": 195
      },
      {
        "boxId": "K2",
        "inner": "350×250×200 mm",
        "outer": "360×260×210 mm",
        "orders": 18,
        "chargeableWeight": 147
      },
      {
        "boxId": "K3",
        "inner": "450×350×300 mm",
        "outer": "460×360×310 mm",
        "orders": 50,
        "chargeableWeight": 918
      }
    ]
  },
  "savings": {
    "comparableOrders": 120,
    "currentChargeableWeight": 1260,
    "recommendedChargeableWeight": 782,
    "saved": 478,
    "savedPercent": 37.9
  },
  "ordersByBox": {
    "120x120x300": [
      "S-0005",
      "S-0019",
      "S-0030",
      "… 24 sipariş daha"
    ],
    "200x160x280": [
      "S-0001",
      "S-0003",
      "S-0004",
      "… 52 sipariş daha"
    ],
    "260x200x400": [
      "S-0002",
      "S-0006",
      "S-0007",
      "… 35 sipariş daha"
    ]
  },
  "packCalls": 1144,
  "notes": [
    "Candidate sizes were generated from the orders with a 20 mm grid and an assumed 5 mm wall; tare is unknown and counted as 0."
  ]
}
```

Not: üretilen aday kutuların darası bilinmediği için 0 sayıldı, satıcının kutularında 180–450 g. Bu, karşılaştırmayı adaylar
lehine biraz kaydırabilir (dara yalnız kg tarafını etkiler); gerçek kullanımda aday kutular darasıyla `candidateBoxes` olarak
verilmelidir.

### Model kilogramı grama çevirmeyi unutursa

`pack_order`, `weightG: 0.35` ile:

```json
{"items": [{"name": "Kupa", "lengthMm": 12, "widthMm": 9, "heightMm": 10, "weightG": 0.35}]}
```

```
The arguments of pack_order could not be read: The JSON value could not be converted to a whole number. Path: $[0].weightG. Sizes are whole millimetres and weights whole grams, without decimals (cm × 10 → mm, kg × 1000 → g); rounding is up_to_whole, up_to_half or none.
```
