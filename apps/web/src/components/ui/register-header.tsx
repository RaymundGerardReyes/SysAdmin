import Image from 'next/image';
import plus from '@/assets/workspace/Plus.svg';
import { Button } from './button';

export function RegisterHeader({ title, count, action, onClick }: {
  title: string; count: number; action: string; onClick: () => void;
}) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h2>{title}</h2>
        <p className="mt-1 text-text-muted" aria-live="polite">{count} {count === 1 ? 'record' : 'records'} shown</p>
      </div>
      <Button variant="primary" onClick={onClick}>
        <Image src={plus} width={16} height={16} unoptimized alt="" />{action}
      </Button>
    </div>
  );
}
