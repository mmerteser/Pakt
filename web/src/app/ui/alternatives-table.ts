import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { tr } from '../i18n/tr';
import { formatNumber } from '../i18n/format';
import { OrderStore } from '../state/order.store';

/** The order packed with each box type on its own, next to the recommendation. */
@Component({
  selector: 'app-alternatives',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (rows().length) {
      <section class="panel" aria-labelledby="alt-heading">
        <h2 id="alt-heading">{{ t.heading }}</h2>
        <p class="hint">{{ t.hint }}</p>
        <div class="table-wrap">
          <table class="cards" data-testid="alternatives">
            <thead>
              <tr>
                <th scope="col">{{ t.box }}</th>
                <th scope="col" class="num">{{ t.count }}</th>
                <th scope="col" class="num">{{ t.total }}</th>
                <th scope="col" class="num">{{ t.difference }}</th>
                <th scope="col" class="num">{{ t.unplaced }}</th>
              </tr>
            </thead>
            <tbody>
              <tr class="best">
                <th scope="row">{{ recommended().name }} <span class="tag">{{ t.recommended }}</span></th>
                <td class="num mono" [attr.data-label]="t.count">{{ recommended().count }}</td>
                <td class="num mono" [attr.data-label]="t.total">{{ n(recommended().total) }}</td>
                <td class="num mono" [attr.data-label]="t.difference">{{ t.none }}</td>
                <td class="num mono" [attr.data-label]="t.unplaced">{{ recommended().unplaced || t.none }}</td>
              </tr>
              @for (row of rows(); track row.key) {
                <tr>
                  <th scope="row">
                    {{ row.name }}
                    @if (row.usual) {
                      <span class="tag muted">{{ t.usual }}</span>
                    }
                  </th>
                  <td class="num mono" [attr.data-label]="t.count">{{ row.count }}</td>
                  <td class="num mono" [attr.data-label]="t.total">{{ n(row.total) }}</td>
                  <td class="num mono" [attr.data-label]="t.difference">{{ row.difference }}</td>
                  <td class="num mono" [attr.data-label]="t.unplaced">{{ row.unplaced || t.none }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    }
  `,
  styles: `
    :host {
      display: block;
    }
    .table-wrap {
      margin-top: 12px;
      overflow-x: auto;
    }
    table {
      width: 100%;
      border-collapse: collapse;
      font-size: 0.9375rem;
    }
    th,
    td {
      padding: 8px 10px;
      border-bottom: 1px solid var(--line);
      text-align: left;
      white-space: nowrap;
    }
    thead th {
      font-family: var(--mono);
      white-space: normal;
      font-size: 0.75rem;
      font-weight: 400;
      color: var(--label);
    }
    tbody th {
      color: var(--heading);
      font-weight: 600;
    }
    .num {
      text-align: right;
    }
    .best th,
    .best td {
      color: var(--accent);
    }
    .tag {
      font-family: var(--mono);
      font-size: 0.6875rem;
      font-weight: 500;
      border: 1px solid currentColor;
      border-radius: 999px;
      padding: 1px 7px;
      margin-left: 6px;
    }
    .tag.muted {
      color: var(--label);
    }
  `,
})
export class AlternativesTable {
  protected readonly t = tr.alternatives;
  protected readonly n = formatNumber;
  private readonly store = inject(OrderStore);

  protected readonly recommended = computed(() => {
    const r = this.store.result();
    const byKey = this.store.boxesByKey();
    const names = [...new Set(r?.boxes.map((b) => byKey.get(b.boxTypeId)?.name ?? b.boxTypeId) ?? [])];
    return {
      name: names.join(' + '),
      count: r?.boxes.length ?? 0,
      total: r?.totalChargeableWeight ?? 0,
      unplaced: r?.unplaced.length ?? 0,
    };
  });

  protected readonly rows = computed(() => {
    const r = this.store.result();
    if (!r?.alternatives || !r.boxes.length) return [];
    const byKey = this.store.boxesByKey();
    const usual = this.store.usualBoxKey();
    return r.alternatives.map((a) => {
      const diff = a.result.totalChargeableWeight - r.totalChargeableWeight;
      const fits = a.result.unplaced.length <= r.unplaced.length;
      return {
        key: a.boxTypeId,
        name: byKey.get(a.boxTypeId)?.name ?? a.boxTypeId,
        usual: a.boxTypeId === usual,
        count: a.result.boxes.length,
        total: a.result.totalChargeableWeight,
        difference: !fits ? this.t.none : diff > 0 ? `+${this.n(diff)}` : diff < 0 ? this.n(diff) : '0',
        unplaced: a.result.unplaced.length,
      };
    });
  });
}
