# Pakt.Mcp

**English summary.** An MCP server that packs an order's items into the seller's boxes and finds the option with the lowest
chargeable weight (desi or kg, whichever is larger). It also compares box sizes for one order and, from an order history,
recommends the k box sizes to keep in stock with the saving against the current set. Sizes are integer millimetres, weights
integer grams; the desi divisor and rounding are settings, not any real carrier's tariff. Runs locally over stdio on .NET 10. MIT licensed.

---

Pakt MCP, bir siparişteki ürünleri satıcının kutularına yerleştirir ve **ücretlendirilen ağırlığı** (desi ile kilodan büyük olanı)
en düşük olan seçeneği bulur. Claude'a dört araç (tool), bir kaynak (resource) ve bir hazır komut (prompt) sunar.

## Kurulum

Claude Code:

```bash
claude mcp add pakt -- dnx Pakt.Mcp --yes
```

Claude Desktop (`claude_desktop_config.json`):

```json
{
  "mcpServers": {
    "pakt": { "command": "dnx", "args": ["Pakt.Mcp", "--yes"] }
  }
}
```

.NET aracı (dotnet tool) olarak da kurulabilir: `dotnet tool install -g Pakt.Mcp`, komut adı `pakt-mcp`. Bilgisayarda
.NET 10 SDK kurulu olmalıdır (`dnx` ve `dotnet tool` onunla gelir).

## Araçlar

| Araç | Ne yapar |
| --- | --- |
| `calculate_desi` | Tek bir koli için desi, kilo ve ücretlendirilen ağırlık; hesabı adım adım yazar. |
| `pack_order` | Bir sipariş için en ucuz kutu ya da kutular, her kutunun içeriği ve doluluk oranı; istenirse ürünlerin kutu içindeki konumları. |
| `compare_boxes` | Siparişi her kutu ölçüsüne ayrı ayrı yerleştirir; kutuları sıralar ve en uygun kutuyla farkı gösterir. |
| `recommend_box_set` | Sipariş geçmişine (CSV ya da JSON) bakarak stokta tutulacak k farklı kutu ölçüsünü seçer; siparişlerin hangi kutuyla gideceğini ve şu an kullanılan kutulara göre kazancı gösterir. |

- Kaynak `pakt://boxes/samples`: "örnek" diye etiketlenmiş kutu ölçüleri; gerçek bir üreticinin ürünü değildir.
- Hazır komut `shipping_cost_analysis`: kargo maliyeti analizi.

Ölçüler mm, ağırlıklar g. Desi böleni (varsayılan 3000) ve yuvarlama her araçta ayarlanabilir. Sunucu internete bağlanmaz,
veri saklamaz; kayıtlarını (log) stderr'e yazar.

Ayrıntılar, sınırlar ve gerçek çıktılarla bir örnek konuşma: depodaki `docs/mcp.md`.

Lisans: MIT.
