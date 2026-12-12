import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { EngineService } from '../engine/engine.service';
import type { PackAlternative, PackResult } from '../engine/engine.types';
import { newKey, type BoxRow, type ItemRow, type OrderState, type RuleState } from './model';
import { sampleBoxes, sampleOrder } from './sample';
import { boxProblem, toRequest } from './to-request';
import { decodeState, encodeState } from './url-state';

const PACK_DELAY_MS = 150;
const URL_DELAY_MS = 400;

/** How the recommendation compares with packing everything into one box type. */
export interface Comparison {
  kind: 'usual' | 'largest';
  box: BoxRow;
  alternative: PackAlternative;
}

/** The order being edited, the engine's latest answer, and the URL that shares them. */
@Injectable({ providedIn: 'root' })
export class OrderStore {
  private readonly engine = inject(EngineService);

  readonly state = signal<OrderState>(sampleOrder());
  /** False until the URL has been read, so the sample never overwrites a shared link. */
  readonly loaded = signal(false);

  readonly request = computed(() => toRequest(this.state()));
  readonly result = signal<PackResult | null>(null);
  readonly error = signal<string | null>(null);
  readonly packing = signal(false);

  readonly items = computed(() => this.state().items);
  readonly boxes = computed(() => this.state().boxes);
  readonly rule = computed(() => this.state().rule);
  readonly usualBoxKey = computed(() => this.state().usualBoxKey);

  readonly itemsByKey = computed(() => new Map(this.items().map((i) => [i.key, i])));
  readonly boxesByKey = computed(() => new Map(this.boxes().map((b) => [b.key, b])));
  /** Colour slot of each product, stable while the row exists. */
  readonly colorIndex = computed(() => new Map(this.items().map((item, index) => [item.key, index])));

  readonly comparisons = computed<Comparison[]>(() => {
    const result = this.result();
    if (!result?.alternatives?.length) return [];
    const byId = this.boxesByKey();
    const usualKey = this.usualBoxKey();
    const list: Comparison[] = [];

    const usual = result.alternatives.find((a) => a.boxTypeId === usualKey);
    if (usual && byId.get(usual.boxTypeId)) {
      list.push({ kind: 'usual', box: byId.get(usual.boxTypeId)!, alternative: usual });
    }

    const largest = result.alternatives
      .map((a) => ({ a, box: byId.get(a.boxTypeId)! }))
      .filter((x) => x.box)
      .reduce<{ a: PackAlternative; box: BoxRow } | null>((best, x) => {
        const volume = (b: BoxRow) => b.outer[0] * b.outer[1] * b.outer[2];
        return !best || volume(x.box) > volume(best.box) ? x : best;
      }, null);
    if (largest && largest.a.boxTypeId !== usualKey) {
      list.push({ kind: 'largest', box: largest.box, alternative: largest.a });
    }
    return list;
  });

  constructor() {
    void this.readUrl();

    // Pack whenever the request changes, once the engine is ready.
    let packTimer: ReturnType<typeof setTimeout> | undefined;
    effect(() => {
      const request = this.request();
      if (!this.loaded() || this.engine.status() !== 'ready') return;
      clearTimeout(packTimer);
      untracked(() => this.packing.set(true));
      packTimer = setTimeout(async () => {
        const envelope = await this.engine.pack(request);
        if (this.request() !== request) return; // a newer request is on its way
        this.packing.set(false);
        if (envelope.error) {
          this.error.set(envelope.error);
          this.result.set(null);
        } else {
          this.error.set(null);
          this.result.set(envelope.result ?? null);
        }
      }, PACK_DELAY_MS);
    });

    // Keep the URL in step with the order so the address bar is always a working share link.
    let urlTimer: ReturnType<typeof setTimeout> | undefined;
    effect(() => {
      const state = this.state();
      if (!this.loaded()) return;
      clearTimeout(urlTimer);
      urlTimer = setTimeout(async () => {
        const encoded = await encodeState(state);
        history.replaceState(history.state, '', `#s=${encoded}`);
      }, URL_DELAY_MS);
    });

    addEventListener('hashchange', () => void this.readUrl());
  }

  private async readUrl() {
    const match = /^#s=([A-Za-z0-9_-]+)$/.exec(location.hash);
    if (match) {
      const decoded = await decodeState(match[1]);
      if (decoded) {
        // Ignore our own replaceState round trips: they decode to the same order.
        this.state.set(decoded);
      }
    }
    this.loaded.set(true);
  }

  /** The address that opens this exact order. */
  async shareUrl(): Promise<string> {
    const url = new URL(location.href);
    url.hash = `s=${await encodeState(this.state())}`;
    return url.href;
  }

  // Items

  updateItem(key: string, patch: Partial<ItemRow>) {
    this.patch((s) => ({ ...s, items: s.items.map((i) => (i.key === key ? { ...i, ...patch } : i)) }));
  }

  addItem(name: string): string {
    const key = newKey('i');
    this.patch((s) => ({
      ...s,
      items: [...s.items, { key, name, size: [10, 10, 10], weightKg: 0.5, quantity: 1, upright: false }],
    }));
    return key;
  }

  removeItem(key: string) {
    this.patch((s) => ({ ...s, items: s.items.filter((i) => i.key !== key) }));
  }

  setItems(items: ItemRow[], mode: 'replace' | 'append') {
    this.patch((s) => ({ ...s, items: mode === 'replace' ? items : [...s.items, ...items] }));
  }

  // Boxes

  updateBox(key: string, patch: Partial<BoxRow>) {
    // An edited example is the seller's own box now.
    this.patch((s) => ({
      ...s,
      boxes: s.boxes.map((b) => (b.key === key ? { ...b, ...patch, sample: false } : b)),
    }));
  }

  addBox(name: string): string {
    const key = newKey('b');
    this.patch((s) => ({
      ...s,
      boxes: [
        ...s.boxes,
        { key, name, sample: false, inner: [30, 20, 15], outer: [31, 21, 16], tareKg: 0.2, maxKg: null },
      ],
    }));
    return key;
  }

  removeBox(key: string) {
    this.patch((s) => ({
      ...s,
      boxes: s.boxes.filter((b) => b.key !== key),
      usualBoxKey: s.usualBoxKey === key ? null : s.usualBoxKey,
    }));
  }

  restoreSampleBoxes() {
    this.patch((s) => {
      const own = s.boxes.filter((b) => !b.sample);
      return { ...s, boxes: [...sampleBoxes(), ...own] };
    });
  }

  setUsualBox(key: string | null) {
    this.patch((s) => ({ ...s, usualBoxKey: key }));
  }

  // Rule

  updateRule(patch: Partial<RuleState>) {
    this.patch((s) => ({ ...s, rule: { ...s.rule, ...patch } }));
  }

  /** The validity problem of a box row, for the inputs to show. */
  boxProblem = boxProblem;

  private patch(change: (s: OrderState) => OrderState) {
    this.state.update(change);
  }
}
