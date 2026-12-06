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
    <div className="eq-workspace-grid">
      <WorkspaceSidebar session={session} />
      <div style={{ display: 'flex', flexDirection: 'column', minInlineSize: 0 }}>
        <TopCommandBar session={session} />
        <main id="main-content" style={{ padding: '1.5rem 1.5rem 5rem', flex: 1 }}>
          {children}
        </main>
        <FloatingGoogleChatWidget
          userDisplayName={session.displayName}
          googleClientId={process.env.NEXT_PUBLIC_GOOGLE_CLIENT_ID ?? ''}
        />
      </div>
    </div>
  );
}
