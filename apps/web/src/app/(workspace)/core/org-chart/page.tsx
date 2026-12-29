import { OrgChartCanvas } from '@/features/core/org-chart/components/org-chart-canvas';

export default function OrgChartPage() {
  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Organization chart
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1rem' }}>
        See who reports to whom. Zoom, drag, filter by department, or open and close branches.
      </p>

      <OrgChartCanvas />
    </div>
  );
}
