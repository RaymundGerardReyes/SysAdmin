import type { SelectOption } from '@/components/ui/select';

/**
 * Preset kinds of SaaS offered in the service forms. The API still accepts any text because the
 * ThirdPartyCompactV2 sheet import writes its own category values (and "General" when blank).
 */
export const SERVICE_CATEGORIES = [
  'AI Assistant',
  'Analytics & Reporting',
  'CRM & Sales',
  'Customer Support',
  'Design & Creative',
  'Developer Tools',
  'File Storage & Sharing',
  'Finance & Accounting',
  'Hosting & Infrastructure',
  'HR & Payroll',
  'Learning & Education',
  'Marketing & Social Media',
  'Messaging & Email',
  'Productivity & Documents',
  'Project Management',
  'Security & Passwords',
  'Video Meetings',
  'Writing & Grammar',
  'Other'
] as const;

export type ServiceCategory = (typeof SERVICE_CATEGORIES)[number];

const KNOWN_SERVICES: ReadonlyArray<readonly [ServiceCategory, ReadonlyArray<string>]> = [
  ['AI Assistant', ['chatgpt', 'openai', 'claude', 'gemini', 'copilot', 'perplexity']],
  ['Analytics & Reporting', ['google analytics', 'power bi', 'tableau', 'looker studio']],
  ['CRM & Sales', ['salesforce', 'hubspot', 'pipedrive', 'zoho crm']],
  ['Customer Support', ['zendesk', 'freshdesk', 'intercom']],
  ['Design & Creative', ['canva', 'figma', 'adobe', 'photoshop', 'capcut']],
  ['Developer Tools', ['claude code', 'github', 'github copilot', 'gitlab', 'cursor', 'postman', 'jetbrains']],
  ['File Storage & Sharing', ['dropbox', 'google drive', 'onedrive', 'box']],
  ['Finance & Accounting', ['quickbooks', 'xero']],
  ['Hosting & Infrastructure', ['cloudflare', 'aws', 'azure', 'google cloud', 'digitalocean', 'vercel', 'hostinger', 'godaddy']],
  ['HR & Payroll', ['bamboohr', 'sprout', 'gusto']],
  ['Learning & Education', ['moodle', 'google classroom', 'udemy', 'coursera', 'kahoot', 'quizizz']],
  ['Marketing & Social Media', ['mailchimp', 'hootsuite', 'buffer', 'meta business']],
  ['Messaging & Email', ['slack', 'discord', 'viber', 'gmail', 'outlook']],
  ['Productivity & Documents', ['google workspace', 'microsoft 365', 'office 365', 'notion', 'evernote']],
  ['Project Management', ['jira', 'trello', 'asana', 'clickup', 'monday com']],
  ['Security & Passwords', ['1password', 'lastpass', 'bitwarden', 'nordpass']],
  ['Video Meetings', ['zoom', 'google meet', 'microsoft teams', 'webex']],
  ['Writing & Grammar', ['grammarly', 'quillbot', 'prowritingaid']]
];

/** Longest known name found as whole words wins, so "Claude Code" is not read as "Claude". */
export function suggestServiceCategory(serviceName: string): ServiceCategory | null {
  const words = ` ${serviceName.toLowerCase().replace(/[^a-z0-9]+/g, ' ').trim()} `;
  let best: { category: ServiceCategory; length: number } | null = null;
  for (const [category, names] of KNOWN_SERVICES) {
    for (const name of names) {
      if (words.includes(` ${name} `) && name.length > (best?.length ?? 0)) {
        best = { category, length: name.length };
      }
    }
  }
  return best?.category ?? null;
}

/** Adds a stored value that is not a preset (older or imported records) so it stays readable and selectable. */
export function buildServiceCategoryOptions(storedCategory = ''): ReadonlyArray<SelectOption> {
  const options = SERVICE_CATEGORIES.map((category) => ({ value: category as string, label: category as string }));
  return storedCategory && !options.some((o) => o.value === storedCategory)
    ? [{ value: storedCategory, label: `${storedCategory} (current)` }, ...options]
    : options;
}
