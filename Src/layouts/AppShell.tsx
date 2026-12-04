import type { ReactNode } from 'react';
import { DynamicSidebar } from './DynamicSidebar';
import { TopContextBar } from './TopContextBar';

export function AppShell({ children }: { children: ReactNode }) {
  return (
    <div className="flex min-h-screen flex-col bg-slate-50">
      <TopContextBar />
      <div className="flex flex-1">
        <DynamicSidebar />
        <main className="flex-1 overflow-y-auto p-5">{children}</main>
      </div>
    </div>
  );
}
