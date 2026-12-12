# Pakt MCP

Pakt'ın paketleme motorunu Claude'un kullanabileceği bir MCP sunucusu olarak sunar. Satıcı bunu Claude Code'a ya da Claude
Desktop'a ekler ve "Şu üç ürünü hangi kutuya koyayım?", "Bu kutular arasında desi farkı ne kadar?", "Geçen ayki siparişlerime
göre hangi 4 kutu ölçüsünü stokta tutmalıyım?" gibi sorular sorar. Claude cevabı Pakt'ın araçlarını (tool) çağırarak verir.

- Kod: `src/Pakt.Mcp` (sunucu), `src/Pakt.Planning` (hangi kutuların stokta tutulacağını hesaplayan planlayıcı).
- Testler: `tests/Pakt.Mcp.Tests`, `tests/Pakt.Planning.Tests`. CI: `.github/workflows/mcp.yml`.
- NuGet paket sayfasının metni: `src/Pakt.Mcp/README.md`.

## Kurulum

Bilgisayarda .NET 10 SDK kurulu olmalı (`dnx` ve `dotnet tool` komutları onunla gelir). Sunucu yalnız sizin bilgisayarınızda
çalışır: internete bağlanmaz, hiçbir şeyi kaydetmez. Paketin NuGet adı `Pakt.Mcp`'dir; `McpServer` paket türünü taşıdığı
için NuGet onu MCP sunucusu olarak tanır.

### Claude Code

