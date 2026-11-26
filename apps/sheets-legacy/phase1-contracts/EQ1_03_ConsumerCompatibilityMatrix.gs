const EQ1_COMPATIBILITY_MATRIX = Object.freeze({
  DepartmentsV1: { targetContext: 'Core', targetEntity: 'Department', apiVersion: 'v1', allowedConsumers: ['MigrationRehearsal', 'Reporting'] },
  EmployeesV1: { targetContext: 'Core', targetEntity: 'Employee', apiVersion: 'v1', allowedConsumers: ['MigrationRehearsal', 'Reporting'] },
  ApplicationUsersV1: { targetContext: 'Identity', targetEntity: 'ApplicationUser', apiVersion: 'v1', allowedConsumers: ['LoginRegistrySync', 'MigrationRehearsal'] },
  ThirdPartyCompactV2: { targetContext: 'Access', targetEntity: 'AccessAssignment', apiVersion: 'v1', allowedConsumers: ['MigrationRehearsal'] },
  BillingMonitorV1: { targetContext: 'Billing', targetEntity: 'Subscription', apiVersion: 'v1', allowedConsumers: ['MigrationRehearsal', 'Reporting'] },
  ThirdPartyLegacyV1: { targetContext: 'BLOCKED', targetEntity: 'NONE', apiVersion: 'NONE', allowedConsumers: [] }
});

function EQ1_isConsumerCompatible(contractKey, consumerName) {
  const entry = EQ1_COMPATIBILITY_MATRIX[contractKey];
  return Boolean(entry && entry.allowedConsumers.indexOf(consumerName) >= 0);
}
