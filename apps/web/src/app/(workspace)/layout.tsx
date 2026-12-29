import { InboxProvider } from '@/components/navigation/unread-count';
import type { ReactNode } from 'react';
import { redirect } from 'next/navigation';
import { resolveServerSession } from '@/lib/auth/session.server';
import { WorkspaceSidebar } from '@/components/navigation/workspace-sidebar';
import { TopCommandBar } from '@/components/navigation/top-command-bar';
import { FloatingGoogleChatWidget } from '@/components/navigation/floating-google-chat-widget';

export default async function WorkspaceLayout({ children }: { readonly children: ReactNode }) {
  const session = await resolveServerSession();
  if (!session) {
    redirect('/login');
  }

  return (
    <InboxProvider>
      <div className="eq-workspace-grid">
        <WorkspaceSidebar session={session} />
        <div className="flex min-w-0 flex-col bg-surface-canvas">
          <TopCommandBar session={session} />
          <main id="main-content" className="eq-workspace-main flex-1" tabIndex={-1}>
            {children}
          </main>
          <FloatingGoogleChatWidget
            userDisplayName={session.displayName}
            googleClientId={
              process.env.NEXT_PUBLIC_GOOGLE_CHAT_CLIENT_ID ||
              process.env.NEXT_PUBLIC_GOOGLE_CLIENT_ID ||
              ''
            }
          />
        </div>
      </div>
    </InboxProvider>
  );
}
