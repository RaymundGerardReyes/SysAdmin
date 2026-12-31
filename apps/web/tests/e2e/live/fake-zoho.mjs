import { createServer } from 'node:http';

// A stand-in for Zoho Expense. It keeps requests in memory and listens on this computer only.
// Modes, set per reference: reject, slow, down, lose-answer. No mode means normal.
const records = [];
const modes = new Map();
const calls = [];

const send = (res, status, body, type = 'application/json') => {
  res.writeHead(status, { 'Content-Type': type });
  res.end(type === 'application/json' ? JSON.stringify(body) : body);
};
const show = ({ pdf, ...record }) => ({ ...record, pdf_bytes: pdf.length });
const wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

async function readBody(req) {
  const chunks = [];
  for await (const chunk of req) chunks.push(chunk);
  return Buffer.concat(chunks);
}

function readParts(body, contentType) {
  const boundary = /boundary="?([^";]+)/.exec(contentType ?? '')?.[1];
  const parts = {};
  for (const part of body.toString('latin1').split(`--${boundary}`)) {
    const [head, ...rest] = part.split('\r\n\r\n');
    const name = /name="?([^";\r\n]+)/.exec(head)?.[1];
    if (name) parts[name] = Buffer.from(rest.join('\r\n\r\n').replace(/\r\n$/, ''), 'latin1');
  }
  return parts;
}

async function handle(req, res) {
  const url = new URL(req.url, 'http://localhost');
  const body = await readBody(req);

  if (url.pathname === '/control/modes') {
    const { reference, mode } = JSON.parse(body);
    if (mode) modes.set(reference, mode); else modes.delete(reference);
    return send(res, 200, {});
  }
  if (url.pathname === '/control/state') return send(res, 200, { records: records.map(show), calls });
  if (url.pathname.startsWith('/control/pdf/')) {
    return send(res, 200, records.find((r) => r.purchase_request_id === url.pathname.split('/').pop()).pdf, 'application/pdf');
  }

  if (!req.headers.authorization?.startsWith('Zoho-oauthtoken ') || !url.searchParams.get('organization_id')) {
    return send(res, 401, { code: 57, message: 'Not authorized' });
  }

  const [, id, action] = /purchaserequests(?:\/([^/]+)\/(\w+))?$/.exec(url.pathname) ?? [];
  if (req.method === 'GET') {
    const reference = url.searchParams.get('reference_number');
    calls.push({ call: 'find', reference });
    if (modes.get(reference) === 'down') return send(res, 503, { message: 'Down' });
    return send(res, 200, { code: 0, purchase_requests: records.filter((r) => r.reference_number === reference).map(show) });
  }
  if (action === 'submit') {
    const record = records.find((r) => r.purchase_request_id === id);
    calls.push({ call: 'submit', reference: record?.reference_number });
    if (record?.status !== 'draft') return send(res, 400, { code: 2, message: 'This request was already submitted.' });
    record.status = 'submitted';
    return send(res, 200, { code: 0, message: 'Submitted' });
  }
  if (req.method !== 'POST' || action) return send(res, 404, { message: 'Not supported' });

  const parts = readParts(body, req.headers['content-type']);
  const json = JSON.parse(parts.JSONString.toString('utf8'));
  const reference = json.reference_number;
  const mode = modes.get(reference);
  calls.push({ call: 'create', reference });
  if (mode === 'reject') return send(res, 400, { code: 15, message: 'Category is inactive.' });
  if (mode === 'slow') await wait(1500);

  const record = {
    ...json, purchase_request_id: String(9001 + records.length), purchase_request_number: `PR-${9001 + records.length}`,
    status: 'draft', pdf: parts['attachment[]']
  };
  records.push(record);
  if (mode === 'lose-answer') return undefined;
  return send(res, 201, { code: 0, purchase_request: show(record) });
}

createServer((req, res) => {
  handle(req, res).catch((error) => {
    console.error(error);
    if (!res.headersSent) send(res, 500, { message: 'Fake Zoho error' });
  });
}).listen(Number(process.env.FAKE_ZOHO_PORT), '127.0.0.1');
