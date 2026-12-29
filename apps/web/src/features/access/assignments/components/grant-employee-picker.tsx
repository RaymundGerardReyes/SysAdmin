'use client';

import { Badge } from '@/components/ui/badge';
import { EntityCombobox } from '@/components/ui/entity-combobox';
import { AccessibleField } from '@/components/forms/accessible-field';
import type { GrantAccessForm } from '../hooks/use-grant-access-form';

export function GrantEmployeePicker({ form }: { readonly form: GrantAccessForm }) {
  const { selectedEmployees, alreadyAssignedIds, selectedServiceAccount } = form;
  const seatHolders = new Set([...alreadyAssignedIds, ...selectedEmployees.map((e) => e.id)]).size;
  const sharesIndividualLogin =
    selectedServiceAccount !== null &&
    !selectedServiceAccount.isSharedAccount &&
    selectedEmployees.length > 0 &&
    seatHolders > 1;

  return (
    <div className="mb-5">
      <AccessibleField
        id="grant-emp-id"
        label="Employees"
        hint={
          form.isEmployeeListTruncated
            ? 'Add one or more people. Showing the first loaded batch; type @ or search by name, EMP ID, email, or department to find others.'
            : 'Add one or more people. Type @ or search by employee name, business ID (e.g., @EMP-101), email, or department.'
        }
        error={form.fieldErrors.employeeIds}
        required
      >
        {(p) => (
          <EntityCombobox
            {...p}
            name="employeeSearch"
            mentionTrigger="@"
            clearOnSelect
            onQueryChange={form.setEmployeeSearchQuery}
            value=""
            options={form.employeeOptions}
            loading={(form.isLoading && form.employees.length === 0) || form.isSearchingEmployees}
            loadingLabel="Loading employees..."
            emptyLabel={
              form.employeesError && form.employees.length === 0
                ? 'Employees could not be loaded. Choose Retry Lookup.'
                : 'No matching employees found.'
            }
            placeholder={
              selectedEmployees.length > 0
                ? 'Add another employee...'
                : 'Type @ or search employee (e.g., @Carlo Mendoza, @EMP-101)...'
            }
            onChange={(nextId) => {
              if (nextId) form.addEmployee(nextId);
            }}
          />
        )}
      </AccessibleField>

      <p role="status" className="-mt-3 mb-2 text-xs text-text-muted">
        {selectedEmployees.length === 0
          ? 'No employees added yet.'
          : `${selectedEmployees.length} employee${selectedEmployees.length === 1 ? '' : 's'} added`}
      </p>
      {selectedEmployees.length > 0 ? (
        <ul aria-label="Employees to grant" className="m-0 flex list-none flex-wrap gap-1.5 p-0">
          {selectedEmployees.map((employee) => {
            const isAssigned = alreadyAssignedIds.has(employee.id);
            return (
              <li key={employee.id} className="max-w-full">
                <Badge tone={isAssigned ? 'warning' : 'accent'} className="py-0 pr-0">
                  <span>
                    {employee.derivedFullName} ({employee.businessId})
                    {isAssigned ? ' · already assigned, will be skipped' : ''}
                  </span>
                  <button
                    type="button"
                    aria-label={`Remove ${employee.derivedFullName}`}
                    onClick={() => form.removeEmployee(employee.id)}
                    className="min-h-9 min-w-9 shrink-0 cursor-pointer border-0 bg-transparent p-0 text-base font-bold text-current"
                  >
                    ×
                  </button>
                </Badge>
              </li>
            );
          })}
        </ul>
      ) : null}

      {sharesIndividualLogin ? (
        <p role="status" className="mt-2 mb-0 text-sm text-status-warning">
          This account is registered as individual, but {seatHolders} people would use the same login. Check that this is
          intended.
        </p>
      ) : null}
    </div>
  );
}
