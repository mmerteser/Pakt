import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { EngineService } from '../engine/engine.service';
import { tr } from '../i18n/tr';
import { formatKg, formatNumber, formatPercent } from '../i18n/format';
import { OrderStore } from '../state/order.store';

/** The recommendation: which boxes, what they cost, how much that saves, and what did not fit. */
@Component({
  selector: 'app-result-summary',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './result-summary.html',
  styleUrl: './result-summary.css',
})
export class ResultSummary {
  protected readonly tr = tr;
  protected readonly t = tr.result;
  protected readonly te = tr.engine;
  protected readonly store = inject(OrderStore);
  protected readonly engine = inject(EngineService);
  protected readonly n = formatNumber;
  protected readonly kg = formatKg;
  protected readonly pct = formatPercent;
  protected readonly copyMessage = signal('');

  protected readonly result = this.store.result;

  protected readonly empty = computed(() => {
    const request = this.store.request();
    if (!request.items.some((i) => i.quantity > 0)) return this.t.noItems;
    if (request.boxes.length === 0) return this.t.noBoxes;
    return null;
  });

  protected readonly headline = computed(() => {
    const boxes = this.result()?.boxes ?? [];
    const byKey = this.store.boxesByKey();
    const counts = new Map<string, number>();
    boxes.forEach((b) => counts.set(b.boxTypeId, (counts.get(b.boxTypeId) ?? 0) + 1));
    return [...counts].map(([key, count]) => `${count > 1 ? `${count} × ` : ''}${byKey.get(key)?.name ?? key}`).join(' + ');
  });

  protected readonly rows = computed(() => {
    const byKey = this.store.boxesByKey();
    return (this.result()?.boxes ?? []).map((b, index) => ({
      index: index + 1,
      name: byKey.get(b.boxTypeId)?.name ?? b.boxTypeId,
      box: b,
    }));
  });

  protected readonly fill = computed(() => {
    const boxes = this.result()?.boxes ?? [];
    if (!boxes.length) return 0;
    const byKey = this.store.boxesByKey();
    let used = 0;
    let room = 0;
    for (const b of boxes) {
      const row = byKey.get(b.boxTypeId);
      if (!row) continue;
      const inner = row.inner[0] * row.inner[1] * row.inner[2];
      used += b.fillRatio * inner;
      room += inner;
    }
    return room ? used / room : 0;
  });

  protected readonly sentences = computed(() => {
    const result = this.result();
    if (!result || !result.boxes.length) return [];
    const best = result.totalChargeableWeight;
    return this.store.comparisons().map((c) => {
      const other = c.alternative.result;
      if (other.unplaced.length > result.unplaced.length) {
        return c.kind === 'usual' ? this.t.usualDoesNotFit(c.box.name) : null;
      }
      const diff = other.totalChargeableWeight - best;
      if (diff <= 0) return c.kind === 'usual' ? this.t.same(c.box.name) : this.t.sameLargest;
      const args = [
        c.box.name,
        this.n(other.totalChargeableWeight),
        this.n(best),
        this.n(diff),
        this.pct(diff / other.totalChargeableWeight),
      ] as const;
      return c.kind === 'usual' ? this.t.savings(...args) : this.t.savingsLargest(...args);
    }).filter((s): s is string => s !== null);
  });

  protected readonly unplaced = computed(() => {
    const items = this.store.itemsByKey();
    const limit = /^No room left within the limit of (\d+) boxes\.$/;
    return (this.result()?.unplaced ?? []).map((u) => {
      const m = limit.exec(u.reason);
      return {
        what: this.t.unplacedUnit(items.get(u.itemId)?.name ?? u.itemId, u.unit),
        why: m ? tr.reasonBoxLimit(m[1]) : (tr.reasons[u.reason] ?? u.reason),
      };
    });
  });

  protected async copyLink() {
    try {
      await navigator.clipboard.writeText(await this.store.shareUrl());
      this.copyMessage.set(this.t.copied);
    } catch {
      this.copyMessage.set(this.t.copyFailed);
    }
  }
}
