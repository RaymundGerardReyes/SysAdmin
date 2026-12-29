import { Badge, type BadgeTone } from '@/components/ui/badge';
import type { ReleaseReadiness, StageState } from './release-readiness';

const STATE_TONE: Record<StageState, BadgeTone> = {
  done: 'success', attention: 'warning', blocked: 'danger', waiting: 'neutral', unknown: 'warning'
};

export function LiveReadinessPanel({ readiness }: { readonly readiness: ReleaseReadiness }) {
  const { headline, tone, stages, next } = readiness;
  return (
    <section className="eq-panel eq-readiness" aria-labelledby="live-readiness-heading">
      <div className="eq-readiness-summary" data-tone={tone}>
        <div className="min-w-0">
          <h2 id="live-readiness-heading">{headline}</h2>
          <p className="mt-1">Next: {next.title}. {next.detail}</p>
        </div>
        <a href={next.action.href} className="eq-btn eq-btn-primary no-underline">{next.action.label}</a>
      </div>
      <ol className="eq-stages" aria-label="Path to live cutover">
        {stages.map((stage, index) => (
          <li key={stage.id} className="eq-stage" data-state={stage.state}
            aria-current={stage.id === next.id ? 'step' : undefined}>
            <span className="eq-stage-number" aria-hidden="true">{index + 1}</span>
            <div className="min-w-0">
              <h3 className="font-semibold">{stage.title}</h3>
              <Badge tone={STATE_TONE[stage.state]} className="my-1.5">{stage.label}</Badge>
              <p className="text-xs text-text-muted">{stage.detail}</p>
            </div>
          </li>
        ))}
      </ol>
    </section>
  );
}
