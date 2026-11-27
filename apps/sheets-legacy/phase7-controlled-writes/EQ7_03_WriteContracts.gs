/**
 * EQ7_03_WriteContracts.gs
 * Target tab write contract whitelist; blocks ThirdPartyLegacyV1 mutations permanently.
 */
var EQ7_WRITABLE_TABS = Object.freeze({
  LoginRegistry: ['UserBusinessId', 'Email', 'DesiredEnabled', 'RowVersion', 'UpdatedAtUtc'],
  ControlledAuditLog: ['EventId', 'CommandId', 'ActorEmail', 'ActionType', 'TargetKey', 'Reason', 'OccurredAtUtc']
});

function EQ7_assertWritableContract(tabName) {
  if (tabName === 'ThirdPartyLegacyV1' || String(tabName).indexOf('Legacy') !== -1) {
    throw new Error('EQ7_LEGACY_WRITE_BLOCKED: ThirdPartyLegacyV1 is permanently blocked from writes.');
  }
  if (!EQ7_WRITABLE_TABS[tabName]) {
    throw new Error('EQ7_CONTRACT_UNREGISTERED: Tab ' + tabName + ' is read-only.');
  }
  return EQ7_WRITABLE_TABS[tabName];
}
