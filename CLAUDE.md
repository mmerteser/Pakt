# CLAUDE.md — Pakt

Pakt, bir siparişteki ürünleri satıcının elindeki kutulara yerleştirip **en düşük ücretlendirilen ağırlığı (desi ya da kg,
hangisi büyükse)** veren seçeneği bulur ve yerleşimi 3D gösterir. Aynı motor Claude'a bir MCP sunucusu olarak da açılır
(**Pakt MCP**). Mert Eser'in portfolyosundaki (merteser.online) "lab" işlerinden biridir. Amacı CV'deki iddiaları
(C#/.NET, Angular, yapay zekâyla üretim, MCP) herkesin okuyabileceği kodla kanıtlamaktır. Kod kalitesi bu yüzden ürünün kendisidir.

## İki oturum, tek repo

Bu repoda aynı anda iki Claude oturumu çalışır. Her biri yalnız kendi yerlerine yazar:

| Oturum | Dal | Sahip olduğu yerler |
| --- | --- | --- |
| Pakt | `pakt-web` | `src/Pakt.Engine/`, `src/Pakt.Engine.Wasm/`, `web/`, `tests/Pakt.Engine.Tests/`, `README.md`, `.github/workflows/ci.yml` |
| Pakt MCP | `pakt-mcp` | `src/Pakt.Mcp/`, `src/Pakt.Planning/`, `tests/Pakt.Mcp.Tests/`, `tests/Pakt.Planning.Tests/`, `docs/mcp.md`, `.github/workflows/mcp.yml` |

- Ortak dosyalar (`Pakt.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `CLAUDE.md`, `docs/gunluk.md`): yalnız
  kendi satırını ekle, başkasının satırını değiştirme. Çakışmada iki tarafı da koru.
- **Motor sözleşmesi** `src/Pakt.Engine/Contracts.cs` ve `docs/sozlesme.md`'dedir. Pakt oturumu onu **genişletebilir**
  (yeni tip, varsayılan değerli yeni parametre). Var olanı bozan değişiklik orkestratörün onayıyla olur. Pakt MCP oturumu
  motoru değiştirmez; motordan bir şey isterse orkestratöre yazar.
- Orkestratör, Mert'in ana oturumudur: `session_01CjpbZQyZZEnitAZj5JwetK`. Sorular, engeller ve "PR hazır" haberleri
  oraya `send_message` ile gider. Mert'e doğrudan soru sorulmaz; orkestratör iletir.

## Git

- Kendi dalında çalış, küçük ve anlamlı commit'ler at, sık push et.
- main'e yalnız PR ile girilir. PR açmadan önce `git fetch origin main && git rebase origin/main`, sonra testler yeşil olmalı.
- PR'ı orkestratör birleştirir. Squash yok: commit geçmişi "nasıl yapıldı" hikâyesinin kanıtıdır.
- GitHub Actions yalnız PR'da ve main'de koşsun (gizli repoda dakikalar Mert'in kotasından gider).

## Dil

- Arayüz metinleri **Türkçe**; metinler tek bir yerde durur ki İngilizce sonra eklenebilsin.
  Türkçe karakterler (ç, ğ, ı, İ, ö, ş, ü) her yerde doğru görünmeli. `text-transform: uppercase` kullanma.
- Kod, yorum, commit mesajı ve hata metinleri **İngilizce**.
- `README.md` Türkçe, en üstte üç dört cümlelik İngilizce özet.

## Uydurma ve gizlilik

- Gerçek kargo firması adı, tarifesi ya da desi kuralı yazılmaz; kaynağı olmayan kural uydurulmaz. Desi böleni ve
  yuvarlama kullanıcı ayarıdır; varsayılan "Standart: 3000, tam sayıya yukarı".
- Hazır kutu ölçüleri "örnek" diye etiketlenir; kutu üreticisi adı yok.
- Kargover, Kargover'in pilot firması, Trendex ve diğer işveren ya da müşteri adları kodda, metinde, örnek veride hiçbir yerde
  geçmez. Pakt, Kargover'den bağımsızdır.
- Ölçülmemiş rakam yok: README ve günlükteki her sayı (test sayısı, paket boyutu, süre) ölçülerek yazılır.

## Kişisel veri ve dış istek

Çerez, izleme kodu, analitik, üçüncü taraf script ve dış font isteği yok. Yazı tipleri pakete gömülür (Fontsource ya da
dosya). Kullanıcının girdiği her şey tarayıcıda kalır; paylaşım bağlantısı durumu URL'ye yazar.

## Tasarım (portfolyo ile aynı dil)

| | Koyu tema | Açık tema |
| --- | --- | --- |
| Zemin | `#0B0F0E` | `#F8FAF9` |
| Başlık ve vurgulu metin | `#E7EEEA` | `#0E1412` |
| Gövde metni | `#9AA8A1` | `#4D5752` |
| Mono etiketler | `#7D8B84` | `#66716C` |
| Vurgu (tek renk) | `#6FD6AE` nane | `#0C6B53` koyu yeşil |
| Çizgi | `#1E2825` | `#DCE3E0` |

- Inter (başlıklar kalın, sıkı harf aralığı; gövde 16 px), JetBrains Mono (etiketler, ölçüler, rakamlar). Serif yok.
- Koyu tema önce; ilk açılışta sistem tercihi, seçim `localStorage`'da; açılışta tema yanıp sönmez.
- Cam yüzeyler ölçülü kullanılır; `backdrop-filter` yoksa ya da `prefers-reduced-transparency` istenirse düz zemin.
  `prefers-reduced-motion`'da animasyon yok.
- WCAG AA kontrast iki temada da, görünür odak çerçevesi, klavyeyle tam kullanım, tek `h1`.
- Stok fotoğraf, yapay zekâyla üretilmiş görsel, sahte ekran görüntüsü yok.

## Kalite

- `TreatWarningsAsErrors` açık. Motor deterministiktir: aynı girdi her zaman aynı çıktı.
- xUnit. Motor için özellik tabanlı kontroller şart: hiçbir birim çakışmaz, kutunun içinden taşmaz, ağırlık sınırını aşmaz,
  her birim ya yerleşir ya da `Unplaced`'te gerekçesiyle görünür.
- Web için Playwright E2E; CI'da koşar. CI yeşil olmadan PR açılmaz.
- Bitti demeden önce tarayıcıda masaüstü ve telefon boyutunda, açık ve koyu temada bak.

## Ortam notları

- .NET 10 SDK ve `wasm-tools` iş yükü kurulu (ortam ayarı kurar). Kurulu değilse: `apt-get install -y dotnet-sdk-10.0`,
  `dotnet workload install wasm-tools`.
- `dotnet new wasmbrowser` şablonu kurulamıyor (şablon arama sunucusu ağda kapalı). WebAssembly projesini elle yaz:
  `<Project Sdk="Microsoft.NET.Sdk.WebAssembly">`, `OutputType Exe`, `AllowUnsafeBlocks true`, `[JSExport]`.
  Bu yolla `dotnet publish` çalışıyor; boş bir proje Brotli ile yaklaşık 2 MB.
- NuGet (api.nuget.org) ve npm erişilebilir. `builds.dotnet.microsoft.com` ve `azuresearch-*.nuget.org` kapalı.
- Paket sürümleri merkezi: `Directory.Packages.props`. Yeni paket eklerken sürümü oraya yaz.

## Yayın

Pakt'ın web tarafı statik dosyadır ve bir alt yolda da (`/lab/pakt/` gibi) çalışabilmelidir: base href derleme ayarıdır.
Sunucuya, alan adına ya da NuGet'e yayın Mert'in kararıdır; bu oturumlar yalnız yayına hazır çıktıyı ve belgesini üretir.

## Geliştirme günlüğü

`docs/gunluk.md`: her kilometre taşında tarih, ne yapıldı, ölçülen rakamlar (test sayısı, paket boyutu, çalışma süresi) ve
yapay zekânın nerede hızlandırdığı, nerede düzeltme gerektiği. README'deki "Nasıl yapıldı" bölümü buradan çıkar.
