import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import type { DesiRounding } from '../engine/engine.types';
import { tr } from '../i18n/tr';
import { OrderStore } from '../state/order.store';
import { NumField } from './num-field';

/** The carrier's divisor and rounding, and whether the order may go in several boxes. */
@Component({
  selector: 'app-rule-editor',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NumField],
  template: `
    <section class="panel" aria-labelledby="rule-heading">
      <div class="head">
        <h2 id="rule-heading">{{ t.heading }}</h2>
        <p class="hint">{{ t.hint }}</p>
      </div>
      <div class="grid">
        <div class="field">
          <span class="label" aria-hidden="true">{{ t.divisor }}</span>
          <app-num
            [value]="store.rule().divisor"
            [integer]="true"
            [label]="t.divisor"
            [invalid]="!(store.rule().divisor > 0)"
            field="divisor"
            (valueChange)="setDivisor($event)"
          />
        </div>
        <label class="field">
          <span class="label">{{ t.rounding }}</span>
          <select [value]="store.rule().rounding" (change)="setRounding($any($event.target).value)">
            @for (r of roundings; track r) {
              <option [value]="r" [selected]="store.rule().rounding === r">{{ t.roundings[r] }}</option>
            }
          </select>
        </label>
        <label class="check">
          <input
            type="checkbox"
            [checked]="store.rule().allowMultiple"
            (change)="store.updateRule({ allowMultiple: $any($event.target).checked })"
          />
          <span>{{ t.multiple }}</span>
        </label>
        <div class="field">
          <span class="label" aria-hidden="true">{{ t.maxBoxes }}</span>
          <app-num
            [value]="store.rule().maxBoxes"
            [integer]="true"
            [label]="t.maxBoxes"
            (valueChange)="setMaxBoxes($event)"
          />
        </div>
      </div>
    </section>
  `,
  styleUrl: './editors.css',
  styles: `
    .grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 12px 16px;
      align-items: end;
    }
    select {
      width: 100%;
    }
  `,
})
export class RuleEditor {
  protected readonly t = tr.rule;
  protected readonly store = inject(OrderStore);
  protected readonly roundings: DesiRounding[] = ['upToWhole', 'upToHalf', 'none'];

  protected setDivisor(value: number | null) {
    if (value !== null && value > 0) this.store.updateRule({ divisor: value });
  }

  protected setRounding(value: DesiRounding) {
    this.store.updateRule({ rounding: value });
  }

  protected setMaxBoxes(value: number | null) {
    if (value !== null) this.store.updateRule({ maxBoxes: Math.min(20, Math.max(1, value)) });
  }
}
