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
  yüksek doluluk kazanır.
- Deterministiktir: aynı istek her zaman aynı sonucu verir (rastgelelik gerekiyorsa sabit tohumla).
- Her birim (`Quantity` kadar) ya bir `Placement` olarak bir kutuda ya da `Unplaced`'te gerekçesiyle görünür.
- `Placement` koordinatları kutunun iç köşesinden milimetredir; `Size` döndürülmüş ölçüdür. 3D çizim doğrudan bunu kullanır.

## Değişiklik

- Genişletmek serbest: yeni tip, varsayılan değerli yeni parametre, yeni yardımcı.
- Var olanı bozan değişiklik (alan silmek, anlamını değiştirmek) orkestratörün onayıyla.
- Pakt MCP oturumu motoru değiştirmez; ihtiyacını orkestratöre yazar.
