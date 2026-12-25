import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const specPath = path.resolve(__dirname, '../../api/openapi/eduquest-api.v1.json');
const outPath = path.resolve(__dirname, '../src/types/openapi.generated.ts');
const isCheckMode = process.argv.includes('--check');

if (!fs.existsSync(specPath)) {
  console.error(`[ERROR] Missing OpenAPI spec at ${specPath}. Run EduQuest.Api --export-openapi first.`);
  process.exit(1);
}

const spec = JSON.parse(fs.readFileSync(specPath, 'utf8'));

function mapSchemaToTs(schema, indent = '  ') {
  if (!schema) return 'unknown';
  if (schema.$ref) {
    const name = schema.$ref.split('/').pop();
    return `components['schemas'][${JSON.stringify(name)}]`;
  }
  if (Array.isArray(schema.type)) {
    const nonNull = schema.type.filter((t) => t !== 'null');
    const nullable = schema.type.includes('null');
    const base = nonNull.length === 1 ? mapSchemaToTs({ ...schema, type: nonNull[0] }, indent) : 'unknown';
    return nullable ? `${base} | null` : base;
  }
  if (schema.anyOf || schema.oneOf) {
    const variants = (schema.anyOf || schema.oneOf).map((s) => (s.type === 'null' ? 'null' : mapSchemaToTs(s, indent)));
    return [...new Set(variants)].join(' | ');
  }
  if (schema.enum) {
    return schema.enum.map((v) => JSON.stringify(v)).join(' | ');
  }
  switch (schema.type) {
    case 'string':
      return 'string';
    case 'integer':
    case 'number':
      return 'number';
    case 'boolean':
      return 'boolean';
    case 'array':
      return `ReadonlyArray<${mapSchemaToTs(schema.items, indent)}>`;
    case 'object': {
      if (!schema.properties) {
        return schema.additionalProperties
          ? `Record<string, ${mapSchemaToTs(schema.additionalProperties, indent)}>`
          : 'Record<string, unknown>';
      }
      const req = new Set(schema.required || []);
      const lines = Object.entries(schema.properties).map(([prop, propSchema]) => {
        const optional = req.has(prop) ? '' : '?';
        const tsType = mapSchemaToTs(propSchema, indent + '  ');
        const nullable = propSchema.nullable ? ' | null' : '';
        return `${indent}  readonly ${JSON.stringify(prop)}${optional}: ${tsType}${nullable};`;
      });
      return `{\n${lines.join('\n')}\n${indent}}`;
    }
    default:
      return 'unknown';
  }
}

const schemas = spec.components?.schemas || {};
const schemaEntries = Object.keys(schemas)
  .sort()
  .map((name) => `    readonly ${JSON.stringify(name)}: ${mapSchemaToTs(schemas[name], '    ')};`);

const pathEntries = Object.keys(spec.paths || {})
  .sort()
  .map((routePath) => {
    const methods = spec.paths[routePath];
    const methodLines = Object.keys(methods)
      .sort()
      .map((m) => {
        const op = methods[m];
        const okResp =
          op.responses?.['200']?.content?.['application/json']?.schema ||
          op.responses?.['201']?.content?.['application/json']?.schema;
        const reqBody = op.requestBody?.content?.['application/json']?.schema;
        return `    readonly ${m}: {\n      readonly operationId: ${JSON.stringify(op.operationId || `${m}_${routePath}`)};\n      readonly requestBody: ${reqBody ? mapSchemaToTs(reqBody, '      ') : 'never'};\n      readonly response: ${okResp ? mapSchemaToTs(okResp, '      ') : 'unknown'};\n    };`;
      });
    return `  readonly ${JSON.stringify(routePath)}: {\n${methodLines.join('\n')}\n  };`;
  });

const generated = `/* AUTO-GENERATED FROM apps/api/openapi/eduquest-api.v1.json — DO NOT HAND-EDIT */\n\nexport interface components {\n  readonly schemas: {\n${schemaEntries.join('\n')}\n  };\n}\n\nexport interface paths {\n${pathEntries.join('\n')}\n}\n\nexport type ApiSchema<K extends keyof components['schemas']> = components['schemas'][K];\nexport type ApiRoutePath = keyof paths;\n`;

if (isCheckMode) {
  const current = fs.existsSync(outPath) ? fs.readFileSync(outPath, 'utf8') : '';
  if (current !== generated) {
    console.error('[DRIFT] src/types/openapi.generated.ts is out of sync with eduquest-api.v1.json. Run pnpm generate:openapi.');
    process.exit(1);
  }
  console.log('[PASS] openapi.generated.ts matches eduquest-api.v1.json with zero drift.');
  process.exit(0);
}

fs.mkdirSync(path.dirname(outPath), { recursive: true });
fs.writeFileSync(outPath, generated, 'utf8');
console.log(`[GENERATED] Wrote ${generated.length} bytes to ${outPath}`);
