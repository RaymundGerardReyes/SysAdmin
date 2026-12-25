const EQ6_QUALITY_RULES = Object.freeze({
  DUPLICATE_BUSINESS_ID: { code: 'EQ6_DUP_BUSINESS_ID', severity: 'Blocking', isBlocking: true },
  DUPLICATE_PERSON_NAME: { code: 'EQ6_DUP_PERSON_REVIEW', severity: 'Warning', isBlocking: false },
  ORPHAN_REFERENCE: { code: 'EQ6_ORPHAN_REFERENCE', severity: 'Blocking', isBlocking: true },
  INVALID_STATUS_OR_ATOMICITY: { code: 'EQ6_STATUS_ATOMICITY', severity: 'Blocking', isBlocking: true },
  INVALID_DATE_OR_MONEY: { code: 'EQ6_DATE_OR_MONEY_INVALID', severity: 'Blocking', isBlocking: true }
});