Kurmadan, `dnx` ile (paket ilk çalıştırmada NuGet'ten indirilir):

```bash
claude mcp add pakt -- dnx Pakt.Mcp --yes
```

Ya da .NET aracı (dotnet tool) olarak kurup komut adıyla:

```bash
dotnet tool install -g Pakt.Mcp
claude mcp add pakt -- pakt-mcp
```

Sunucunun bütün projelerinizde görünmesini istiyorsanız komutu `claude mcp add --scope user ...` biçiminde yazın.

### Claude Desktop

`claude_desktop_config.json` dosyasına ekleyin (macOS: `~/Library/Application Support/Claude/`, Windows: `%APPDATA%\Claude\`):

```json
{
  "mcpServers": {
    "pakt": {
      "command": "dnx",
      "args": ["Pakt.Mcp", "--yes"]
    }
  }
}
```

.NET aracı olarak kurduysanız `"command": "pakt-mcp"` yazmanız yeterli. Claude Desktop, terminalinizdeki `PATH` ayarını her
zaman görmez; komut bulunamazsa tam yolunu yazın (`~/.dotnet/tools/pakt-mcp`, Windows'ta
`%USERPROFILE%\.dotnet\tools\pakt-mcp.exe`).

### Kaynak koddan

Paketi kendiniz derlemek isterseniz:

```bash
dotnet pack src/Pakt.Mcp -c Release -o ./artifacts
claude mcp add pakt -- dnx Pakt.Mcp --add-source /tam/yol/Pakt/artifacts --yes
```

### Yayın

Paket NuGet'e `.github/workflows/nuget.yml` ile gönderilir: `mcp-v1.0.0` gibi bir etiket push edildiğinde (ya da Actions
sekmesinden elle) etiketteki sürümün proje dosyasındakiyle aynı olduğu denetlenir, testler çalışır, paket derlenip NuGet'e
gönderilir.

Yayın yöntemi Trusted Publishing'dir (nuget.org policy: repo mmerteser/Pakt, workflow nuget.yml). Repoda uzun ömürlü bir API
anahtarı saklanmaz: `NuGet/login` adımı, iş akışının GitHub'dan aldığı kimlik belirtecini (OIDC) nuget.org'a gösterir ve
karşılığında yalnız o çalıştırma için geçerli, kısa ömürlü bir anahtar alır. Bunun için nuget.org'da `merteser` hesabında bu
repo ve iş akışı adıyla bir Trusted Publishing politikası tanımlı olmalıdır.

Sürüm yükseltirken `Pakt.Mcp.csproj` ve `.mcp/server.json` birlikte değişir (bir test ikisinin aynı olduğunu denetler).

## Araçlar

Bütün ölçüler **milimetre (mm)**, bütün ağırlıklar **gram (g)** ve tam sayıdır. Kullanıcı cm ya da kg verirse, araç
açıklamaları Claude'a nasıl çevireceğini söyler (cm × 10, kg × 1000). Desi = dış ölçülere göre en × boy × yükseklik (cm) / bölen;
ücretlendirilen ağırlık = desi ile brüt kilogramdan büyük olanı. Bölen (varsayılan 3000) ve yuvarlama (`up_to_whole`: bir üst tam
sayıya, `up_to_half`: bir üst buçuğa, `none`: yuvarlamadan) her araçta ayarlanabilir. Pakt hiçbir gerçek kargo firmasının
tarifesini bilmez ve öyle bir iddiası yoktur.

| Araç | Ne yapar | Başlıca girdiler |
| --- | --- | --- |
| `calculate_desi` | Tek bir kolinin desisini, kilosunu ve ücretlendirilen ağırlığını bulur; hesabı adım adım da yazar. | dış ölçüler (mm), brüt ağırlık (g) |
| `pack_order` | Bir siparişi, ücretlendirilen ağırlığı en düşük olacak kutuya ya da kutulara yerleştirir. Her kutunun içinde ne olduğunu, desisini, kilosunu ve doluluk oranını verir; sığmayan ürünleri nedeniyle listeler. İstenirse her ürünün kutu içindeki konumunu (x/y/z) da verir. | `items`, `boxes` (verilmezse örnek kutular) |
| `compare_boxes` | Siparişi her kutu ölçüsüne ayrı ayrı yerleştirir, kutuları ucuzdan pahalıya sıralar ve en uygun kutuyla farkını gösterir. Farklı ölçüler birlikte kullanılırsa ne olacağını da ekler. | `items`, `boxes` |
| `recommend_box_set` | Sipariş geçmişine bakarak stokta tutulacak k farklı kutu ölçüsünü seçer. Her siparişin hangi kutuyla gönderileceğini, hiçbir kutuya sığmayan siparişleri ve şu an kullandığınız kutulara göre ne kadar kazandıracağını gösterir. | `boxCount`, `history` ya da `historyFile`; isteğe bağlı `candidateBoxes`, `currentBoxes` |

Kaynak (resource) `pakt://boxes/samples`: "örnek" diye etiketlenmiş 6 kutu ölçüsü. Gerçek bir üreticinin ürünü değildir; dış
ölçü, iç ölçüye her kenarda 5 mm karton kalınlığı eklenerek bulundu; boş kutu ağırlığı (dara) bilinmediği için 0 alındı.
`boxes` parametresiyle aynı biçimdedir, doğrudan araçlara verilebilir.

Hazır komut (prompt) `shipping_cost_analysis` ("Kargo maliyeti analizi"): sipariş geçmişini ve kaç farklı kutu istendiğini alır,
Claude'a analizi adım adım yaptırır.

Araçların hiçbiri bir şeyi değiştirmez (`readOnlyHint`), dışarıya bağlanmaz (`openWorldHint: false`) ve aynı girdiye her zaman
aynı cevabı verir. Sonuç hem yapılı veri (structured content, çıktı şemasıyla birlikte) hem de JSON metni olarak döner.

### Hatalar

Girdide bir yanlış varsa araç hata döner (`isError: true`). Mesaj, Claude'un aracı ikinci denemede doğru çağırabileceği
biçimdedir: bütün sorunlar bir arada, hangi alanda olduğu, girilen yanlış değer ve nasıl düzeltileceği. Örnek (stdio testinden
alınmış gerçek çıktı; hata mesajları İngilizcedir):

```
items[0].heightMm is -5 but must be a positive whole number of millimetres (cm × 10).
```

10 metreden uzun bir ölçü ya da 1 tondan ağır bir ağırlık gelirse mesaj "değer iki kez mi çevrildi?" diye sorar. Dış ölçüsü
verilmemiş bir kutunun desisi iç ölçüden hesaplanır ve sonuçta bu bir not olarak belirtilir.

## Sipariş geçmişi dosyası

Her satır bir sipariş kalemidir. Aynı `order_id`'yi taşıyan satırlar aynı siparişe aittir.

| Sütun | Zorunlu | Anlamı |
| --- | --- | --- |
| `order_id` | evet | sipariş numarası |
| `product` | evet | ürün adı ya da kodu |
| `length_mm`, `width_mm`, `height_mm` | evet | ürünün bir adedinin eni, boyu ve yüksekliği, mm |
| `weight_g` | evet | ürünün **bir** adedinin ağırlığı, g |
| `quantity` | hayır | adet, verilmezse 1 |
| `keep_upright` | hayır | `true` ise ürün dik durmalıdır ("bu taraf yukarı"); yalnız kendi ekseninde çevrilebilir |

CSV dosyasında sütunlar virgül, noktalı virgül ya da sekmeyle ayrılabilir (başlık satırına bakılarak anlaşılır), değerler çift
tırnak içine alınabilir, sütunların sırası önemli değildir. JSON'da aynı anahtarlarla bir satır listesi ya da
`{ "order_id": ..., "items": [ ... ] }` biçiminde bir sipariş listesi verilir. Hatalı satır, satır numarasıyla bildirilir.
`historyFile` dosyanın tam yolunu ister ve en çok 20 MB okur.

```csv
order_id;product;length_mm;width_mm;height_mm;weight_g;quantity
1001;Kupa;120;90;100;350;2
1001;Mum;80;80;100;200;1
1002;Kitap;240;170;30;500;1
```

## Planlayıcı nasıl çalışır

`Pakt.Planning.BoxSetPlanner` motoru yalnız `IPacker` arayüzü üzerinden kullanır, motorun koduna dokunmaz.

1. **Maliyet tablosu.** Her sipariş, aday kutuların her birine ayrı ayrı yerleştirilir (gerekirse aynı ölçüden birden fazla
   kutu kullanılabilir). Tablonun her hücresinde ya toplam ücretlendirilen ağırlık ya da "sığmaz" yazar.
2. **Değerlendirme.** Bir kutu seti seçildiğinde her sipariş bu setteki en ucuz kutuya gider. Setler önce hiçbir kutuya
   sığmayan sipariş sayısına, eşitse toplam ücretlendirilen ağırlığa göre karşılaştırılır.
3. **Seçim.** Önce açgözlü (greedy) bir başlangıç yapılır: k kez, sonucu en çok iyileştiren aday sete eklenir. Ardından yerel
   iyileştirme: setteki bir kutuyu setin dışındaki biriyle değiştirmek sonucu iyileştiriyorsa değiştirilir; iyileştirme
   kalmayana kadar sürer.
4. **Boşuna hesap yapılmaz.** Bir ürün, izin verilen hiçbir duruşta kutuya girmiyorsa (kenarlar büyükten küçüğe karşılaştırılır;
   dik durması gereken üründe yükseklik ve taban ayrı bakılır) ya da tek başına kutunun taşıyabileceğinden ağırsa, motor hiç
   çağrılmadan "sığmaz" denir. İçeriği aynı olan siparişler (ölçü, ağırlık, adet ve duruş aynı; sipariş numarası ve ürün adı fark
   etmez) bir kez hesaplanır. Motorun `Packer`'ı durum tutmadığı ve aynı anda birden çok iş parçacığından (thread) güvenle
   çağrılabildiği için sunucu siparişleri işlemci sayısı kadar paralel hesaplar. Sonuçlar sıralarına göre yazıldığından plan,
   paralel ya da sıralı hesaplanmasından etkilenmez.
5. **Kazanç.** Şu an kullandığınız kutular verilmişse onlar da aynı yöntemle hesaplanır. Karşılaştırmaya yalnız iki setle de
   gönderilebilen siparişler girer.

Aday kutu verilmezse adaylar siparişlerden çıkarılır (`CandidateGrid`). Her sipariş için kabaca sığacağı kutu tahmin edilir:
taban, siparişteki en uzun ve en geniş ürünü alacak kadar; yükseklik, en uzun ürünün boyu ile siparişin hacmi kutuyu %80
dolduracak yükseklikten büyük olanı (ürünlerin üst üste yatırıldığı yükseklikten fazla değil). Bu ölçüler 20 mm'lik adımlara
yukarı yuvarlanır. Aday sayısı çok fazlaysa hacme göre eşit aralıklarla seçilir; en küçük ve en büyük kutu her zaman kalır, ayrıca
bütün siparişleri alabilecek bir kutu eklenir. Dış ölçü varsayılan olarak her kenara 5 mm karton kalınlığı eklenerek bulunur;
gerçek karton kalınlığı biliniyorsa `wallMm` ile verilmelidir.

Aynı girdi her zaman aynı planı verir: adaylar sırayla denenir, eşitlikte önce gelen seçilir, motor da her seferinde aynı sonucu
üretir.

**Ölçüm** (gerçek motor, Release derlemesi, 4 çekirdekli bulut makinesi; `RealEngineTests`): 1000 rastgele sipariş, 30 üretilmiş
aday kutu, k = 4. 30 000 sipariş-kutu çiftinin 12 780'i motor çağrılmadan elendi, motor 17 220 kez çağrıldı. Sıralı hesap
616–670 ms, 4 thread ile 124–142 ms sürdü (üç ölçüm); iki durumda da plan aynı. Örnek konuşmadaki 120 siparişlik geçmişte
3 960 çiftten 1 144'ü motora gitti. Ayrıntılar: `docs/gunluk.md`.

## Sınırlar

- Bir siparişte en çok 500 adet ürün; bir siparişte en çok 20 kutu (motorun sınırları).
- Planlayıcı bir siparişte farklı kutu ölçülerini birlikte kullanmaz; her sipariş tek bir kutu ölçüsüne gider (gerekirse o
  ölçüden birkaç kutuya). `pack_order` ise farklı ölçüleri birlikte kullanabilir.
- Üretilen aday kutuların darası bilinmez, 0 alınır; karton kalınlığı bir varsayımdır.
- Sipariş geçmişi en çok 20 000 sipariş, aday kutu en çok 100, k en çok 20 olabilir.
- Kutunun satın alma fiyatı (`UnitCost`) ve stok sınırları planlamaya girmez; tek ölçüt ücretlendirilen ağırlıktır.
- Desi bölenini ve yuvarlamayı kullanıcı belirler; Pakt'ın hesabı bir kargo firmasının tarifesi yerine geçmez.

## Örnek konuşma

Aşağıdaki çağrılar `pakt-mcp` sunucusuna stdio üzerinden (standart girdi/çıktı) gerçekten gönderildi; çıktılar sunucunun
döndürdüğü JSON metnidir. Yer kazanmak için kısaltılan kısımlar `…` ya da parantez içinde belirtildi. Sorular ve kutular örnek
olarak yazıldı: K1, K2, K3'ün ölçüleri ve daraları (180, 300, 450 g) gerçek değildir; sipariş geçmişi
`tests/Pakt.Mcp.Tests/Data/ornek-siparisler.csv` dosyasındaki uydurma örnek veridir (120 sipariş). Claude'un bu rakamlarla
yazdığı cevap kullanılan modele göre değiştiği için buraya alınmadı.

### "40 × 30 × 25 cm, 2,5 kg'lık koli kaç desi tutar?"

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

### "İki kupa (12 × 9 × 10 cm, 350 g), bir mum (8 × 8 × 10 cm, 200 g) ve bir kitap (24 × 17 × 3 cm, 500 g) var. Hangi kutuya koyayım?"

Satıcının kutuları (iç ölçüler, en × boy × yükseklik): K1 25 × 20 × 15 cm, K2 35 × 25 × 20 cm, K3 45 × 35 × 30 cm; dış ölçüler
her kenarda 1 cm büyük.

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

Elle kontrol: K1'in dış ölçüsü 26 × 21 × 16 cm = 8736 cm³ / 3000 = 2,91 → 3 desi; brüt ağırlık 2 × 350 + 200 + 500 + 180 (dara)
= 1580 g → 2 kg. Ücretlendirilen ağırlık 3.

### "Daha büyük bir kutuya koysam ne kadar fark eder?"

`compare_boxes` (satırlardaki bazı alanlar çıkarıldı)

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

### "Bu 120 siparişe göre hangi 3 kutu ölçüsünü stokta tutmalıyım? Şu an K1, K2 ve K3'ü kullanıyorum."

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
    "totalChargeableWeight": 786,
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
        "chargeableWeight": 256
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
    "totalChargeableWeight": 1267,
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
        "chargeableWeight": 154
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
    "currentChargeableWeight": 1267,
    "recommendedChargeableWeight": 786,
    "saved": 481,
    "savedPercent": 38.0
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

Not: üretilen aday kutuların darası bilinmediği için 0 alındı; satıcının kutularında dara 180–450 g. Bu, karşılaştırmayı
adayların lehine biraz kaydırabilir (dara yalnız kilo tarafını etkiler). Gerçek kullanımda aday kutular darasıyla birlikte
`candidateBoxes` olarak verilmelidir.

### Claude kilogramı grama çevirmeyi unutursa

`pack_order`, `weightG: 0.35` ile çağrılırsa:

```json
{"items": [{"name": "Kupa", "lengthMm": 12, "widthMm": 9, "heightMm": 10, "weightG": 0.35}]}
```

```
The arguments of pack_order could not be read: The JSON value could not be converted to a whole number. Path: $[0].weightG. Sizes are whole millimetres and weights whole grams, without decimals (cm × 10 → mm, kg × 1000 → g); rounding is up_to_whole, up_to_half or none.
```
