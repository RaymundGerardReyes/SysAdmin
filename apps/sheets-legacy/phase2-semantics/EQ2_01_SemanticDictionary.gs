// Note: Phase 3 in the 8-phase EduQuest taxonomy is the canonical .NET Domain model (apps/api/src/EduQuest.Domain).
const EQ2_SEMANTIC_DICTIONARY = Object.freeze({
  EmployeeBusinessId: { canonicalField: 'Employee.BusinessId', pattern: /^EMP-[A-Z0-9]{4,16}$/, required: true },
  DepartmentBusinessId: { canonicalField: 'Department.BusinessId', pattern: /^DEPT-[A-Z0-9]{2,16}$/, required: true },
  UserBusinessId: { canonicalField: 'ApplicationUser.BusinessId', pattern: /^USR-[A-Z0-9]{4,16}$/, required: true },
  ServiceBusinessId: { canonicalField: 'Service.BusinessId', pattern: /^SVC-[A-Z0-9]{4,16}$/, required: true },
  SubscriptionBusinessId: { canonicalField: 'Subscription.BusinessId', pattern: /^SUB-[A-Z0-9]{4,16}$/, required: true },
  WorkEmail: { canonicalField: 'Employee.WorkEmail', pattern: /^[^@\s]+@[^@\s]+\.[^@\s]+$/, required: true },
  Email: { canonicalField: 'ApplicationUser.NormalizedEmail', pattern: /^[^@\s]+@[^@\s]+\.[^@\s]+$/, required: true }
});
