import { Injectable, signal } from '@angular/core';
import type { Envelope, PackRequest, PackResult } from './engine.types';
import type { FromWorker, ToWorker } from './engine.messages';

export type EngineStatus = 'loading' | 'ready' | 'failed';

/** The engine, running in a Web Worker. Only the latest request matters; older answers are dropped. */
@Injectable({ providedIn: 'root' })
export class EngineService {
  readonly status = signal<EngineStatus>('loading');
  /** How long the last pack took inside the worker, in milliseconds. */
  readonly lastMs = signal<number | null>(null);

  private readonly worker = new Worker(new URL('./engine.worker', import.meta.url), {
    type: 'module',
  });
  private nextId = 0;
  private readonly pending = new Map<number, (envelope: Envelope<PackResult>) => void>();

  constructor() {
    this.worker.addEventListener('message', ({ data }: MessageEvent<FromWorker>) => {
      switch (data.type) {
        case 'ready':
          this.status.set('ready');
          break;
        case 'failed':
          console.error('Engine failed to load:', data.message);
          this.status.set('failed');
          break;
        case 'packed': {
          this.lastMs.set(data.ms);
          const resolve = this.pending.get(data.id);
          this.pending.delete(data.id);
          resolve?.(JSON.parse(data.json) as Envelope<PackResult>);
          break;
        }
      }
    });
    this.worker.addEventListener('error', (e) => {
      console.error('Engine worker error:', e.message);
      this.status.set('failed');
    });
    this.send({ type: 'init', baseUrl: document.baseURI });
  }

  /** Packs the request. Resolves with the engine's envelope: a result or an error message. */
  pack(request: PackRequest): Promise<Envelope<PackResult>> {
    const id = ++this.nextId;
    return new Promise((resolve) => {
      this.pending.set(id, resolve);
      this.send({ type: 'pack', id, request: JSON.stringify(request) });
    });
  }

  /** True when a newer request was sent after the one with this id. */
  isStale(id: number): boolean {
    return id < this.nextId;
  }

  get latestId(): number {
    return this.nextId;
  }

  private send(message: ToWorker) {
    this.worker.postMessage(message);
  }
}
