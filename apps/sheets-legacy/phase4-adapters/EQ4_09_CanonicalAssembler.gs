function EQ4_assembleCanonicalDataset(spreadsheetId) {
  const tabsToRead = [
    ['Departments', 'DepartmentsV1', 'departments'],
    ['Employees', 'EmployeesV1', 'employees'],
    ['LoginRegistry', 'ApplicationUsersV1', 'applicationUsers'],
    ['ThirdPartyServices', 'ThirdPartyCompactV2', 'thirdPartyAccess'],
    ['BillingMonitor', 'BillingMonitorV1', 'subscriptions']
  ];

  const dataset = { assembledAtUtc: new Date().toISOString() };
  for (const [tabName, contractKey, prop] of tabsToRead) {
    const raw = EQ4_readTabReadOnly(spreadsheetId, tabName);
    if (!raw.exists) {
      dataset[prop] = [];
      continue;
    }
    const check = EQ1_detectSheetContract(tabName, raw.headers);
    if (!check.isValid) {
      throw new Error(`EQ4_CONTRACT_GATE_FAILED [${tabName}]: ${check.message}`);
    }
    const adapter = EQ4_getAdapter(contractKey);
    dataset[prop] = adapter(raw.rows);
  }
  return dataset;
}
