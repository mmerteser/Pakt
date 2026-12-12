import type { DesiRounding } from '../engine/engine.types';
import { DEFAULT_RULE, newKey, type OrderState } from './model';

// The whole order lives in the URL fragment, so a link shares it and nothing leaves the browser:
// fragments are never sent to a server. Format: "#s=" + base64url(deflate-raw(JSON)), version 1.

type Triple = [number, number, number];
type ItemTuple = [string, number, number, number, number, number, 0 | 1];
type BoxTuple = [string, 0 | 1, ...Triple, ...Triple, number, number | null];

interface Compact {
  v: 1;
  i: ItemTuple[];
  b: BoxTuple[];
  r: [number, DesiRounding, 0 | 1, number];
  u: number;
}

const ROUNDINGS: DesiRounding[] = ['none', 'upToHalf', 'upToWhole'];

export async function encodeState(state: OrderState): Promise<string> {
  const compact: Compact = {
    v: 1,
    i: state.items.map((r) => [r.name, ...r.size, r.weightKg, r.quantity, r.upright ? 1 : 0]),
    b: state.boxes.map((r) => [r.name, r.sample ? 1 : 0, ...r.inner, ...r.outer, r.tareKg, r.maxKg]),
    r: [state.rule.divisor, state.rule.rounding, state.rule.allowMultiple ? 1 : 0, state.rule.maxBoxes],
    u: state.boxes.findIndex((b) => b.key === state.usualBoxKey),
  };
  const bytes = new TextEncoder().encode(JSON.stringify(compact));
  return toBase64Url(await transform(bytes, new CompressionStream('deflate-raw')));
}

/** Reads a state written by encodeState. Returns null for anything it does not recognise. */
export async function decodeState(encoded: string): Promise<OrderState | null> {
  try {
    const bytes = await transform(fromBase64Url(encoded), new DecompressionStream('deflate-raw'));
    const c = JSON.parse(new TextDecoder().decode(bytes)) as Compact;
    if (c.v !== 1 || !Array.isArray(c.i) || !Array.isArray(c.b) || !Array.isArray(c.r)) return null;

    const num = (v: unknown, fallback = 0) => (typeof v === 'number' && Number.isFinite(v) ? v : fallback);
    const str = (v: unknown) => (typeof v === 'string' ? v.slice(0, 80) : '');
    const triple = (a: unknown[], from: number): Triple => [num(a[from]), num(a[from + 1]), num(a[from + 2])];

    const boxes = c.b.map((b) => ({
      key: newKey('b'),
      name: str(b[0]),
      sample: b[1] === 1,
      inner: triple(b, 2),
      outer: triple(b, 5),
      tareKg: num(b[8]),
      maxKg: b[9] === null ? null : num(b[9]),
    }));

    return {
      items: c.i.map((i) => ({
        key: newKey('i'),
        name: str(i[0]),
        size: triple(i, 1),
        weightKg: num(i[4]),
        quantity: Math.max(0, Math.trunc(num(i[5], 1))),
        upright: i[6] === 1,
      })),
      boxes,
      rule: {
        divisor: num(c.r[0], DEFAULT_RULE.divisor),
        rounding: ROUNDINGS.includes(c.r[1]) ? c.r[1] : DEFAULT_RULE.rounding,
        allowMultiple: c.r[2] !== 0,
        maxBoxes: Math.min(20, Math.max(1, Math.trunc(num(c.r[3], DEFAULT_RULE.maxBoxes)))),
      },
      usualBoxKey: boxes[num(c.u, -1)]?.key ?? null,
    };
  } catch {
    return null;
  }
}

async function transform(bytes: Uint8Array, stream: CompressionStream | DecompressionStream) {
  const out = new Blob([bytes as BlobPart]).stream().pipeThrough(stream);
  return new Uint8Array(await new Response(out).arrayBuffer());
}

function toBase64Url(bytes: Uint8Array): string {
  let binary = '';
  for (const b of bytes) binary += String.fromCharCode(b);
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function fromBase64Url(text: string): Uint8Array {
  const base64 = text.replace(/-/g, '+').replace(/_/g, '/');
  const binary = atob(base64 + '='.repeat((4 - (base64.length % 4)) % 4));
  return Uint8Array.from(binary, (c) => c.charCodeAt(0));
}
