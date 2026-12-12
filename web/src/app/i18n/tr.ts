// Every interface text in one place, so another language can be added beside it.
// Turkish characters are written as they are; nothing is upper-cased by CSS.

export const tr = {
  lang: 'tr',
  title: 'Pakt',
  tagline: 'Siparişi elindeki kolilere yerleştirir, ücretlendirilen ağırlığı en düşük seçeneği bulur.',
  intro:
    'Kargo firması kolinin desisine ve kilosuna bakar, hangisi büyükse ücreti ondan alır. Pakt elindeki her koli çeşidini, gerekirse birkaç koliyi birlikte dener; en düşüğünü önerir ve ürünlerin koliye nasıl dizileceğini gösterir.',
  privacy: 'Girdiğin bilgiler hiçbir yere gönderilmez, bu tarayıcıda kalır. Paylaştığın bağlantı siparişi de içinde taşır.',

  theme: { toDark: 'Koyu temaya geç', toLight: 'Açık temaya geç' },
  skip: 'Siparişe geç',

  engine: {
    loading: 'Hesaplama hazırlanıyor…',
    failed: 'Hesaplama başlatılamadı. Sayfayı yenileyip tekrar dene.',
    packing: 'Hesaplanıyor…',
    took: (ms: string) => `${ms} ms'de hesaplandı`,
  },

  items: {
    heading: 'Sipariş',
    hint: 'Ölçüleri santimetre, ağırlığı kilogram olarak yaz.',
    name: 'Ürün',
    weight: 'Ağırlık',
    quantity: 'Adet',
    upright: 'Bu taraf yukarı',
    uprightHint: 'Yan yatırılamaz, yalnız dik durur',
    add: 'Ürün ekle',
    remove: (name: string) => `${name || 'Ürün'} satırını sil`,
    newName: 'Yeni ürün',
    empty: 'Siparişte ürün yok. Ürün ekle ya da Excel’den yapıştır.',
    paste: 'Excel’den yapıştır',
  },

  csv: {
    heading: 'Excel’den yapıştır',
    help:
      'Her satıra bir ürün yaz: ad, en, boy, yükseklik (cm), ağırlık (kg), adet, bu taraf yukarı (evet/hayır). Excel ya da Google E-Tablolar’dan kopyaladığın satırları olduğu gibi yapıştırabilirsin.',
    label: 'Ürünler',
    placeholder: 'Seramik kupa;12;9;10;0,35;4;hayır\nZeytinyağı şişesi;7;7;24;0,75;2;evet',
    replace: 'Siparişin yerine koy',
    append: 'Siparişe ekle',
    cancel: 'Vazgeç',
    read: (n: number) => `${n} ürün eklenecek.`,
    skipped: (lines: string) => `Şu satırlar okunamadı: ${lines}.`,
    nothing: 'Okunabilen satır yok.',
  },

  boxes: {
    heading: 'Koliler',
    hint: 'Ürünler kolinin iç ölçüsüne yerleştirilir, desi dış ölçüden hesaplanır. Azami ağırlığa dara dahildir.',
    name: 'Koli',
    sample: 'örnek',
    inner: 'İç ölçü',
    outer: 'Dış ölçü',
    tare: 'Dara',
    max: 'Azami ağırlık',
    noLimit: 'sınır yok',
    usual: 'Genelde bunu kullanırım',
    add: 'Koli ekle',
    remove: (name: string) => `${name || 'Koli'} kolisini sil`,
    newName: 'Yeni koli',
    restore: 'Örnek kolileri geri getir',
    empty: 'Koli yok. Koli ekle ya da örnek kolileri geri getir.',
    // Labels only: the first field is the engine's length, the second its width. Order does not change desi.
    dims: ['E', 'B', 'Y'] as const,
    dimNames: ['en', 'boy', 'yükseklik'] as const,
  },

  rule: {
    heading: 'Desi hesabı',
    hint: 'Bölen ve yuvarlama kargo firmasına göre değişir; anlaşmandaki değerleri yaz.',
    divisor: 'Desi böleni',
    rounding: 'Yuvarlama',
    roundings: {
      upToWhole: 'Yukarı, tam sayıya',
      upToHalf: 'Yukarı, buçuğa',
      none: 'Yuvarlama yok',
    },
    multiple: 'Gerekirse birden fazla koli kullan',
    maxBoxes: 'En fazla koli',
  },

  problems: {
    size: 'Ölçüler sıfırdan büyük olmalı.',
    weight: 'Ağırlık eksi olamaz.',
    quantity: 'Adet tam sayı olmalı.',
    outerSmaller: 'Dış ölçü iç ölçüden küçük olamaz.',
    limit: 'Azami ağırlık darayı geçmeli.',
  },

  result: {
    heading: 'Öneri',
    noItems: 'Hesaplanacak ürün yok.',
    noBoxes: 'Hesaplama için en az bir koli gerekiyor.',
    chargeable: 'Ücretlendirilen ağırlık',
    chargeableHint: 'Her kolide desi ile kilodan büyük olanı',
    desi: 'Desi',
    kg: 'Brüt kg',
    fill: 'Doluluk oranı',
    unit: 'desi/kg',
    savings: (usual: string, before: string, after: string, diff: string, percent: string) =>
      `Genelde kullandığın ${usual} koliyle ücretlendirilen ağırlık ${before} desi/kg olurdu; öneriyle ${after} desi/kg, yani ${diff} desi/kg (%${percent}) daha düşük.`,
    savingsLargest: (largest: string, before: string, after: string, diff: string, percent: string) =>
      `Hepsini en büyük koliye (${largest}) koysan ${before} desi/kg olurdu; öneriyle ${after} desi/kg, yani ${diff} desi/kg (%${percent}) daha düşük.`,
    same: (usual: string) => `Genelde kullandığın ${usual} koli bu sipariş için de en iyi seçenek.`,
    sameLargest: 'En büyük koli bu sipariş için de en iyi seçenek.',
    usualDoesNotFit: (usual: string) =>
      `Bu siparişin tamamı ${usual} koliye (koli sınırı içinde) sığmıyor; öneride hepsi yerleşiyor.`,
    unplacedHeading: 'Sığmayan ürünler',
    unplacedUnit: (name: string, unit: number) => `${name} (${unit}. adet)`,
    copy: 'Bağlantıyı kopyala',
    copied: 'Bağlantı kopyalandı.',
    copyFailed: 'Kopyalanamadı; adres çubuğundaki bağlantıyı kopyalayıp paylaşabilirsin.',
  },

  reasons: {
    'Does not fit in any box.': 'Hiçbir koliye sığmıyor.',
    'Does not fit in any box while kept upright.': 'Dik konduğunda hiçbir koliye sığmıyor.',
    'Too heavy for every box it fits in.': 'Sığdığı her kolinin azami ağırlığını aşıyor.',
    'No boxes were given.': 'Hiç koli girilmemiş.',
    'Does not fit in the same box as the rest, and multiple boxes are turned off.':
      'Diğer ürünlerle aynı koliye sığmıyor; birden fazla koli kullanımı kapalı.',
  } as Record<string, string>,
  reasonBoxLimit: (n: string) => `En fazla ${n} koli sınırına ulaşıldı, yer kalmadı.`,

  scene: {
    heading: 'Yerleşim',
    label: (box: string) => `${box} kolisinin üç boyutlu görünümü`,
    hint: 'Döndürmek için sürükle; yakınlaştırmak için fare tekerleğini ya da iki parmağını kullan. Klavyede ok tuşları ve + / −.',
    boxTab: (n: number, name: string) => `${n}. koli · ${name}`,
    play: 'Adım adım göster',
    pause: 'Durdur',
    restart: 'Başa dön',
    step: 'Adım',
    stepOf: (step: number, total: number) => `${step} / ${total}`,
    stepNow: (name: string, unit: number) => `Son yerleştirilen: ${name} (${unit}. adet)`,
    stepEmpty: 'Koli boş.',
    legend: 'Ürünler',
    loading: 'Üç boyutlu görünüm yükleniyor…',
    placements: 'Yerleştirme sırası',
    position: (x: string, y: string, z: string) => `konum: ${x}, ${y}, ${z} cm`,
  },

  alternatives: {
    heading: 'Diğer seçenekler',
    hint: 'Siparişin tamamı yalnız tek bir koli çeşidiyle gönderilseydi.',
    box: 'Koli çeşidi',
    count: 'Koli sayısı',
    total: 'Ücretlendirilen',
    difference: 'Öneriden farkı',
    unplaced: 'Sığmayan',
    recommended: 'öneri',
    usual: 'genelde kullandığın',
    none: '–',
  },

  footer: {
    lab: 'Mert Eser · lab',
    note: 'Pakt hiçbir kargo firmasının tarifesine dayanmaz; desi bölenini ve yuvarlamayı sen belirlersin. Hazır koli ölçüleri örnektir.',
  },
};

export type Texts = typeof tr;
