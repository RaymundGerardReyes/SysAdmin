'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Background,
  Controls,
  MiniMap,
  ReactFlow,
  ReactFlowProvider,
  useEdgesState,
  useNodesState,
  useReactFlow,
  type Edge,
  type NodeTypes
} from '@xyflow/react';
import '@xyflow/react/dist/style.css';
import '../styles/org-chart.css';

import { AlertBanner } from '@/components/ui/alert-banner';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import type { DepartmentDto } from '@/features/core/departments/api/departments.client';
import type { EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import { fetchOrganizationSnapshot } from '../api/org-chart.client';
import { buildDagreOrgLayout } from '../lib/org-dagre-layout';
import { buildOrgHierarchy } from '../lib/org-graph-builder';
import type { OrgFilterState, OrgFlowNode } from '../types/org-chart.types';
import { OrgChartToolbar } from './org-chart-toolbar';
import { OrgEmployeeDrawer } from './org-employee-drawer';
import { OrgEmployeeNode } from './org-employee-node';

const NODE_TYPES: NodeTypes = {
  orgCard: OrgEmployeeNode
};

function OrgChartWorkspace() {
  const { fitView } = useReactFlow();
  const [departments, setDepartments] = useState<readonly DepartmentDto[]>([]);
  const [employees, setEmployees] = useState<readonly EmployeeListItemDto[]>([]);
  const [isTruncated, setIsTruncated] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [selectedNodeId, setSelectedNodeId] = useState<string | null>(null);
  const [collapsedIds, setCollapsedIds] = useState<Set<string>>(() => new Set());
  const [filters, setFilters] = useState<OrgFilterState>({
    search: '',
    departmentId: '',
    includeInactive: false,
    direction: 'TB'
  });

  const loadSnapshot = useCallback(async () => {
    setIsLoading(true);
    setApiError(null);
    try {
      const snap = await fetchOrganizationSnapshot();
      setDepartments(snap.departments);
      setEmployees(snap.employees);
      setIsTruncated(snap.isTruncated);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Unable to load organizational hierarchy.' }, 500)
      );
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadSnapshot();
  }, [loadSnapshot]);

  const handleToggleCollapse = useCallback((nodeId: string) => {
    setCollapsedIds((prev) => {
      const next = new Set(prev);
      if (next.has(nodeId)) next.delete(nodeId);
      else next.add(nodeId);
      return next;
    });
  }, []);

  const hierarchy = useMemo(
    () =>
      buildOrgHierarchy(departments, employees, {
        includeInactive: filters.includeInactive,
        departmentId: filters.departmentId,
        search: filters.search,
        collapsedIds
      }),
    [departments, employees, filters.includeInactive, filters.departmentId, filters.search, collapsedIds]
  );

  const computed = useMemo(
    () =>
      buildDagreOrgLayout({
        visibleRecords: hierarchy.visibleRecords,
        direction: filters.direction,
        selectedNodeId,
        directReportCounts: hierarchy.directReportCounts,
        totalDescendantCounts: hierarchy.totalDescendantCounts,
        collapsedIds,
        searchMatchIds: hierarchy.searchMatchIds,
        onToggleCollapse: handleToggleCollapse
      }),
    [hierarchy, filters.direction, selectedNodeId, collapsedIds, handleToggleCollapse]
  );

  const [nodes, setNodes, onNodesChange] = useNodesState<OrgFlowNode>([]);
  const [edges, setEdges, onEdgesChange] = useEdgesState<Edge>([]);

  useEffect(() => {
    setNodes(computed.nodes);
    setEdges(computed.edges);
  }, [computed.nodes, computed.edges, setNodes, setEdges]);

  useEffect(() => {
    if (computed.nodes.length === 0) return;
    const timer = window.setTimeout(() => {
      void fitView({ padding: 0.2, duration: 300 });
    }, 50);
    return () => window.clearTimeout(timer);
  }, [filters.direction, filters.departmentId, filters.includeInactive, computed.nodes.length, fitView]);

  const recordById = useMemo(
    () => new Map(hierarchy.allRecords.map((r) => [r.id, r])),
    [hierarchy.allRecords]
  );
  const selectedRecord = selectedNodeId ? (recordById.get(selectedNodeId) ?? null) : null;
  const parentRecord = selectedRecord?.parentId ? (recordById.get(selectedRecord.parentId) ?? null) : null;

  const handleCollapseAll = () => {
    const expandable = hierarchy.allRecords
      .filter((r) => (hierarchy.directReportCounts.get(r.id) ?? 0) > 0 && r.parentId !== null)
      .map((r) => r.id);
    setCollapsedIds(new Set(expandable));
  };

  return (
    <div className="eq-org-wrapper">
      <UnderstandableErrorSummary error={apiError} />

      {isTruncated ? (
        <AlertBanner tone="warning" title="Partial hierarchy loaded">
          Reached the pagination safety cap; narrow the department filter for complete branch inspection.
        </AlertBanner>
      ) : null}

      <OrgChartToolbar
        departments={departments}
        filters={filters}
        isLoading={isLoading}
        hasCollapsedBranches={collapsedIds.size > 0}
        onChangeFilters={(patch) => setFilters((prev) => ({ ...prev, ...patch }))}
        onExpandAll={() => setCollapsedIds(new Set())}
        onCollapseAll={handleCollapseAll}
        onFitView={() => void fitView({ padding: 0.2, duration: 350 })}
        onRefresh={() => void loadSnapshot()}
      />

      <div className="eq-org-stage" aria-label="Interactive organizational hierarchy canvas">
        <div className="eq-org-stats-pill" role="status" aria-live="polite">
          {isLoading
            ? 'Loading hierarchy...'
            : `${hierarchy.visibleRecords.length} of ${hierarchy.allRecords.length} visible · ${departments.length} dept(s)`}
        </div>

        <ReactFlow
          nodes={nodes}
          edges={edges}
          nodeTypes={NODE_TYPES}
          onNodesChange={onNodesChange}
          onEdgesChange={onEdgesChange}
          onNodeClick={(_, node) => setSelectedNodeId(node.id)}
          onPaneClick={() => setSelectedNodeId(null)}
          fitView
          fitViewOptions={{ padding: 0.2 }}
          minZoom={0.2}
          maxZoom={1.8}
          nodesDraggable
          nodesConnectable={false}
          elementsSelectable
        >
          <Background gap={22} size={1} />
          <Controls showInteractive={false} />
          <MiniMap zoomable pannable />
        </ReactFlow>

        {selectedRecord ? (
          <OrgEmployeeDrawer
            record={selectedRecord}
            parentRecord={parentRecord}
            directReportCount={hierarchy.directReportCounts.get(selectedRecord.id) ?? 0}
            totalDescendantCount={hierarchy.totalDescendantCounts.get(selectedRecord.id) ?? 0}
            onClose={() => setSelectedNodeId(null)}
            onSelectNode={(id) => setSelectedNodeId(id)}
          />
        ) : null}
      </div>
    </div>
  );
}

export function OrgChartCanvas() {
  return (
    <ReactFlowProvider>
      <OrgChartWorkspace />
    </ReactFlowProvider>
  );
}
