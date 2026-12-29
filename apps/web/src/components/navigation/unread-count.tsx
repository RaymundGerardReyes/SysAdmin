'use client';

import { createContext, useContext, useState, type ReactNode } from 'react';

export const InboxContext = createContext({
  count: 0,
  update: (_count: number) => {},
});

export function InboxProvider({ children }: { children: ReactNode }) {
  const [count, update] = useState(0);
  return <InboxContext.Provider value={{ count, update }}>{children}</InboxContext.Provider>;
}

export function UnreadCount() {
  const { count } = useContext(InboxContext);
  if (!count) return null;
  return <span className="ml-auto min-w-[22px] rounded-full bg-[#f4e5fb] px-1 text-center text-xs leading-[22px] text-[#5d136f]">
    {count}<span className="sr-only"> unread</span>
  </span>;
}
