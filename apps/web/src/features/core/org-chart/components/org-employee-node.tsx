'use client';

import { Handle, Position, type NodeProps } from '@xyflow/react';
import { motion, useReducedMotion } from 'motion/react';
import type { OrgFlowNode } from '../types/org-chart.types';

function getInitials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return 'EQ';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
}

function getStatusClass(status: string): string {
  if (status === 'Active') return 'eq-org-status-active';
  if (status === 'Probationary' || status === 'OnLeave') return 'eq-org-status-warn';
  return 'eq-org-status-inactive';
}

export function OrgEmployeeNode({ data, selected }: NodeProps<OrgFlowNode>) {
  const prefersReducedMotion = useReducedMotion();
  const { record, direction, directReportCount, hiddenDescendantCount, isCollapsed, isSearchMatch, onToggleCollapse } = data;
  const isHorizontal = direction === 'LR';
  const targetPosition = isHorizontal ? Position.Left : Position.Top;
  const sourcePosition = isHorizontal ? Position.Right : Position.Bottom;
  const isUnit = record.kind === 'department';

  const cardClasses = [
    'eq-org-card',
    selected ? 'eq-org-card-selected' : '',
    isSearchMatch ? 'eq-org-card-match' : '',
    isUnit ? 'eq-org-card-unit' : ''
  ]
    .filter(Boolean)
    .join(' ');

  return (
    <>
      <Handle type="target" position={targetPosition} className="eq-org-handle" />

      <motion.div
        initial={prefersReducedMotion ? false : { opacity: 0, scale: 0.94 }}
        animate={{ opacity: 1, scale: 1 }}
        transition={{ duration: prefersReducedMotion ? 0 : 0.2 }}
        className={cardClasses}
      >
        <div className="eq-org-card-top">
          <div className={`eq-org-avatar ${isUnit ? 'eq-org-avatar-unit' : ''}`} aria-hidden="true">
            {getInitials(record.displayName)}
          </div>
          <div className="eq-org-identity">
            <h3 className="eq-org-name" title={record.displayName}>
              {record.displayName}
            </h3>
            <p className="eq-org-role" title={record.subtitle}>
              {record.subtitle}
            </p>
          </div>
        </div>

        <div className="eq-org-card-footer">
          <span className="eq-org-dept-badge" title={`${record.departmentName} (${record.status})`}>
            <span className={`eq-org-status-dot ${getStatusClass(record.status)}`} aria-hidden="true" />
            <span>{record.isDepartmentHead ? `Head · ${record.departmentName}` : record.departmentName}</span>
          </span>

          {directReportCount > 0 ? (
            <button
              type="button"
              className="eq-org-collapse-btn nodrag nopan"
              aria-label={
                isCollapsed
                  ? `Expand ${record.displayName} branch (${hiddenDescendantCount} hidden)`
                  : `Collapse ${record.displayName} branch`
              }
              aria-expanded={!isCollapsed}
              onClick={(event) => {
                event.stopPropagation();
                onToggleCollapse(record.id);
              }}
            >
              {isCollapsed ? `+${hiddenDescendantCount}` : `− ${directReportCount}`}
            </button>
          ) : null}
        </div>
      </motion.div>

      <Handle type="source" position={sourcePosition} className="eq-org-handle" />
    </>
  );
}
