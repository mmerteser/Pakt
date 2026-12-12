import { ChangeDetectionStrategy, Component, input, linkedSignal, output } from '@angular/core';
import { parseDecimal } from '../state/csv';
import { formatInput } from '../i18n/format';

/** A number input that takes Turkish decimals (12,5) as well as 12.5. */
@Component({
  selector: 'app-num',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<input
    type="text"
    [attr.inputmode]="integer() ? 'numeric' : 'decimal'"
    autocomplete="off"
    spellcheck="false"
    [attr.aria-label]="label()"
    [attr.aria-invalid]="invalid() || null"
    [attr.aria-describedby]="describedBy() || null"
    [attr.data-field]="field() || null"
    [attr.placeholder]="placeholder() || null"
    [value]="text()"
    (input)="onInput($any($event.target).value)"
    (blur)="text.set(format(value()))"
  />`,
  styles: `
    :host {
      display: block;
      min-width: 0;
    }
    input {
      width: 100%;
      font-family: var(--mono);
      text-align: right;
    }
  `,
})
export class NumField {
  readonly value = input.required<number | null>();
  readonly label = input.required<string>();
  readonly integer = input(false);
  readonly nullable = input(false);
  readonly invalid = input(false);
  readonly describedBy = input<string>();
  readonly placeholder = input<string>();
  readonly field = input<string>();
  readonly valueChange = output<number | null>();

  protected readonly text = linkedSignal(() => this.format(this.value()));

  protected format(value: number | null) {
    return value === null ? '' : formatInput(value);
  }

  protected onInput(raw: string) {
    this.text.set(raw);
    if (this.nullable() && raw.trim() === '') {
      this.valueChange.emit(null);
      return;
    }
    const parsed = parseDecimal(raw);
    if (Number.isFinite(parsed) && (!this.integer() || Number.isInteger(parsed))) {
      this.valueChange.emit(parsed);
    }
  }
}
