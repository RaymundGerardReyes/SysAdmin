import { Badge, type BadgeTone } from '@/components/ui/badge';
import { formatLocalDateTime } from '@/lib/utils/dates';
import type { UserSessionSummaryDto } from '../api/users.client';
import {
  describeDevice,
  describeLocation,
  describeSessionEnd,
  getSessionState,
  type SessionState
} from '../session-presentation';

const STATE_BADGES: Readonly<Record<SessionState, { label: string; tone: BadgeTone }>> = {
  'signed-in': { label: 'Signed in', tone: 'success' },
  'signed-out': { label: 'Signed out', tone: 'neutral' },
  'timed-out': { label: 'Timed out', tone: 'neutral' },
  ended: { label: 'Access ended', tone: 'warning' }
};

function SessionList({ sessions, label }: { readonly sessions: ReadonlyArray<UserSessionSummaryDto>; readonly label: string }) {
  return (
    <ul aria-label={label} className="grid list-none gap-2 p-0">
      {sessions.map((session) => {
        const badge = STATE_BADGES[getSessionState(session)];
        return (
          <li key={session.sessionId} className="rounded-lg border border-border-subtle p-3 text-sm">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <strong>{describeDevice(session.userAgent)}</strong>
              <Badge tone={badge.tone}>{badge.label}</Badge>
            </div>
            <p className="mt-1">Signed in <time dateTime={session.issuedAtUtc}>{formatLocalDateTime(session.issuedAtUtc)}</time></p>
            <p className="text-text-muted">{describeSessionEnd(session)}</p>
            <p className="text-xs text-text-muted">{describeLocation(session.clientIpAddress)}</p>
          </li>
        );
      })}
    </ul>
  );
}

export function UserSessionsPanel({ sessions }: { readonly sessions: ReadonlyArray<UserSessionSummaryDto> }) {
  const newestFirst = [...sessions].sort((a, b) => Date.parse(b.issuedAtUtc) - Date.parse(a.issuedAtUtc));
  const current = newestFirst.filter((s) => s.isActive);
  const past = newestFirst.filter((s) => !s.isActive);

  return (
    <section aria-labelledby="drawer-sessions-heading" className="grid gap-3">
      <div>
        <h3 id="drawer-sessions-heading" className="font-semibold">Sign-in activity</h3>
        <p className="mt-1 text-sm text-text-muted">
          {current.length === 0
            ? 'Not signed in right now.'
            : `Signed in now in ${current.length} ${current.length === 1 ? 'place' : 'places'}.`}{' '}
          Everyone is signed out automatically after a time limit, so older entries are normal.
        </p>
      </div>
      {current.length > 0 && <SessionList sessions={current} label="Signed in now" />}
      {past.length > 0 && (
        <details>
          <summary className="min-h-11 cursor-pointer content-center text-sm font-semibold">Past sign-ins ({past.length})</summary>
          <div className="mt-2 max-h-96 overflow-y-auto"><SessionList sessions={past} label="Past sign-ins" /></div>
        </details>
      )}
    </section>
  );
}
