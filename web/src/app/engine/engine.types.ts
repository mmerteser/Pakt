// The engine's JSON shape (src/Pakt.Engine/Json/EngineJson.cs): camelCase, millimetres and grams.

export interface Size {
  lengthMm: number;
  widthMm: number;
  heightMm: number;
}

export type Orientation = 'any' | 'keepUpright';
export type DesiRounding = 'none' | 'upToHalf' | 'upToWhole';

export interface Item {
  id: string;
  name: string;
  size: Size;
  weightGrams: number;
  quantity: number;
  orientation: Orientation;
}

export interface BoxType {
  id: string;
  name: string;
  inner: Size;
  outer: Size;
  tareWeightGrams: number;
  maxWeightGrams?: number;
}

export interface CarrierRule {
  id: string;
  name: string;
  volumetricDivisor: number;
  rounding: DesiRounding;
}

export interface PackOptions {
  allowMultipleBoxes: boolean;
  maxBoxes: number;
}

export interface PackRequest {
  items: Item[];
  boxes: BoxType[];
  carrier: CarrierRule;
  options: PackOptions;
}

export interface Placement {
  itemId: string;
  unit: number;
  x: number;
  y: number;
  z: number;
  size: Size;
}

export interface PackedBox {
  boxTypeId: string;
  placements: Placement[];
  grossWeightGrams: number;
  desi: number;
  chargeableWeight: number;
  fillRatio: number;
}

export interface UnplacedUnit {
  itemId: string;
  unit: number;
  reason: string;
}

export interface PackResult {
  boxes: PackedBox[];
  totalChargeableWeight: number;
  unplaced: UnplacedUnit[];
  alternatives?: PackAlternative[];
}

export interface PackAlternative {
  boxTypeId: string;
  result: PackResult;
}

/** What the engine returns: exactly one of the two is set. */
export interface Envelope<T> {
  result?: T;
  error?: string;
}
