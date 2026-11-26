function EQ4_getAdapter(contractKey) {
  switch (contractKey) {
    case 'EmployeesV1': return EQ4_adaptEmployeesV1;
    case 'DepartmentsV1': return EQ4_adaptDepartmentsV1;
    case 'ApplicationUsersV1': return EQ4_adaptApplicationUsersV1;
    case 'ThirdPartyCompactV2': return EQ4_adaptThirdPartyCompactV2;
    case 'ThirdPartyLegacyV1': return EQ4_adaptThirdPartyLegacyV1Blocked;
    case 'BillingMonitorV1': return EQ4_adaptBillingMonitorV1;
    default:
      throw new Error(`EQ4_UNKNOWN_ADAPTER: No adapter registered for '${contractKey}'.`);
  }
}
