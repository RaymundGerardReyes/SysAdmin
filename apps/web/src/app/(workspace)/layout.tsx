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
      <div className="flex min-w-0 flex-col">
        <TopCommandBar session={session} />
        <main id="main-content" className="mx-auto w-full max-w-[1440px] flex-1 px-4 pt-6 pb-24 sm:px-6 lg:px-8">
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
  );
}
