import { describe, expect, it, vi } from 'vitest';
import { postEvents } from './eventStream.js';

const encoder = new TextEncoder();

function streamed(chunks, init) {
  const body = new ReadableStream({
    start(controller) {
      chunks.forEach((chunk) =>
        controller.enqueue(typeof chunk === 'string' ? encoder.encode(chunk) : chunk),
      );
      controller.close();
      init?.signal?.addEventListener('abort', () => {});
    },
  });
  return new Response(body, { status: 200, headers: { 'content-type': 'text/event-stream' } });
}

async function collect(response, options) {
  const events = [];
  vi.stubGlobal(
    'fetch',
    vi.fn(async () => response),
  );
  await postEvents(
    '/api/conversations',
    { question: 'oi' },
    {
      ...options,
      onEvent: (name, data) => events.push([name, data]),
    },
  );
  return events;
}

describe('postEvents', () => {
  it('sends the body with the protection header', async () => {
    await collect(streamed(['event: done\ndata: {}\n\n']));

    const [url, init] = fetch.mock.calls[0];
    expect(url).toBe('/api/conversations');
    expect(init.method).toBe('POST');
    expect(init.headers['X-Requested-With']).toBe('QueryAI');
    expect(init.headers.Accept).toBe('text/event-stream');
    expect(JSON.parse(init.body)).toEqual({ question: 'oi' });
  });

  it('assembles events split between chunks, including multibyte characters', async () => {
    const bytes = encoder.encode('event: explanation\r\ndata: {"text":"São 3"}\r\n\r\n');
    const chunks = Array.from(bytes, (byte) => new Uint8Array([byte]));

    const events = await collect(streamed([...chunks, 'event: done\ndata: {"a":1}\n\n']));

    expect(events).toEqual([
      ['explanation', { text: 'São 3' }],
      ['done', { a: 1 }],
    ]);
  });

  it('reads several events in one chunk, ignoring comments', async () => {
    const events = await collect(
      streamed([
        ': ping\n\nevent: started\ndata: {"id":1}\n\nevent: failed\ndata: {"code":"x"}\n\n',
      ]),
    );

    expect(events.map(([name]) => name)).toEqual(['started', 'failed']);
  });

  it('reports a stream that ends without a final event', async () => {
    await expect(collect(streamed(['event: started\ndata: {}\n\n']))).rejects.toMatchObject({
      code: 'stream_interrupted',
    });
  });

  it('reports an ordinary error before the stream', async () => {
    const response = new Response(
      JSON.stringify({ title: 'Conversa não encontrada.', code: 'conversation_not_found' }),
      { status: 404, headers: { 'content-type': 'application/problem+json' } },
    );

    await expect(collect(response)).rejects.toMatchObject({
      status: 404,
      code: 'conversation_not_found',
      title: 'Conversa não encontrada.',
    });
  });

  it('keeps the abort as an abort', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => {
        throw new DOMException('Aborted', 'AbortError');
      }),
    );

    await expect(postEvents('/x', {}, { onEvent: () => {} })).rejects.toMatchObject({
      name: 'AbortError',
    });
  });
});
