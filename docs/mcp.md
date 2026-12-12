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
4. **Tasarruf**, mevcut kutu düzeni verilmişse aynı yöntemle hesaplanır ve yalnız iki kümenin de gönderebildiği siparişler
   üzerinden karşılaştırılır.

Adaylar verilmezse siparişlerden üretilir (`CandidateGrid`): her siparişin zarfı (en uzun ve en geniş birim tabanı; yükseklik
en uzun birimle, hacmin %80 doluluk verdiği yükseklik arasında büyük olanı, düz istifi geçmeden) ızgaraya (varsayılan 20 mm)
yukarı yuvarlanır. Çok fazlaysa hacme göre eşit aralıklı seçilir, en küçük ve en büyük korunur, hepsini kapsayan bir kutu
eklenir. Dış ölçü varsayılan 5 mm duvarla hesaplanır; gerçek karton kalınlığı biliniyorsa `wallMm` ile verilmelidir.

Aynı girdi her zaman aynı planı verir: adaylar sırayla denenir, eşitlikte önceki kalır, motor deterministiktir.

**Ölçüm**: 1000 sipariş ve 30 aday kutu, k = 4: 30 000 paketleme çağrısı, gerçek motorla 353–382 ms (ilk koşu JIT dahil 922 ms),
4 çekirdekli bulut makinesinde, Release. Ayrıntı: `docs/gunluk.md`.

## Sınırlar

- Bir sipariş en çok 500 birim; bir paketlemede en çok 20 kutu (motorun sınırları).
- Planlayıcı bir siparişin içinde kutu boylarını karıştırmaz; her sipariş tek bir boya (gerekirse o boydan birkaç kutuya) gider.
  `pack_order` ise karıştırabilir.
- Üretilen adaylarda dara bilinmez, 0 sayılır; duvar kalınlığı bir varsayımdır.
- Geçmiş en çok 20 000 sipariş, aday en çok 100 kutu, k en çok 20.
- Kutu maliyeti (`UnitCost`) ve stok sınırları planlamaya girmez; ölçüt yalnız ücretlendirilen ağırlıktır.
- Desi kuralı kullanıcı ayarıdır; gerçek bir kargo tarifesi yerine geçmez.

## Örnek konuşma

<!-- Motor main'e girince gerçekten çalıştırılmış çağrılarla doldurulacak. -->
