// Messages between the page and the engine worker.

export type ToWorker =
  | { type: 'init'; baseUrl: string }
  | { type: 'pack'; id: number; request: string };

export type FromWorker =
  | { type: 'ready'; loadMs: number }
  | { type: 'failed'; message: string }
  | { type: 'packed'; id: number; json: string; ms: number };
