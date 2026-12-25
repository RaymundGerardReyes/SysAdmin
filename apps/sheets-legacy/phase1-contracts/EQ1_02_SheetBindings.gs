const EQ1_SHEET_BINDINGS = Object.freeze({
  Departments: 'DepartmentsV1',
  Employees: 'EmployeesV1',
  LoginRegistry: 'ApplicationUsersV1',
  ThirdPartyServices: 'ThirdPartyCompactV2',
  BillingMonitor: 'BillingMonitorV1',
  LegacyThirdPartyV1: 'ThirdPartyLegacyV1'
});

function EQ1_resolveContractKeyForTab(tabName) {
  return EQ1_SHEET_BINDINGS[tabName] || null;
}
