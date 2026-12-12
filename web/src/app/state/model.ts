import type { DesiRounding } from '../engine/engine.types';

// What the seller edits, in the units they think in: centimetres and kilograms.
// The engine gets millimetres and grams (see to-request.ts).

export interface ItemRow {
  key: string;
  name: string;
  /** Length, width, height in centimetres. */
  size: [number, number, number];
  weightKg: number;
  quantity: number;
  upright: boolean;
}

export interface BoxRow {
  key: string;
  name: string;
  /** True for the ready-made boxes Pakt ships with; shown as "örnek". */
  sample: boolean;
  inner: [number, number, number];
  outer: [number, number, number];
  tareKg: number;
  /** Gross weight limit, tare included. */
  maxKg: number | null;
}

export interface RuleState {
  divisor: number;
  rounding: DesiRounding;
  allowMultiple: boolean;
  maxBoxes: number;
}

export interface OrderState {
  items: ItemRow[];
  boxes: BoxRow[];
  rule: RuleState;
  /** Key of the box the seller usually ships in; the savings sentence compares against it. */
  usualBoxKey: string | null;
}

export const DEFAULT_RULE: RuleState = {
  divisor: 3000,
  rounding: 'upToWhole',
  allowMultiple: true,
  maxBoxes: 5,
};

let counter = 0;

/** A key unique within this page; rows keep it while they are edited. */
export function newKey(prefix: string): string {
  counter += 1;
  return `${prefix}${counter.toString(36)}`;
}
