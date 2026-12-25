import { OrgChartCanvas } from '@/features/core/org-chart/components/org-chart-canvas';

export default function OrgChartPage() {
  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Organizational Chart
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1rem' }}>
        Interactive reporting hierarchy derived live from Departments and Employee Directory records. Zoom, pan, filter by department, or expand and collapse branches.
      </p>

      <OrgChartCanvas />
    </div>
  );
}
