/// <reference lib="webworker" />
// Runs the .NET engine (WebAssembly) off the main thread so the page never freezes while packing.

import type { FromWorker, ToWorker } from './engine.messages';

interface EngineExports {
  Pack(json: string): string;
}

// A one-unit order run once after loading, so the first real request does not pay for warming up.
const WARM_UP = JSON.stringify({
  items: [{ id: 'a', name: 'a', size: { lengthMm: 10, widthMm: 10, heightMm: 10 }, weightGrams: 1 }],
  boxes: [
    {
      id: 'b',
      name: 'b',
      inner: { lengthMm: 20, widthMm: 20, heightMm: 20 },
      outer: { lengthMm: 20, widthMm: 20, heightMm: 20 },
    },
  ],
  carrier: { id: 'c', name: 'c' },
});

let engine: Promise<EngineExports> | undefined;

const post = (message: FromWorker) => postMessage(message);

async function load(baseUrl: string): Promise<EngineExports> {
  const url = new URL('engine/dotnet.js', baseUrl).href;
  const { dotnet } = await import(/* @vite-ignore */ url);
  const runtime = await dotnet.create();
  const assembly = await runtime.getAssemblyExports('Pakt.Engine.Wasm');
  const exports: EngineExports = assembly.Pakt.Engine.Wasm.Exports;
  exports.Pack(WARM_UP);
  return exports;
}

addEventListener('message', async ({ data }: MessageEvent<ToWorker>) => {
  if (data.type === 'init') {
    const start = performance.now();
    engine = load(data.baseUrl);
    try {
      await engine;
      post({ type: 'ready', loadMs: performance.now() - start });
    } catch (e) {
      post({ type: 'failed', message: e instanceof Error ? e.message : String(e) });
    }
    return;
  }

  if (!engine) {
    return;
  }

  const exports = await engine;
  const start = performance.now();
  const json = exports.Pack(data.request);
  post({ type: 'packed', id: data.id, json, ms: performance.now() - start });
});
