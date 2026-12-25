import dagre from '@dagrejs/dagre';
import type { Edge } from '@xyflow/react';
import type { OrgChartRecord, OrgFlowNode, OrgLayoutDirection } from '../types/org-chart.types';

const NODE_WIDTH = 264;
const NODE_HEIGHT = 128;

export interface OrgLayoutInput {
  readonly visibleRecords: readonly OrgChartRecord[];
  readonly direction: OrgLayoutDirection;
  readonly selectedNodeId: string | null;
  readonly directReportCounts: ReadonlyMap<string, number>;
  readonly totalDescendantCounts: ReadonlyMap<string, number>;
  readonly collapsedIds: ReadonlySet<string>;
  readonly searchMatchIds: ReadonlySet<string>;
  readonly onToggleCollapse: (nodeId: string) => void;
}

export function buildDagreOrgLayout(input: OrgLayoutInput): {
  readonly nodes: OrgFlowNode[];
  readonly edges: Edge[];
} {
  const { visibleRecords, direction, selectedNodeId } = input;
  const visibleById = new Map(visibleRecords.map((r) => [r.id, r]));
  const highlightedIds = collectPathHighlights(visibleById, selectedNodeId);

  const graph = new dagre.graphlib.Graph();
  graph.setDefaultEdgeLabel(() => ({}));
  graph.setGraph({
    rankdir: direction,
    nodesep: direction === 'TB' ? 42 : 34,
    ranksep: direction === 'TB' ? 88 : 96,
    marginx: 36,
    marginy: 36
  });

  const edges: Edge[] = [];
  for (const rec of visibleRecords) {
    graph.setNode(rec.id, { width: NODE_WIDTH, height: NODE_HEIGHT });
    if (rec.parentId && visibleById.has(rec.parentId)) {
      graph.setEdge(rec.parentId, rec.id);
      const isHighlighted = highlightedIds.has(rec.id) && highlightedIds.has(rec.parentId);
      edges.push({
        id: `${rec.parentId}->${rec.id}`,
        source: rec.parentId,
        target: rec.id,
        type: 'smoothstep',
        animated: isHighlighted,
        style: {
          stroke: isHighlighted ? 'var(--brand-accent)' : 'var(--border-subtle)',
          strokeWidth: isHighlighted ? 2.4 : 1.5
        }
      });
    }
  }

  dagre.layout(graph);

  const nodes: OrgFlowNode[] = visibleRecords.map((rec) => {
    const pos = graph.node(rec.id) as { x: number; y: number } | undefined;
    const isCollapsed = input.collapsedIds.has(rec.id);
    const totalDescendants = input.totalDescendantCounts.get(rec.id) ?? 0;

    return {
      id: rec.id,
      type: 'orgCard',
      selected: rec.id === selectedNodeId,
      position: {
        x: (pos?.x ?? 0) - NODE_WIDTH / 2,
        y: (pos?.y ?? 0) - NODE_HEIGHT / 2
      },
      data: {
        record: rec,
        direction,
        directReportCount: input.directReportCounts.get(rec.id) ?? 0,
        hiddenDescendantCount: isCollapsed ? totalDescendants : 0,
        isCollapsed,
        isSearchMatch: input.searchMatchIds.has(rec.id),
        isPathHighlighted: highlightedIds.has(rec.id),
        onToggleCollapse: input.onToggleCollapse
      }
    };
  });

  return { nodes, edges };
}

function collectPathHighlights(
  byId: ReadonlyMap<string, OrgChartRecord>,
  selectedId: string | null
): Set<string> {
  const set = new Set<string>();
  if (!selectedId || !byId.has(selectedId)) return set;

  let cur: string | null = selectedId;
  while (cur && !set.has(cur)) {
    set.add(cur);
    cur = byId.get(cur)?.parentId ?? null;
  }

  for (const rec of byId.values()) {
    if (rec.parentId === selectedId) set.add(rec.id);
  }
  return set;
}
