import { CrmIntelligenceStudio } from '@/features/reporting/crm-intelligence/components/crm-intelligence-studio';

export default function CrmIntelligencePage() {
  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} className="mt-0 mb-1 text-2xl font-bold text-text-primary">
        CRM Intelligence Studio
      </h1>
      <p className="mt-0 mb-5 text-sm text-text-muted">
        Server-authorized Bigin/CRM Upcoming Itineraries and Activity Log Talk KPI analytics with branded EduQuest Excel (.xlsx) and A3 Landscape PDF exports.
      </p>
      <CrmIntelligenceStudio />
    </div>
  );
}
