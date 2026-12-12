// Every interface text in one place, so another language can be added beside it.
// Turkish characters are written as they are; nothing is upper-cased by CSS.

export const tr = {
  lang: 'tr',
  title: 'Pakt',
  tagline: 'Siparişi elindeki kutulara yerleştirir, en az ücretlendirilen ağırlığı bulur.',
  intro:
    'Kargo, kolinin desisini ve kilosunu karşılaştırır, büyük olanı ücretlendirir. Pakt her kutu çeşidini ve gerekirse birden fazla kutuyu dener; en düşüğü önerir ve yerleşimi gösterir.',
  privacy: 'Girdiğin her şey bu tarayıcıda kalır. Paylaşım bağlantısı siparişi adresin içine yazar.',

  theme: { toDark: 'Koyu temaya geç', toLight: 'Açık temaya geç' },

  engine: {
    loading: 'Hesap motoru yükleniyor…',
    failed: 'Hesap motoru yüklenemedi. Sayfayı yenilemeyi dene.',
    packing: 'Hesaplanıyor…',
    took: (ms: string) => `${ms} ms'de hesaplandı`,
  },

  items: {
    heading: 'Sipariş',
    hint: 'Ölçüler santimetre, ağırlık kilogram.',
    name: 'Ürün',
    length: 'Uzunluk',
    width: 'Genişlik',
    height: 'Yükseklik',
    weight: 'Ağırlık',
    quantity: 'Adet',
    upright: 'Bu taraf yukarı',
    uprightHint: 'Yalnız dik durabilir',
    add: 'Ürün ekle',
    remove: (name: string) => `${name || 'Ürün'} satırını sil`,
    newName: 'Yeni ürün',
    empty: 'Siparişte ürün yok. Bir ürün ekle ya da tablodan yapıştır.',
    paste: 'Tablodan yapıştır',
  },

  csv: {
    heading: 'Tablodan yapıştır',
    help:
      'Her satıra bir ürün: ad, uzunluk, genişlik, yükseklik (cm), ağırlık (kg), adet, bu taraf yukarı (evet/hayır). Excel ya da Sheets’ten kopyalanmış satırlar da olur.',
    label: 'Ürün satırları',
    placeholder: 'Seramik kupa;12;9;10;0,35;4;hayır\nZeytinyağı şişesi;7;7;24;0,75;2;evet',
    replace: 'Siparişi bunlarla değiştir',
    append: 'Siparişe ekle',
    cancel: 'Vazgeç',
    read: (n: number) => `${n} ürün okunacak.`,
    skipped: (lines: string) => `Okunamayan satırlar: ${lines}.`,
    nothing: 'Okunabilen satır yok.',
  },

  boxes: {
    heading: 'Kutular',
    hint: 'İç ölçüye yerleştirilir, desi dış ölçüden hesaplanır. Azami ağırlık dara dahil.',
    name: 'Kutu',
    sample: 'örnek',
    inner: 'İç ölçü',
    outer: 'Dış ölçü',
    tare: 'Dara',
    max: 'Azami',
    noLimit: 'sınırsız',
    usual: 'Genelde bunu kullanırım',
    add: 'Kutu ekle',
    remove: (name: string) => `${name || 'Kutu'} kutusunu sil`,
    newName: 'Yeni kutu',
    restore: 'Örnek kutuları geri getir',
    empty: 'Kutu yok. Bir kutu ekle ya da örnek kutuları geri getir.',
    dims: ['U', 'G', 'Y'] as const,
    dimNames: ['uzunluk', 'genişlik', 'yükseklik'] as const,
  },

  rule: {
    heading: 'Kargo kuralı',
    hint: 'Bölen ve yuvarlama kargo firmasına göre değişir; anlaşmandaki değeri yaz.',
    divisor: 'Desi böleni',
    rounding: 'Yuvarlama',
    roundings: {
      upToWhole: 'Tam sayıya yukarı',
      upToHalf: 'Yarıma yukarı',
      none: 'Yuvarlama yok',
    },
    multiple: 'Gerekirse birden fazla kutu',
    maxBoxes: 'En çok kutu',
  },

  problems: {
    size: 'Ölçüler sıfırdan büyük olmalı.',
    weight: 'Ağırlık eksi olamaz.',
    quantity: 'Adet tam sayı olmalı.',
    outerSmaller: 'Dış ölçü iç ölçüden küçük olamaz.',
    limit: 'Azami ağırlık daradan büyük olmalı.',
  },

  result: {
    heading: 'Öneri',
    noItems: 'Hesaplanacak ürün yok.',
    noBoxes: 'Hesaplamak için en az bir kutu gerekiyor.',
    boxCount: (n: number) => (n === 1 ? '1 kutu' : `${n} kutu`),
    chargeable: 'Ücretlendirilen ağırlık',
    chargeableHint: 'Her kolide desi ile kilonun büyüğü',
    desi: 'Desi',
    kg: 'Brüt kg',
    fill: 'Doluluk',
    unit: 'desi/kg',
    savings: (usual: string, before: string, after: string, diff: string, percent: string) =>
      `Genelde kullandığın ${usual} kutuyla ${before} desi/kg ödenirdi, öneriyle ${after} desi/kg. Fark: ${diff} desi/kg (%${percent}) daha az.`,
    savingsLargest: (largest: string, before: string, after: string, diff: string, percent: string) =>
      `En büyük kutuyla (${largest}) ${before} desi/kg ödenirdi, öneriyle ${after} desi/kg. Fark: ${diff} desi/kg (%${percent}) daha az.`,
    same: (usual: string) => `Genelde kullandığın ${usual} kutu bu sipariş için zaten en iyisi.`,
    sameLargest: 'En büyük kutu bu sipariş için zaten en iyisi.',
    usualDoesNotFit: (usual: string) =>
      `Bu siparişin hepsi ${usual} kutuya (kutu sınırı içinde) sığmıyor; öneri hepsini yerleştiriyor.`,
    unplacedHeading: 'Yerleşmeyen ürünler',
    unplacedUnit: (name: string, unit: number) => `${name} (${unit}. adet)`,
    copy: 'Bağlantıyı kopyala',
    copied: 'Bağlantı kopyalandı.',
    copyFailed: 'Kopyalanamadı; adres çubuğundaki bağlantıyı paylaşabilirsin.',
  },

  reasons: {
    'Does not fit in any box.': 'Hiçbir kutuya sığmıyor.',
    'Does not fit in any box while kept upright.': 'Dik dururken hiçbir kutuya sığmıyor.',
    'Too heavy for every box it fits in.': 'Sığdığı her kutunun ağırlık sınırını aşıyor.',
    'No boxes were given.': 'Kutu yok.',
    'Does not fit in the same box as the rest, and multiple boxes are turned off.':
      'Diğerleriyle aynı kutuya sığmıyor ve birden fazla kutu kapalı.',
  } as Record<string, string>,
  reasonBoxLimit: (n: string) => `${n} kutu sınırı içinde yer kalmadı.`,

  scene: {
    heading: 'Yerleşim',
    label: (box: string) => `${box} kutusunun üç boyutlu yerleşimi`,
    hint: 'Sürükleyerek döndür, tekerlekle ya da iki parmakla yakınlaştır.',
    boxTab: (n: number, name: string) => `${n}. kutu · ${name}`,
    play: 'Adım adım oynat',
    pause: 'Durdur',
    restart: 'Baştan',
    step: 'Adım',
    stepOf: (step: number, total: number) => `${step} / ${total}`,
    stepNow: (name: string, unit: number) => `Son konan: ${name} (${unit}. adet)`,
    stepEmpty: 'Kutu boş.',
    legend: 'Ürünler',
    loading: 'Üç boyutlu görünüm yükleniyor…',
    placements: 'Yerleşim listesi',
    position: (x: string, y: string, z: string) => `konum ${x}, ${y}, ${z} cm`,
  },

  alternatives: {
    heading: 'Seçenekler',
    hint: 'Siparişin tek bir kutu çeşidiyle paketlenmiş hâlleri.',
    box: 'Kutu çeşidi',
    count: 'Kutu sayısı',
    total: 'Ücretlendirilen',
    difference: 'Öneriye göre',
    unplaced: 'Yerleşmeyen',
    recommended: 'öneri',
    usual: 'genelde',
    none: '–',
  },

  footer: {
    lab: 'Mert Eser · lab',
    note: 'Pakt hiçbir kargo firmasının tarifesini iddia etmez; bölen ve yuvarlama senin ayarındır. Kutu ölçüleri örnektir.',
  },
};

export type Texts = typeof tr;
