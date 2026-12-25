'use client';

import { useEffect, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Select } from '@/components/ui/select';
import { listGoogleChatSpaces, type GoogleChatSpace } from '@/features/integrations/google-chat/api/google-chat-inbox.client';
import { upsertEmployeeChatIdentity } from '../api/credential-releases.client';

export interface EmployeeChatSpaceLinkerProps {
  readonly employeeId: string;
  readonly employeeFullName: string;
  readonly onLinked: (spaceLabel: string) => void;
}

export function EmployeeChatSpaceLinker({
  employeeId,
  employeeFullName,
  onLinked
}: EmployeeChatSpaceLinkerProps) {
  const [spaces, setSpaces] = useState<readonly GoogleChatSpace[]>([]);
  const [selectedSpaceName, setSelectedSpaceName] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    setIsLoading(true);
    setErrorMessage(null);

    listGoogleChatSpaces(25)
      .then((page) => {
        if (!active) return;
        const linkable = page.spaces.filter(
          (s) => Boolean(s.counterpartyUserResourceName) && s.spaceName.startsWith('spaces/')
        );
        setSpaces(linkable);
        if (linkable.length > 0) {
          setSelectedSpaceName(linkable[0].spaceName);
        }
      })
      .catch(() => {
        if (!active) return;
        setErrorMessage('Connect your Personal Google Chat widget (bottom-right) to load DM spaces.');
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });

    return () => {
      active = false;
    };
  }, [employeeId]);

  const handleSaveLink = async () => {
    const chosen = spaces.find((s) => s.spaceName === selectedSpaceName);
    if (!chosen || !chosen.counterpartyUserResourceName) return;

    setIsSaving(true);
    setErrorMessage(null);
    setStatusMessage(null);

    try {
      await upsertEmployeeChatIdentity(employeeId, {
        googleChatUserResourceName: chosen.counterpartyUserResourceName,
        directMessageSpaceName: chosen.spaceName,
        resolutionSource: 'ManualSpaceLink'
      });
      setStatusMessage(`Linked ${employeeFullName} to "${chosen.displayName}". Re-issue to send now.`);
      onLinked(chosen.displayName);
    } catch (err) {
      setErrorMessage(err instanceof Error ? err.message : 'Unable to save Google Chat DM mapping.');
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <div
      data-testid="employee-chat-space-linker"
      style={{
        display: 'grid',
        gap: '0.5rem',
        padding: '0.75rem',
        marginBlockEnd: '1rem',
        borderRadius: '0.5rem',
        border: '1px solid var(--border-subtle, #cbd5e1)',
        backgroundColor: 'var(--surface-muted, #f8fafc)'
      }}
    >
      <p style={{ margin: 0, fontSize: '0.8125rem', fontWeight: 600 }}>
        Link Google Chat DM Space for {employeeFullName}
      </p>
      <p style={{ margin: 0, fontSize: '0.75rem', color: 'var(--text-muted)' }}>
        Pick an existing DM from your connected Google Chat Inbox to cache the recipient&apos;s user ID and DM space.
      </p>

      {isLoading ? (
        <p style={{ margin: 0, fontSize: '0.8125rem', color: 'var(--text-muted)' }}>Loading your Google Chat DM spaces...</p>
      ) : spaces.length > 0 ? (
        <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>
          <div style={{ flex: 1, minWidth: '14rem' }}>
            <Select
              aria-label={`Google Chat DM space for ${employeeFullName}`}
              value={selectedSpaceName}
              options={spaces.map((s) => ({
                value: s.spaceName,
                label: `${s.displayName} (${s.spaceName})`
              }))}
              onChange={(e) => setSelectedSpaceName(e.target.value)}
            />
          </div>
          <Button type="button" variant="primary" disabled={isSaving || !selectedSpaceName} onClick={() => void handleSaveLink()}>
            {isSaving ? 'Linking...' : 'Save DM Link'}
          </Button>
        </div>
      ) : !errorMessage ? (
        <p style={{ margin: 0, fontSize: '0.8125rem', color: 'var(--text-muted)' }}>
          No DM spaces with a numeric counterparty ID were found yet. Start a direct message in Google Chat first, then reload.
        </p>
      ) : null}

      {statusMessage ? (
        <p role="status" style={{ margin: 0, fontSize: '0.8125rem', color: 'var(--status-success, #15803d)' }}>
          {statusMessage}
        </p>
      ) : null}
      {errorMessage ? (
        <p role="alert" style={{ margin: 0, fontSize: '0.8125rem', color: 'var(--status-danger, #b91c1c)' }}>
          {errorMessage}
        </p>
      ) : null}
    </div>
  );
}
