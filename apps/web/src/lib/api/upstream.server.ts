export function apiBaseUrl() {
  const configured = process.env.EDUQUEST_API_BASE_URL?.trim();
  // Never forward login tokens to a guessed local port in development.
  return configured || (process.env.NODE_ENV === 'development' ? null : 'http://127.0.0.1:8080');
}

export const apiUnavailable = {
  status: 503,
  errorCode: 'API_UNREACHABLE',
  detail: 'EduQuest cannot reach the API. Please try again when the service is available.'
};
