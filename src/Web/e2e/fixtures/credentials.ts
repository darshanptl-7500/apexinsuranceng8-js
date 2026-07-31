/** Demo admin used by seed / local API (see README). */
export const DEMO_ADMIN = {
  username: process.env.ACIP_E2E_USER || 'mary.johnson1@apexinsurance.local',
  password:
    process.env.ACIP_E2E_PASSWORD ||
    '$2a$10$PLACEHOLDER_HASH_REPLACE_IN_PRODUCTION',
  /** MFA accepts any 6-digit code in local/demo. */
  mfaCode: process.env.ACIP_E2E_MFA || '123456',
};
