import type { BadgeTone } from '@/components/ui/badge';
import sections from '../readiness.json';

export type Block = {
  w: number;
  bg?: string;
  px?: number;
  py?: number;
  gap?: number;
  row?: boolean;
  text?: string;
  color?: string;
  size?: number;
  children?: Block[];
};

export const PHASES = ['Scope & decisions', 'Source data & rehearsal', 'Acceptance evidence', 'Release & cutover'] as const;
export type Phase = (typeof PHASES)[number];

/** The plan was exported with fixed light colors. These map them to theme tokens so dark mode works too. */
const SURFACES: Record<string, string> = {
  '#ffffff': 'card', '#fafafb': 'muted', '#f5f5f7': 'muted', '#f0f0f3': 'muted', '#f9f5e9': 'warning',
  '#fdeded': 'danger', '#fceeee': 'danger', '#f2e8f5': 'accent', '#f7f1fa': 'accent', '#550f6e': 'brand', '#7a159d': 'brand'
};
const TEXTS: Record<string, string> = {
  '#626262': 'muted', '#686872': 'muted', '#550f6e': 'accent', '#7a159d': 'accent', '#9e2929': 'danger',
  '#a82d2d': 'danger', '#725a12': 'warning', '#855100': 'warning', '#886e19': 'warning', '#ffffff': 'inverse'
};

export const surfaceTone = (block: Block) => SURFACES[block.bg ?? ''];
export const textTone = (block: Block) => TEXTS[block.color ?? ''] ?? 'primary';

export function blockText(block: Block): string {
  return block.text || block.children?.map(blockText).join(' ') || '';
}

function firstLine(block: Block): string {
  return block.text || (block.children?.length ? firstLine(block.children[0]) : '');
}

const TITLES: Record<number, string> = {
  0: 'Simulation limits',
  1: 'Delivery scope choices',
  9: 'Quarantine and reconciliation',
  13: 'Release gates and resilience'
};

/** Statuses stated in the plan itself, repeated on the closed section so it can be scanned. */
const STATUSES: Record<number, { label: string; tone: BadgeTone }> = {
  0: { label: 'Production blocked', tone: 'danger' },
  2: { label: 'Approval pending', tone: 'warning' },
  4: { label: 'Action required', tone: 'warning' },
  6: { label: 'Dry run not executed', tone: 'neutral' },
  8: { label: 'Not executed', tone: 'neutral' },
  9: { label: '7 rows held', tone: 'warning' },
  11: { label: '0 / 14 evidenced', tone: 'warning' },
  12: { label: 'Not run', tone: 'neutral' },
  13: { label: 'Blocked', tone: 'danger' },
  14: { label: '7 approvals pending', tone: 'warning' },
  17: { label: 'Production blocked', tone: 'danger' },
  18: { label: 'Blocked', tone: 'danger' }
};

const phaseOf = (index: number): Phase =>
  index <= 4 ? PHASES[0] : index <= 10 ? PHASES[1] : index <= 12 ? PHASES[2] : PHASES[3];

export const guide = (sections as Block[]).map((block, index) => {
  const title = TITLES[index] ?? firstLine(block);
  return {
    block, title, index, phase: phaseOf(index), status: STATUSES[index],
    search: (title + ' ' + blockText(block)).toLowerCase()
  };
});
