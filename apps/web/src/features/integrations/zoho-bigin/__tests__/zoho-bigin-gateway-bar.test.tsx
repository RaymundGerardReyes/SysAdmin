import { render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { ZohoBiginGatewayBar } from '../components/zoho-bigin-gateway-bar';
import type { ZohoBiginStatus } from '../api/zoho-bigin.types';

const baseStatus: ZohoBiginStatus = {
  isEnabled: true,
  isConnected: false,
  status: 'NotConnected',
  dataCenter: 'Us',
  orgName: null,
  orgTimeZone: 'Asia/Manila',
  licenseEdition: null,
  connectedZohoEmail: null,
  connectedProfileName: null,
  isAdminProfile: false,
  supportsIfModifiedSince: false,
  grantedScopes: [],
  connectedAtUtc: null,
  lastPreflightAtUtc: null,
  lastActivitySyncAtUtc: null,
  lastDeletedSyncAtUtc: null,
  lastCountReconcileAtUtc: null,
  lastErrorCode: null,
  lastErrorMessage: null,
  cachedTasksCount: 0,
  cachedEventsCount: 0,
  cachedCallsCount: 0,
  cachedNotesCount: 0,
  auditEventsCount: 0,
  pipelinesCacheCount: 0,
  contactsCacheCount: 0,
  preflightSummaryJson: null,
  lastSyncSummaryJson: null,
  oAuthRedirectConfigured: false,
  requiredReadScopes: ['ZohoBigin.modules.tasks.READ']
};

describe('ZohoBiginGatewayBar', () => {
  it('renders explicit disabled configuration notice when feature flag is off', () => {
    render(
      <ZohoBiginGatewayBar
        status={{ ...baseStatus, isEnabled: false, status: 'Disabled' }}
        loading={false}
        onRefreshStatus={vi.fn()}
      />
    );
    expect(screen.getByText(/Integrations__ZohoBigin__Enabled=true/i)).toBeTruthy();
    expect(screen.getByText('Disabled')).toBeTruthy();
  });

  it('renders Connect CTA when enabled and disconnected', () => {
    render(
      <ZohoBiginGatewayBar status={baseStatus} loading={false} onRefreshStatus={vi.fn()} />
    );
    expect(screen.getByRole('button', { name: /Connect Zoho Bigin/i })).toBeTruthy();
  });

  it('renders connected counts, Admin badge, Sync Now, and compliance disclosure', () => {
    render(
      <ZohoBiginGatewayBar
        status={{
          ...baseStatus,
          isConnected: true,
          status: 'Connected',
          orgName: 'EduQuest Org',
          isAdminProfile: true,
          cachedTasksCount: 14,
          cachedEventsCount: 6,
          cachedCallsCount: 22,
          auditEventsCount: 95
        }}
        loading={false}
        onRefreshStatus={vi.fn()}
      />
    );
    expect(screen.getByText(/Admin Verified/i)).toBeTruthy();
    expect(screen.getByRole('button', { name: /Sync Now/i })).toBeTruthy();
    expect(screen.getByText(/GET-Only Audit Compliance Boundaries/i)).toBeTruthy();
    expect(screen.getByText(/95 rows/i)).toBeTruthy();
  });
});
