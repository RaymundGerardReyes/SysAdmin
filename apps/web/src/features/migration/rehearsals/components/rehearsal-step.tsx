import type { ReactNode } from 'react';
import { Badge, type BadgeTone } from '@/components/ui/badge';
import { countDifference, type RehearsalInputs } from '../cutover-policy';

export function RehearsalStep({ id, step, title, description, status, children }: {
  readonly id?: string;
  readonly step: number;
  readonly title: string;
  readonly description: string;
  readonly status?: { readonly label: string; readonly tone: BadgeTone };
  readonly children: ReactNode;
}) {
  return (
    <section id={id} className="eq-step" aria-label={`Step ${step}: ${title}`}>
      <div className="mb-4 flex flex-wrap items-start justify-between gap-2">
        <div className="flex min-w-0 items-start gap-3">
          <span className="eq-stage-number" aria-hidden="true">{step}</span>
          <div className="min-w-0">
            <h3 className="text-base font-semibold">{title}</h3>
            <p className="text-text-muted">{description}</p>
          </div>
        </div>
        {status && <Badge tone={status.tone}>{status.label}</Badge>}
      </div>
      {children}
    </section>
  );
}

export function RowBalance({ inputs }: { readonly inputs: RehearsalInputs }) {
  const difference = countDifference(inputs);
  const tone = difference === null ? 'neutral' : difference === 0 ? 'success' : 'danger';
  const message = difference === null
    ? 'Enter all four counts to check that every row is accounted for.'
    : difference === 0
      ? 'Every source row is accounted for.'
      : difference > 0
        ? `${difference} source row${difference === 1 ? ' is' : 's are'} unaccounted for. This rehearsal will be recorded as failed.`
        : `${-difference} more row${difference === -1 ? '' : 's'} accounted for than the source holds. This rehearsal will be recorded as failed.`;
  const shown = (value: string) => value.trim() || '–';
  return (
    <div className="eq-balance" data-tone={tone} role="status">
      <p className="eq-balance-equation">
        <span><b>{shown(inputs.sourceRowCount)}</b> source</span> =
        <span><b>{shown(inputs.stagedValidCount)}</b> staged</span> +
        <span><b>{shown(inputs.quarantinedCount)}</b> quarantined</span> +
        <span><b>{shown(inputs.emptyCount)}</b> empty</span>
      </p>
      <p>{message}</p>
    </div>
  );
}
