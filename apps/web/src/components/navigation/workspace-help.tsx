'use client';

import Image from 'next/image';
import { useState } from 'react';
import help from '@/assets/workspace/CircleHelp.svg';
import { Dialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';

export function WorkspaceHelp() {
  const [open, setOpen] = useState(false);
  return (
    <div className="mt-auto">
      <button type="button" className="flex min-h-11 cursor-pointer items-center gap-3 px-2 text-sm"
        onClick={() => setOpen(true)}>
        <Image src={help} alt="" width={17} height={17} unoptimized />Help &amp; system guide
      </button>
      {open && <Dialog open title="Help & system guide" onClose={() => setOpen(false)}>
        <div className="grid gap-4 text-sm [--brand-accent:var(--eq-brand-purple)]">
          <p>Your role decides which menu items you see.</p>
          <div>
            <h3 className="font-semibold">Give someone access to a tool</h3>
            <ol className="mt-1 list-decimal pl-5">
              <li>Open Services &amp; logins and choose the tool, such as Canva.</li>
              <li>Under Logins, add the email and password, then choose Confirm login.</li>
              <li>Under People with access, choose Give people access.</li>
              <li>Choose Send login to give the employee a private, one-time link.</li>
            </ol>
          </div>
          <p>Services &amp; logins is about who can sign in. Subscriptions is about what each tool costs and when it is due.</p>
          <p>Clear filters to return to all loaded records. On small screens, choose More details to see secondary fields.</p>
          <p>Employees and EduQuest users are separate. Adding an employee does not grant sign-in access.</p>
          <p>Review amounts and dates before recording a payment. You can correct an entry by posting a void.</p>
          <Button onClick={() => setOpen(false)}>Close guide</Button>
        </div>
      </Dialog>}
    </div>
  );
}
