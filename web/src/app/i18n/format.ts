const decimal = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 2 });
const plain = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 3, useGrouping: false });
const percent = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 0 });

/** 12,5 · 3 · 0,35 */
export const formatNumber = (value: number) => decimal.format(value);

/** 0.734 → "73" */
export const formatPercent = (ratio: number) => percent.format(ratio * 100);

/** Millimetres to a centimetre string. */
export const formatCm = (mm: number) => decimal.format(mm / 10);

/** Grams to a kilogram string. */
export const formatKg = (grams: number) => decimal.format(grams / 1000);

/** For inputs: no thousands separator, so what is shown reads back the same. */
export const formatInput = (value: number) => (Number.isFinite(value) ? plain.format(value) : '');
