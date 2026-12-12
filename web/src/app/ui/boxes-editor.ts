import { ChangeDetectionStrategy, Component, ElementRef, computed, inject } from '@angular/core';
import { tr } from '../i18n/tr';
import { formatNumber } from '../i18n/format';
import type { BoxRow } from '../state/model';
import { OrderStore } from '../state/order.store';
import { boxProblem } from '../state/to-request';
import { NumField } from './num-field';

/** The seller's boxes: inner and outer size, tare, weight limit, and the one they usually use. */
@Component({
  selector: 'app-boxes-editor',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NumField],
  templateUrl: './boxes-editor.html',
  styleUrls: ['./editors.css', './boxes-editor.css'],
})
export class BoxesEditor {
  protected readonly t = tr.boxes;
  protected readonly problems = tr.problems;
  protected readonly store = inject(OrderStore);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly n = formatNumber;

  protected readonly rows = computed(() => {
    const rule = this.store.rule();
    return this.store.boxes().map((box) => {
      const problem = boxProblem(box);
      // Desi of the empty box, as a quick reference beside its sizes (same formula as the engine).
      const cm3 = box.outer[0] * box.outer[1] * box.outer[2];
      return { box, problem, desi: problem ? null : roundDesi(cm3 / rule.divisor, rule.rounding) };
    });
  });

  protected setDim(box: BoxRow, which: 'inner' | 'outer', axis: number, value: number | null) {
    const size: [number, number, number] = [...box[which]];
    size[axis] = value ?? 0;
    this.store.updateBox(box.key, { [which]: size });
  }

  protected update(key: string, patch: Partial<BoxRow>) {
    this.store.updateBox(key, patch);
  }

  protected add() {
    const key = this.store.addBox(this.t.newName);
    this.focus(`[data-key="${key}"] input[data-field="name"]`, true);
  }

  protected remove(key: string, index: number) {
    this.store.removeBox(key);
    const remaining = this.store.boxes();
    const next = remaining[Math.min(index, remaining.length - 1)];
    this.focus(next ? `[data-key="${next.key}"] button.remove` : 'button[data-action="add-box"]');
  }

  private focus(selector: string, select = false) {
    setTimeout(() => {
      const el = this.host.nativeElement.querySelector<HTMLElement>(selector);
      el?.focus();
      if (select && el instanceof HTMLInputElement) el.select();
    });
  }
}

function roundDesi(value: number, rounding: string): number {
  switch (rounding) {
    case 'upToWhole':
      return Math.ceil(value - 1e-9);
    case 'upToHalf':
      return Math.ceil(value * 2 - 1e-9) / 2;
    default:
      return Math.round(value * 100) / 100;
  }
}
