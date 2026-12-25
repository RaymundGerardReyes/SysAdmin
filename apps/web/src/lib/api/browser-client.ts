import { createIdempotencyKey } from './idempotency';
import { translateProblemDetails, type TranslatedUiError } from './error-translator';

export class ApiClientError extends Error {
  readonly translated: TranslatedUiError;

  constructor(translated: TranslatedUiError) {
    super(translated.summary);
    this.name = 'ApiClientError';
    this.translated = translated;
  }
}

export interface BrowserRequestOptions extends Omit<RequestInit, 'body'> {
  readonly body?: unknown;
  readonly idempotencyPrefix?: string;
  readonly idempotencyKey?: string;
}

export async function browserApiFetch<TResponse>(
  path: string,
  options: BrowserRequestOptions = {}
): Promise<TResponse> {
  const method = (options.method ?? 'GET').toUpperCase();
  const headers = new Headers(options.headers);
  headers.set('Accept', 'application/json, application/problem+json');

  if (options.body !== undefined) {
    headers.set('Content-Type', 'application/json');
  }

  if (method !== 'GET' && method !== 'HEAD') {
    const idem = options.idempotencyKey ?? createIdempotencyKey(options.idempotencyPrefix ?? method);
    headers.set('Idempotency-Key', idem);
  }

  const response = await fetch(path, {
    ...options,
    method,
    headers,
    cache: options.cache ?? 'no-store',
    credentials: 'same-origin',
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined
  });

  if (!response.ok) {
    let payload: unknown = null;
    try {
      payload = await response.json();
    } catch {
      payload = { status: response.status, detail: response.statusText };
    }
    throw new ApiClientError(translateProblemDetails(payload, response.status));
  }

  if (response.status === 204) {
    return undefined as TResponse;
  }

  return (await response.json()) as TResponse;
}
