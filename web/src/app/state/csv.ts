import { newKey, type ItemRow } from './model';

export interface CsvParse {
  rows: ItemRow[];
  /** 1-based line numbers that could not be read. */
  skipped: number[];
}

/**
 * Reads products pasted from a spreadsheet or typed as CSV, one per line:
 * name, length, width, height (cm), weight (kg), quantity, this side up.
 * Separators: tab (spreadsheet copy), semicolon or comma. With tab or semicolon a comma is a decimal
 * separator (12,5); with comma separators decimals use a dot. A header line is skipped.
 */
export function parseItemsCsv(text: string): CsvParse {
  const lines = text.split(/\r?\n/);
  const rows: ItemRow[] = [];
  const skipped: number[] = [];

  lines.forEach((line, index) => {
    if (!line.trim()) return;
    const separator = line.includes('\t') ? '\t' : line.includes(';') ? ';' : ',';
    const cells = line.split(separator).map((c) => c.trim().replace(/^"(.*)"$/, '$1'));
    const number = (cell: string | undefined) => parseDecimal(cell ?? '', separator !== ',');

    const [name, l, w, h, kg, qty, up] = cells;
    const size: [number, number, number] = [number(l), number(w), number(h)];
    if (!name || size.some((v) => !(v > 0))) {
      // A first line without numbers is a header, not a mistake.
      if (!(index === 0 && size.every((v) => Number.isNaN(v)))) skipped.push(index + 1);
      return;
    }

    const weight = number(kg);
    const quantity = qty === undefined || qty === '' ? 1 : Math.trunc(number(qty));
    rows.push({
      key: newKey('i'),
      name: name.slice(0, 80),
      size,
      weightKg: weight >= 0 ? weight : 0,
      quantity: quantity >= 0 ? quantity : 1,
      upright: /^(1|x|evet|e|yes|y|true|dik)$/i.test(up ?? ''),
    });
  });

  return { rows, skipped };
}

/** "12,5" and "12.5" both read as 12.5 when the comma may be a decimal separator. NaN when unreadable. */
export function parseDecimal(text: string, commaIsDecimal = true): number {
  let t = text.trim().replace(/\s/g, '');
  if (!t) return Number.NaN;
  if (commaIsDecimal) {
    // "1.250,5" (thousands dot) or "12,5": the last comma is the decimal point.
    t = t.includes(',') ? t.replace(/\./g, '').replace(',', '.') : t;
  }
  return /^-?\d*\.?\d+$/.test(t) ? Number(t) : Number.NaN;
}
