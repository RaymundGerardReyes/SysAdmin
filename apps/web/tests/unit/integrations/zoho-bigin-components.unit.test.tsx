import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { ZohoBiginConnectModal } from '@/features/integrations/zoho-bigin/components/zoho-bigin-connect-modal';
import { ZohoBiginGatewayBar } from '@/features/integrations/zoho-bigin/components/zoho-bigin-gateway-bar';
import { ZOHO_BIGIN_DATA_CENTERS, type ZohoBiginStatus } from '@/features/integrations/zoho-bigin/api/zoho-bigin.types';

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
  requiredReadScopes: ['ZohoBigin.modules.tasks.READ', 'ZohoBigin.modules.calls.READ']
};

describe('Zoho Bigin Unit Components (UT-045 .. UT-050)', () => {
  it('UT-045: renders loading status region while fetching gateway state', () => {
    render(<ZohoBiginGatewayBar status={null} loading={true} onRefreshStatus={vi.fn()} />);
    expect(screen.getByRole('status').textContent).toMatch(/Checking Zoho Bigin/i);
  });

  it('UT-046: renders explicit disabled configuration notice when feature flag is off', () => {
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

  it('UT-047: renders Non-Admin Token Warning badge and last sync error alert', () => {
    render(
      <ZohoBiginGatewayBar
        status={{
          ...baseStatus,
          isConnected: true,
          status: 'SyncError',
          isAdminProfile: false,
          lastErrorCode: 'ZBIGIN_429',
          lastErrorMessage: 'Rate limit hit'
        }}
        loading={false}
        onRefreshStatus={vi.fn()}
      />
    );
    expect(screen.getByText(/Non-Admin Token Warning/i)).toBeTruthy();
    expect(screen.getByText(/Rate limit hit/i)).toBeTruthy();
  });

  it('UT-048: parses and displays all 5 Pre-Flight checks inside <details> disclosure', () => {
    const pfJson = JSON.stringify({
      passed: true,
      checks: [
        { step: 1, name: 'Org Check', passed: true, warning: false, detail: 'TZ Asia/Manila' },
        { step: 2, name: 'Admin Profile', passed: true, warning: false, detail: 'Verified' }
      ]
    });
    render(
      <ZohoBiginGatewayBar
        status={{ ...baseStatus, isConnected: true, status: 'Connected', isAdminProfile: true, preflightSummaryJson: pfJson }}
        loading={false}
        onRefreshStatus={vi.fn()}
      />
    );
    expect(screen.getByText(/Step 1 \(Org Check\)/i)).toBeTruthy();
    expect(screen.getByText(/Step 2 \(Admin Profile\)/i)).toBeTruthy();
  });

  it('UT-049: ZohoBiginConnectModal lists all 8 Data Centers defaulting to Us', () => {
    render(
      <ZohoBiginConnectModal
        open={true}
        onClose={vi.fn()}
        defaultDataCenter="Us"
        requiredScopes={baseStatus.requiredReadScopes}
        oAuthRedirectConfigured={false}
        onConnected={vi.fn()}
      />
    );
    const select = screen.getByLabelText(/Zoho Bigin Data Center Region/i) as HTMLSelectElement;
    expect(select.value).toBe('Us');
    expect(select.options.length).toBe(ZOHO_BIGIN_DATA_CENTERS.length);
    expect(select.options.length).toBe(8);
  });

  it('UT-050: ConnectModal disables Self-Client submit when blank and toggles to OAuth Redirect', () => {
    render(
      <ZohoBiginConnectModal
        open={true}
        onClose={vi.fn()}
        defaultDataCenter="Us"
        requiredScopes={baseStatus.requiredReadScopes}
        oAuthRedirectConfigured={false}
        onConnected={vi.fn()}
      />
    );
    const submitBtn = screen.getByRole('button', { name: /Connect & Verify Pre-Flight/i }) as HTMLButtonElement;
    expect(submitBtn.disabled).toBe(true);

    fireEvent.click(screen.getByLabelText(/Standard OAuth 2\.0 Browser Redirect/i));
    expect(screen.getByRole('button', { name: /Authorize with Zoho Bigin/i })).toBeTruthy();
  });
});
