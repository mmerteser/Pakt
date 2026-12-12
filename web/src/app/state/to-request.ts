import type { BoxType, Item, PackRequest, Size } from '../engine/engine.types';
import type { BoxRow, ItemRow, OrderState } from './model';

const mm = (cm: number) => Math.round(cm * 10);
const grams = (kg: number) => Math.round(kg * 1000);
const size = ([l, w, h]: [number, number, number]): Size => ({
  lengthMm: mm(l),
  widthMm: mm(w),
  heightMm: mm(h),
});

/** Why a row cannot go to the engine yet, or null when it can. The key points into the texts. */
export type RowProblem = 'size' | 'weight' | 'quantity' | 'outerSmaller' | 'limit' | null;

export function itemProblem(row: ItemRow): RowProblem {
  if (row.size.some((v) => !(mm(v) > 0))) return 'size';
  if (!(row.weightKg >= 0)) return 'weight';
  if (!Number.isInteger(row.quantity) || row.quantity < 0) return 'quantity';
  return null;
}

export function boxProblem(row: BoxRow): RowProblem {
  if ([...row.inner, ...row.outer].some((v) => !(mm(v) > 0))) return 'size';
  if (row.outer.some((v, i) => mm(v) < mm(row.inner[i]))) return 'outerSmaller';
  if (!(row.tareKg >= 0)) return 'weight';
  if (row.maxKg !== null && !(grams(row.maxKg) > grams(row.tareKg))) return 'limit';
  return null;
}

export function toItem(row: ItemRow): Item {
  return {
    id: row.key,
    name: row.name,
    size: size(row.size),
    weightGrams: grams(row.weightKg),
    quantity: row.quantity,
    orientation: row.upright ? 'keepUpright' : 'any',
  };
}

export function toBox(row: BoxRow): BoxType {
  return {
    id: row.key,
    name: row.name,
    inner: size(row.inner),
    outer: size(row.outer),
    tareWeightGrams: grams(row.tareKg),
    ...(row.maxKg === null ? {} : { maxWeightGrams: grams(row.maxKg) }),
  };
}

/** The engine request for the rows that are complete; incomplete rows wait until they are fixed. */
export function toRequest(state: OrderState): PackRequest {
  return {
    items: state.items.filter((r) => itemProblem(r) === null).map(toItem),
    boxes: state.boxes.filter((r) => boxProblem(r) === null).map(toBox),
    carrier: {
      id: 'user',
      name: 'User rule',
      volumetricDivisor: state.rule.divisor,
      rounding: state.rule.rounding,
    },
    options: {
      allowMultipleBoxes: state.rule.allowMultiple,
      maxBoxes: state.rule.maxBoxes,
    },
  };
}
