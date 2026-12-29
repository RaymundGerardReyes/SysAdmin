import { formatLocalDateTime } from '@/lib/utils/dates';
import type { UserSessionSummaryDto } from './api/users.client';

export type SessionState = 'signed-in' | 'signed-out' | 'ended' | 'timed-out';

const SELF_SIGN_OUT = 'user self sign-out';

/** A sign-in that reached its time limit has no revocation time: it timed out, nobody revoked it. */
export function getSessionState(session: UserSessionSummaryDto): SessionState {
  if (session.isActive) return 'signed-in';
  if (!session.revokedAtUtc) return 'timed-out';
  return session.revocationReason?.trim().toLowerCase() === SELF_SIGN_OUT ? 'signed-out' : 'ended';
}

export function describeSessionEnd(session: UserSessionSummaryDto, timeZone?: string): string {
  switch (getSessionState(session)) {
    case 'signed-in':
      return `Stays signed in until ${formatLocalDateTime(session.expiresAtUtc, timeZone)}, unless they sign out first.`;
    case 'signed-out':
      return `Signed out by the user on ${formatLocalDateTime(session.revokedAtUtc, timeZone)}.`;
    case 'timed-out':
      return `Signed out automatically at the time limit, ${formatLocalDateTime(session.expiresAtUtc, timeZone)}.`;
    default:
      return `Access ended on ${formatLocalDateTime(session.revokedAtUtc, timeZone)}.${
        session.revocationReason ? ` Reason: ${session.revocationReason}` : ''}`;
  }
}

// Order matters: Edge and Opera also say "Chrome", and Android also says "Linux".
const BROWSERS: ReadonlyArray<readonly [RegExp, string]> = [
  [/Edg/, 'Edge'], [/OPR\//, 'Opera'], [/Firefox|FxiOS/, 'Firefox'], [/Chrome|CriOS/, 'Chrome'], [/Safari/, 'Safari']
];
const DEVICES: ReadonlyArray<readonly [RegExp, string]> = [
  [/iPhone/, 'iPhone'], [/iPad/, 'iPad'], [/Android/, 'Android'], [/Windows/, 'Windows'], [/Mac OS X|Macintosh/, 'Mac'],
  [/Linux/, 'Linux']
];

export function describeDevice(userAgent: string | null | undefined): string {
  const find = (list: typeof BROWSERS) => list.find(([pattern]) => pattern.test(userAgent ?? ''))?.[1];
  const browser = find(BROWSERS);
  const device = find(DEVICES);
  if (browser && device) return `${browser} on ${device}`;
  return browser ?? device ?? 'Unknown device';
}

/** 127.0.0.1 means the request reached the server from its own machine, not from a network address. */
export function describeLocation(clientIpAddress: string | null | undefined): string {
  if (!clientIpAddress) return 'Network address not recorded';
  return /^(127\.|::1$|::ffff:127\.)/.test(clientIpAddress)
    ? 'On the computer running EduQuest'
    : `Network address ${clientIpAddress}`;
}
