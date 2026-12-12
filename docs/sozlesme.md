# Motor sözleşmesi

Kaynak: `src/Pakt.Engine/Contracts.cs` ve `src/Pakt.Engine/Desi.cs`. Bu belge kararların gerekçesidir.

## Birimler

Uzunluklar milimetre, ağırlıklar gram, hepsi tam sayı. Geometri böylece kesin kalır; ondalık yalnız desi ve kg'da çıkar.

## Desi

- Desi = U(cm) × G(cm) × Y(cm) / bölen. Bölen ve yuvarlama `CarrierRule`'dadır. Varsayılan: 3000, tam sayıya yukarı.
- Desi kutunun **dış** ölçüsünden, yerleşim **iç** ölçüsünden hesaplanır.
- Ücretlendirilen ağırlık = max(desi, brüt kg). Brüt ağırlık = ürünler + kutunun darası.
- Pakt hiçbir gerçek kargo firmasının kuralını iddia etmez; bölen ve yuvarlama kullanıcı ayarıdır.

## Paketleme

- `IPacker.Pack` toplam ücretlendirilen ağırlığı en aza indiren yerleşimi döndürür. Eşitlikte daha az kutu, sonra daha
  yüksek doluluk kazanır. Her şeyden önce gelen ölçüt yerleştirilemeyen birim sayısıdır: boş sonuç (0 desi) birimleri
  dışarıda bırakarak "kazanamaz".
- Deterministiktir: aynı istek her zaman aynı sonucu verir (rastgelelik gerekiyorsa sabit tohumla).
- Her birim (`Quantity` kadar) ya bir `Placement` olarak bir kutuda ya da `Unplaced`'te gerekçesiyle görünür.
- `Placement` koordinatları kutunun iç köşesinden milimetredir; `Size` döndürülmüş ölçüdür. 3D çizim doğrudan bunu kullanır.
  `Unit` 1'den başlar (sipariş satırındaki kaçıncı adet). Bir kutudaki `Placements` sırası yerleştirme sırasıdır; adım adım
  oynatma bu sırayı kullanır.
- `BoxType.MaxWeightGrams` kolinin **brüt** sınırıdır (içerik + dara). Verilmemişse sınır yoktur.
- `PackResult.Alternatives`: istekteki her kutu tipi için (istekteki sırayla) siparişin yalnız o tiple paketlenmiş hâli.
  "Genelde kullandığım kutu" ve "en büyük kutu" karşılaştırması buradan yapılır. Öneri, karma aramanın ve bu
  alternatiflerin en iyisidir; yani hiçbir tek kutu tipinden kötü olamaz. Alternatiflerin kendi alternatifi yoktur.
- `Unplaced` gerekçeleri İngilizce ve sabittir (arayüz çevirir):
  `Does not fit in any box.`, `Does not fit in any box while kept upright.`, `Too heavy for every box it fits in.`,
  `No boxes were given.`, `No room left within the limit of N boxes.`,
  `Does not fit in the same box as the rest, and multiple boxes are turned off.`

## Sezgisel

- Tek kutu: extreme-point yerleştirme (Crainic, Perboli ve Tadei, 2008). Birimler büyükten küçüğe denenir; her birim
  serbest noktalar ve izin verilen yönelimler arasından **üst yüzü en alçakta kalan** yere konur (eşitlikte en alçak,
  en arka, en soldaki nokta; sonra en alçak yönelim).
- Havada duran birim yok: yerde olmayan bir birimin tabanının en az %60'ı hemen altındaki birimlerin üstüne basar.
- Çoklu kutu: ışın araması (genişlik 4). Her adımda sıradaki kutu olarak her tip denenir, en iyi birkaç kısmi çözüm
  "şimdiye kadarki maliyet + kalan birimler için alt sınır" ile seçilir.
- Rastgelelik yok; her eşitlik açıkça bozulur.

## Sınırlar ve hatalar

- Bir istekte en çok 500 birim (adetlerin toplamı), `MaxBoxes` 1–20.
- Bozuk istek (`RequestValidator`) `ArgumentException` fırlatır; ileti İngilizce ve olduğu gibi gösterilebilir:
  tekrarlanan kimlik, sıfır ya da negatif ölçü, negatif ağırlık ya da adet, dış ölçüsü iç ölçüsünden küçük kutu,
  darasından küçük ağırlık sınırı, pozitif olmayan bölen.

## Değişiklik

- Genişletmek serbest: yeni tip, varsayılan değerli yeni parametre, yeni yardımcı.
- Var olanı bozan değişiklik (alan silmek, anlamını değiştirmek) orkestratörün onayıyla.
- Pakt MCP oturumu motoru değiştirmez; ihtiyacını orkestratöre yazar.
