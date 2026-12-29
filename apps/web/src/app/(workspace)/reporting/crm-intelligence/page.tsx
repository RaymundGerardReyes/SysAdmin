import { CrmIntelligenceStudio } from '@/features/reporting/crm-intelligence/components/crm-intelligence-studio';

export default function CrmIntelligencePage() {
  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} className="mt-0 mb-1 text-2xl font-bold text-text-primary">
        CRM reports
      </h1>
      <p className="mt-0 mb-5 text-sm text-text-muted">
        Upcoming itineraries and call activity from Bigin CRM. Download them as Excel or PDF.
      </p>
      <CrmIntelligenceStudio />
    </div>
  );
}
