const EQ1_CONTRACT_REGISTRY = Object.freeze({
  EmployeesV1: {
    contractKey: 'EmployeesV1',
    version: 'v1',
    defaultTabName: 'Employees',
    isBlockedLegacy: false,
    headers: ['EmployeeBusinessId', 'FirstName', 'MiddleName', 'LastName', 'Suffix', 'WorkEmail', 'DepartmentBusinessId', 'JobTitle', 'StartDate', 'EndDate', 'Status']
  },
  DepartmentsV1: {
    contractKey: 'DepartmentsV1',
    version: 'v1',
    defaultTabName: 'Departments',
    isBlockedLegacy: false,
    headers: ['DepartmentBusinessId', 'Name', 'Description', 'ParentDepartmentBusinessId', 'Status']
  },
  ApplicationUsersV1: {
    contractKey: 'ApplicationUsersV1',
    version: 'v1',
    defaultTabName: 'LoginRegistry',
    isBlockedLegacy: false,
    headers: ['UserBusinessId', 'Email', 'DisplayName', 'LinkedEmployeeBusinessId', 'DesiredEnabled']
  },
  ThirdPartyCompactV2: {
    contractKey: 'ThirdPartyCompactV2',
    version: 'v2',
    defaultTabName: 'ThirdPartyServices',
    isBlockedLegacy: false,
    headers: ['ServiceBusinessId', 'ServiceName', 'Category', 'AccountIdentifier', 'IsSharedAccount', 'EmployeeBusinessId', 'AccessRole']
  },
  BillingMonitorV1: {
    contractKey: 'BillingMonitorV1',
    version: 'v1',
    defaultTabName: 'BillingMonitor',
    isBlockedLegacy: false,
    headers: ['SubscriptionBusinessId', 'ServiceBusinessId', 'PlanName', 'Cycle', 'ExpectedAmount', 'CurrencyCode', 'VerifiedNextDueDate']
  },
  ThirdPartyLegacyV1: {
    contractKey: 'ThirdPartyLegacyV1',
    version: 'v1',
    defaultTabName: 'LegacyThirdPartyV1',
    isBlockedLegacy: true,
    headers: ['LegacySheetColumn']
  }
});

function EQ1_getContractDefinition(contractKey) {
  return EQ1_CONTRACT_REGISTRY[contractKey] || null;
}
