import { execSync } from 'node:child_process';
import { existsSync } from 'node:fs';
import { resolve } from 'node:path';
import type { NextConfig } from 'next';

const isDev = process.env.NODE_ENV === 'development';

// A direct Next dev launch misses the encrypted workspace environment.
// Keep the upstream URL server-side. Chat may have its own OAuth client.
function loadDevSettings() {
  const root = resolve(__dirname, '../..');
  if (!existsSync(resolve(root, '.env'))) return;

  const keys = [
    'EDUQUEST_API_BASE_URL',
    'NEXT_PUBLIC_GOOGLE_CLIENT_ID',
    'NEXT_PUBLIC_GOOGLE_CHAT_CLIENT_ID'
  ] as const;
  for (const key of keys) {
    if (process.env[key]?.trim()) continue;
    try {
      const value = execSync(`dotenvx get ${key} -f .env`, {
        cwd: root,
        encoding: 'utf8',
        stdio: 'pipe',
        windowsHide: true,
        timeout: 15000
      }).trim();
      if (key === 'EDUQUEST_API_BASE_URL') {
        const url = new URL(value);
        if (!['http:', 'https:'].includes(url.protocol) || url.username || url.password) {
          throw new Error('Invalid API origin');
        }
        process.env[key] = url.origin;
      } else if (/^[\w-]+\.apps\.googleusercontent\.com$/.test(value)) {
        process.env[key] = value;
      } else {
        throw new Error('Invalid Google client ID');
      }
    } catch {
      // Command errors may include sensitive output.
      console.warn(`Unable to load ${key}. Check dotenvx and the workspace .env file.`);
    }
  }
}

if (isDev) loadDevSettings();

const cspDirectives = [
  "default-src 'self'",
  `script-src 'self' 'unsafe-inline'${isDev ? " 'unsafe-eval'" : ''} https://accounts.google.com`,
  "style-src 'self' 'unsafe-inline' https://accounts.google.com",
  "img-src 'self' data: https:",
  "connect-src 'self' https://accounts.google.com",
  "frame-src 'self' https://accounts.google.com",
  "frame-ancestors 'none'",
  "base-uri 'self'",
  "form-action 'self'"
].join('; ') + ';';

const securityHeaders = [
  { key: 'X-Content-Type-Options', value: 'nosniff' },
  { key: 'X-Frame-Options', value: 'DENY' },
  { key: 'Referrer-Policy', value: 'strict-origin-when-cross-origin' },
  { key: 'Cross-Origin-Opener-Policy', value: 'same-origin-allow-popups' },
  { key: 'Permissions-Policy', value: 'camera=(), microphone=(), geolocation=()' },
  {
    key: 'Content-Security-Policy',
    value: cspDirectives
  }
];

const nextConfig: NextConfig = {
  output: 'standalone',
  // The end-to-end run builds beside the normal build, so a running dev server is not disturbed.
  ...(process.env.EDUQUEST_E2E_BUILD === 'true' && {
    distDir: '.next-e2e',
    typescript: { tsconfigPath: 'tsconfig.e2e.json' }
  }),
  reactStrictMode: true,
  poweredByHeader: false,
  async headers() {
    return [
      {
        source: '/(.*)',
        headers: securityHeaders
      }
    ];
  }
};

export default nextConfig;
