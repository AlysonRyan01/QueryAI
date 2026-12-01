import { ApiError, apiErrorFrom, CSRF_HEADER, CSRF_VALUE, NETWORK_ERROR } from './httpClient.js';

const FINAL_EVENTS = new Set(['done', 'failed']);

const INTERRUPTED = {
  status: 0,
  code: 'stream_interrupted',
  title: 'A resposta foi interrompida.',
};

function parseEvent(block) {
  let name = null;
  const data = [];
  for (const line of block.split(/\r?\n/)) {
    if (line.startsWith('event:')) name = line.slice(6).trim();
    else if (line.startsWith('data:')) data.push(line.slice(5).trimStart());
  }
  return name ? { name, data: JSON.parse(data.join('\n')) } : null;
}

const isAbort = (error, signal) => signal?.aborted || error?.name === 'AbortError';

const abortError = () => new DOMException('Aborted', 'AbortError');

export async function postEvents(path, body, { signal, onEvent }) {
  let response;
  try {
    response = await fetch(path, {
      method: 'POST',
      headers: {
        Accept: 'text/event-stream',
        'Content-Type': 'application/json',
        [CSRF_HEADER]: CSRF_VALUE,
      },
      body: JSON.stringify(body),
      credentials: 'same-origin',
      signal,
    });
  } catch (error) {
    if (isAbort(error, signal)) throw abortError();
    throw new ApiError(NETWORK_ERROR);
  }

  if (!response.ok) throw await apiErrorFrom(response);

  let finished = false;
  try {
    const reader = response.body.getReader();
    const decoder = new TextDecoder();
    let buffer = '';
    for (;;) {
      const { value, done } = await reader.read();
      if (done) break;
      buffer += decoder.decode(value, { stream: true });
      const blocks = buffer.split(/\r?\n\r?\n/);
      buffer = blocks.pop();
      for (const event of blocks.map(parseEvent).filter(Boolean)) {
        finished = finished || FINAL_EVENTS.has(event.name);
        onEvent(event.name, event.data);
      }
    }
  } catch (error) {
    if (isAbort(error, signal)) throw abortError();
    throw new ApiError(INTERRUPTED);
  }

  if (signal?.aborted) throw abortError();
  if (!finished) throw new ApiError(INTERRUPTED);
}
