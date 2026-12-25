import { NextResponse } from 'next/server';

export async function GET() {
  const version = process.env.APP_VERSION ?? '0.7.0';
  const rawSha = process.env.GIT_SHA ?? 'local';
  const commitSha = rawSha.length > 7 ? rawSha.slice(0, 7).toLowerCase() : rawSha;

  return NextResponse.json({
    status: 'Healthy',
    version,
    commitSha,
    informationalVersion: commitSha === 'local' ? version : `${version}+${commitSha}`,
    timestampUtc: new Date().toISOString()
  });
}
