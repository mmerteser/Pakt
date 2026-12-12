namespace Pakt.Mcp;

/// <summary>
/// Every Turkish, user-facing string of the server in one place, so an English set can be added later.
/// Tool and parameter descriptions are written for the model and stay in English.
/// </summary>
internal static class Texts
{
    public const string SampleBoxesTitle = "Örnek kutu ölçüleri";

    public const string SampleBoxesNote =
        "Bunlar örnek ölçülerdir; gerçek bir üreticinin ürünü değildir. Dış ölçü, iç ölçüye her yönde 5 mm duvar eklenerek " +
        "varsayıldı; dara bilinmediği için 0. Kendi kutularınızın ölçüsünü verirseniz Pakt onları kullanır.";

    public static string SampleBoxName(string size) => $"Örnek {size}";

    public const string AnalysisPromptTitle = "Kargo maliyeti analizi";

    public static string AnalysisPrompt(string? history, int boxCount, int divisor) =>
        $"""
        Kargo maliyetimi Pakt ile analiz etmeni istiyorum.

        1. Sipariş geçmişim: {(string.IsNullOrWhiteSpace(history) ? "(henüz vermedim; önce bana sor)" : history)}
        2. recommend_box_set aracıyla stoklamam gereken {boxCount} kutu boyunu bul (desi böleni {divisor}).
           Elimdeki kutuları söylediysem onları currentBoxes olarak ver ve tasarrufu göster.
        3. Sonucu bir tabloyla özetle: önerilen kutular (iç ölçü, mm), her birine giden sipariş sayısı,
           toplam ücretlendirilen ağırlık ve mevcut düzene göre fark.
        4. Hiçbir kutuya sığmayan siparişleri ayrıca listele.
        5. Rakamları yalnız araçların çıktısından al; bir şeyi tahmin ettiysen tahmin olduğunu söyle.
        """;
}
