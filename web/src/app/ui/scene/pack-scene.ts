import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  effect,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { tr } from '../../i18n/tr';
import { formatCm } from '../../i18n/format';
import { OrderStore } from '../../state/order.store';
import { ThemeService } from '../theme.service';
import { productColor, textOn } from '../palette';
import { SceneRenderer, type SceneUnit } from './scene-renderer';

const STEP_MS = 450;

/** The recommended packing in 3D, one box at a time, with step-by-step playback. Loaded on demand. */
@Component({
  selector: 'app-pack-scene',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './pack-scene.html',
  styleUrl: './pack-scene.css',
})
export class PackScene {
  protected readonly t = tr.scene;
  protected readonly store = inject(OrderStore);
  private readonly theme = inject(ThemeService);
  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  private readonly stage = viewChild.required<ElementRef<HTMLElement>>('stage');
  private renderer?: SceneRenderer;
  private timer: ReturnType<typeof setInterval> | undefined;
  private readonly reducedMotion = matchMedia('(prefers-reduced-motion: reduce)').matches;

  protected readonly packed = computed(() => this.store.result()?.boxes ?? []);
  protected readonly selected = signal(0);
  protected readonly box = computed(() => this.packed()[Math.min(this.selected(), this.packed().length - 1)]);
  protected readonly boxRow = computed(() => {
    const box = this.box();
    return box ? this.store.boxesByKey().get(box.boxTypeId) : undefined;
  });
  protected readonly total = computed(() => this.box()?.placements.length ?? 0);
  protected readonly step = signal(0);
  protected readonly playing = signal(false);
  private animateNext = false;

  /** Products in the shown box, numbered as on the units' labels. */
  protected readonly legend = computed(() => {
    const box = this.box();
    if (!box) return [];
    const items = this.store.itemsByKey();
    const colors = this.store.colorIndex();
    const counts = new Map<string, number>();
    box.placements.forEach((p) => counts.set(p.itemId, (counts.get(p.itemId) ?? 0) + 1));
    return [...counts].map(([key, count]) => {
      const index = colors.get(key) ?? 0;
      const color = productColor(index);
      return { key, number: index + 1, name: items.get(key)?.name ?? key, color, text: textOn(color), count };
    });
  });

  protected readonly units = computed(() => {
    const box = this.box();
    if (!box) return [];
    const items = this.store.itemsByKey();
    const colors = this.store.colorIndex();
    return box.placements.map((p) => {
      const index = colors.get(p.itemId) ?? 0;
      return {
        placement: p,
        name: items.get(p.itemId)?.name ?? p.itemId,
        number: index + 1,
        color: productColor(index),
      };
    });
  });

  protected readonly lastPlaced = computed(() => {
    const step = this.step();
    const unit = this.units()[step - 1];
    return unit ? this.t.stepNow(unit.name, unit.placement.unit) : this.t.stepEmpty;
  });

  protected readonly cm = formatCm;

  constructor() {
    const destroyRef = inject(DestroyRef);

    afterNextRender(() => {
      this.renderer = new SceneRenderer(this.canvas().nativeElement, this.sceneColors(), this.reducedMotion);
      const observer = new ResizeObserver(([entry]) =>
        this.renderer?.resize(entry.contentRect.width, entry.contentRect.height),
      );
      observer.observe(this.stage().nativeElement);
      destroyRef.onDestroy(() => observer.disconnect());
      this.redraw();
    });
    destroyRef.onDestroy(() => {
      this.stop();
      this.renderer?.dispose();
    });

    // A new packing or another box: draw it complete.
    effect(() => {
      this.units();
      this.boxRow();
      untracked(() => {
        this.stop();
        this.step.set(this.total());
        this.redraw();
      });
    });

    // Fewer boxes than before: keep the selection inside the list.
    effect(() => {
      const count = this.packed().length;
      if (untracked(this.selected) >= count) this.selected.set(Math.max(0, count - 1));
    });

    effect(() => {
      const step = this.step();
      untracked(() => {
        this.renderer?.setVisible(step, this.animateNext);
        this.animateNext = false;
      });
    });

    effect(() => {
      this.theme.theme();
      untracked(() => this.renderer?.setColors(this.sceneColors()));
    });
  }

  protected selectBox(index: number) {
    this.selected.set(index);
  }

  protected onTabKey(event: KeyboardEvent, index: number) {
    const count = this.packed().length;
    const next =
      event.key === 'ArrowRight' ? (index + 1) % count : event.key === 'ArrowLeft' ? (index - 1 + count) % count : -1;
    if (next < 0) return;
    event.preventDefault();
    this.selected.set(next);
    const tabs = (event.currentTarget as HTMLElement).parentElement?.querySelectorAll<HTMLElement>('[role=tab]');
    tabs?.[next]?.focus();
  }

  protected onCanvasKey(event: KeyboardEvent) {
    if (this.renderer?.nudge(event.key)) event.preventDefault();
  }

  protected setStep(value: number) {
    this.stop();
    this.animateNext = value === this.step() + 1;
    this.step.set(value);
  }

  protected togglePlay() {
    if (this.playing()) {
      this.stop();
      return;
    }
    if (this.step() >= this.total()) this.step.set(0);
    this.playing.set(true);
    this.timer = setInterval(() => {
      if (this.step() >= this.total()) {
        this.stop();
        return;
      }
      this.animateNext = true;
      this.step.update((s) => s + 1);
    }, STEP_MS);
  }

  protected restart() {
    this.stop();
    this.step.set(0);
  }

  private stop() {
    clearInterval(this.timer);
    this.timer = undefined;
    this.playing.set(false);
  }

  private redraw() {
    const row = this.boxRow();
    const box = this.box();
    if (!this.renderer || !row || !box) return;
    const units: SceneUnit[] = this.units().map((u) => ({
      x: u.placement.x,
      y: u.placement.y,
      z: u.placement.z,
      l: u.placement.size.lengthMm,
      w: u.placement.size.widthMm,
      h: u.placement.size.heightMm,
      color: u.color,
      label: String(u.number),
    }));
    const inner = { l: Math.round(row.inner[0] * 10), w: Math.round(row.inner[1] * 10), h: Math.round(row.inner[2] * 10) };
    this.renderer.show(inner, units, this.step());
  }

  private sceneColors() {
    const style = getComputedStyle(document.documentElement);
    const read = (name: string) => style.getPropertyValue(name).trim();
    return { background: read('--scene-bg'), line: read('--label'), floor: read('--line') };
  }
}
