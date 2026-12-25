import type { TranslatedUiError } from '@/lib/api/error-translator';
import { AlertBanner } from '@/components/ui/alert-banner';

export interface UnderstandableErrorSummaryProps {
  readonly error: TranslatedUiError | null | undefined;
}

export function UnderstandableErrorSummary({ error }: UnderstandableErrorSummaryProps) {
  if (!error) return null;

  const fieldEntries = Object.entries(error.fieldErrors ?? {});

  return (
    <AlertBanner tone="danger" role="alert" title={`${error.summary} (${error.errorCode})`}>
      <p style={{ margin: '0 0 0.375rem' }}>{error.actionableGuidance}</p>
      {fieldEntries.length > 0 ? (
        <ul style={{ margin: '0 0 0.375rem', paddingInlineStart: '1.25rem' }}>
          {fieldEntries.map(([field, messages]) => (
            <li key={field}>
              <strong>{field}:</strong> {messages.join(' ')}
            </li>
          ))}
        </ul>
      ) : null}
      <small style={{ color: 'var(--text-muted)' }}>Correlation ID: {error.correlationId}</small>
    </AlertBanner>
  );
}
