import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, signal } from '@angular/core';
import { tr } from '../i18n/tr';
import { parseItemsCsv } from '../state/csv';
import type { ItemRow } from '../state/model';
import { OrderStore } from '../state/order.store';
import { itemProblem } from '../state/to-request';
import { NumField } from './num-field';
import { productColor, textOn } from './palette';

/** The order: products with size, weight, quantity and "this side up". */
@Component({
  selector: 'app-items-editor',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NumField],
  templateUrl: './items-editor.html',
  styleUrls: ['./editors.css', './items-editor.css'],
})
export class ItemsEditor {
  protected readonly t = tr.items;
  protected readonly tc = tr.csv;
  protected readonly dims = tr.boxes.dimNames;
  protected readonly dimShort = tr.boxes.dims;
  protected readonly problems = tr.problems;
  protected readonly store = inject(OrderStore);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly rows = computed(() =>
    this.store.items().map((item, index) => {
      const color = productColor(index);
      return { item, number: index + 1, color, text: textOn(color), problem: itemProblem(item) };
    }),
  );

  protected readonly pasteOpen = signal(false);
  protected readonly pasteText = signal('');
  protected readonly parsed = computed(() => parseItemsCsv(this.pasteText()));

  protected update(key: string, patch: Partial<ItemRow>) {
    this.store.updateItem(key, patch);
  }

  protected setDim(item: ItemRow, axis: number, value: number | null) {
    const size: [number, number, number] = [...item.size];
    size[axis] = value ?? 0;
    this.store.updateItem(item.key, { size });
  }

  protected add() {
    const key = this.store.addItem(this.t.newName);
    this.focus(`[data-key="${key}"] input[data-field="name"]`, true);
  }

  protected remove(key: string, index: number) {
    this.store.removeItem(key);
    // Keep the keyboard where it was: on the next row's delete button, or on "add".
    const remaining = this.store.items();
    const next = remaining[Math.min(index, remaining.length - 1)];
    this.focus(next ? `[data-key="${next.key}"] button.remove` : 'button[data-action="add-item"]');
  }

  protected togglePaste() {
    this.pasteOpen.update((open) => !open);
    if (this.pasteOpen()) this.focus('textarea');
  }

  protected applyPaste(mode: 'replace' | 'append') {
    const rows = this.parsed().rows;
    if (!rows.length) return;
    this.store.setItems(rows, mode);
    this.pasteText.set('');
    this.pasteOpen.set(false);
    this.focus('button[data-action="paste"]');
  }

  private focus(selector: string, select = false) {
    setTimeout(() => {
      const el = this.host.nativeElement.querySelector<HTMLElement>(selector);
      el?.focus();
      if (select && el instanceof HTMLInputElement) el.select();
    });
  }
}
