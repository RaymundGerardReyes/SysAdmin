import type { BadgeTone } from '@/components/ui/badge';
import type { ContractRegistryStatusDto } from '../api/migration.client';

/** Mirrors the server's SchemaContractRegistry. ThirdPartyLegacyV1 is permanently blocked, so it is not offered. */
export const CONTRACTS = [
  { key: 'EmployeesV1', tab: 'Employees' },
  { key: 'DepartmentsV1', tab: 'Departments' },
  { key: 'ApplicationUsersV1', tab: 'LoginRegistry' },
  { key: 'ThirdPartyCompactV2', tab: 'ThirdPartyServices' },
  { key: 'BillingMonitorV1', tab: 'BillingMonitor' }
] as const;

export const CONTRACT_OPTIONS = CONTRACTS.map(({ key }) => ({ value: key, label: key }));

export function expectedTab(contractKey: string): string | undefined {
  return CONTRACTS.find(({ key }) => key === contractKey)?.tab;
}

/** A contract fingerprinted from another tab is not evidence for its own source. */
export function isWrongTab(contract: Pick<ContractRegistryStatusDto, 'contractKey' | 'sheetTabName'>): boolean {
  const expected = expectedTab(contract.contractKey);
  return expected !== undefined && expected.toLowerCase() !== contract.sheetTabName.trim().toLowerCase();
}

const STATUS: Record<string, { label: string; tone: BadgeTone }> = {
  Valid: { label: 'Valid', tone: 'success' },
  CompatibleWarning: { label: 'Compatible, review', tone: 'warning' },
  DriftBlocked: { label: 'Headers changed', tone: 'danger' },
  DeprecatedBlocked: { label: 'Format retired', tone: 'danger' },
  Unverified: { label: 'Not verified', tone: 'warning' }
};

export function contractStatus(status: string): { label: string; tone: BadgeTone } {
  return STATUS[status] ?? { label: status, tone: 'warning' };
}
