import { DEFAULT_RULE, newKey, type BoxRow, type ItemRow, type OrderState } from './model';

// The order the page opens with, so there is a result to look at in the first second.
// Product names are generic and every measurement is made up.

export function sampleItems(): ItemRow[] {
  return [
    { key: newKey('i'), name: 'Seramik kupa', size: [12, 9, 10], weightKg: 0.35, quantity: 4, upright: false },
    { key: newKey('i'), name: 'Zeytinyağı şişesi', size: [7, 7, 24], weightKg: 0.75, quantity: 2, upright: true },
    { key: newKey('i'), name: 'Defter', size: [21, 15, 2], weightKg: 0.25, quantity: 3, upright: false },
    { key: newKey('i'), name: 'Mum', size: [8, 8, 10], weightKg: 0.3, quantity: 2, upright: true },
  ];
}

/** Example boxes, labelled "örnek" in the interface. Outer size adds a few millimetres of wall. */
export function sampleBoxes(): BoxRow[] {
  const box = (name: string, l: number, w: number, h: number, tareKg: number, maxKg: number): BoxRow => ({
    key: newKey('b'),
    name,
    sample: true,
    inner: [l, w, h],
    outer: [l + 1, w + 1, h + 1],
    tareKg,
    maxKg,
  });
  return [
    box('Küçük', 20, 15, 10, 0.12, 10),
    box('Orta', 30, 22, 15, 0.2, 20),
    box('Yüksek', 30, 25, 26, 0.3, 20),
    box('Büyük', 40, 30, 30, 0.35, 30),
    box('Uzun', 50, 20, 20, 0.3, 20),
  ];
}

export function sampleOrder(): OrderState {
  const boxes = sampleBoxes();
  return {
    items: sampleItems(),
    boxes,
    rule: { ...DEFAULT_RULE },
    usualBoxKey: boxes.find((b) => b.name === 'Büyük')?.key ?? null,
  };
}
