# Pakt.Mcp

**English summary.** An MCP server that packs an order's items into the seller's boxes and finds the option with the lowest
chargeable weight (desi or kg, whichever is larger). It also compares box sizes for one order and, from an order history,
recommends the k box sizes to keep in stock with the saving against the current set. Sizes are integer millimetres, weights
integer grams; the desi divisor and rounding are settings, not any real carrier's tariff. Runs locally over stdio on .NET 10.

---

Pakt MCP, bir siparişteki ürünleri satıcının kutularına yerleştirip **en düşük ücretlendirilen ağırlığı** (desi ya da kg,
hangisi büyükse) veren seçeneği bulur. Claude'a dört araç, bir kaynak ve bir istem açar.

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

.NET aracı olarak da kurulur: `dotnet tool install --global Pakt.Mcp`, komut `pakt-mcp`. .NET 10 çalışma zamanı gerekir.

## Araçlar

| Araç | Ne yapar |
| --- | --- |
| `calculate_desi` | Tek koli: desi, kg, ücretlendirilen ağırlık ve hesabın yazılışı. |
| `pack_order` | Bir sipariş için en ucuz kutu ya da kutular, içerik, doluluk; istenirse birimlerin konumları. |
| `compare_boxes` | Her kutu boyu ayrı ayrı; sıralama ve en iyisine göre fark. |
| `recommend_box_set` | Sipariş geçmişinden (CSV ya da JSON) stoklanacak k kutu boyu, siparişlerin dağılımı, mevcut düzene göre tasarruf. |

- Kaynak `pakt://boxes/samples`: "örnek" etiketli kutu ölçüleri; gerçek bir üreticinin ürünü değildir.
- İstem `shipping_cost_analysis`: kargo maliyeti analizi.

Ölçüler mm, ağırlıklar g. Desi böleni (varsayılan 3000) ve yuvarlama her araçta parametredir. Sunucu ağa çıkmaz, veri
saklamaz; loglar stderr'e gider.

Ayrıntı, sınırlar ve gerçek çıktılı örnek konuşma: depodaki `docs/mcp.md`.
