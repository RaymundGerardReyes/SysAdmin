'use client';

import type { EntityComboboxOption } from './entity-combobox';

export type ComboboxMentionTrigger = '@' | false;

export interface MatchQueryOptions {
  readonly mentionTrigger?: ComboboxMentionTrigger;
}

export function normalizeComboboxQueryTokens(
  rawQuery: string,
  mentionTrigger: ComboboxMentionTrigger = false
): string[] {
  const rawTokens = rawQuery.trim().toLowerCase().split(/\s+/).filter(Boolean);
  if (mentionTrigger !== '@') {
    return rawTokens;
  }

  return rawTokens
    .map((token) => (token.startsWith('@') ? token.replace(/^@+/, '') : token))
    .filter(Boolean);
}

export function matchesMultiTokenQuery(
  option: EntityComboboxOption,
  rawQuery: string,
  options?: MatchQueryOptions
): boolean {
  const tokens = normalizeComboboxQueryTokens(rawQuery, options?.mentionTrigger ?? false);
  if (tokens.length === 0) return true;

  const haystack = [
    option.label,
    option.code ?? '',
    option.subtitle ?? '',
    option.badge ?? '',
    option.searchKeywords ?? ''
  ]
    .join(' ')
    .toLowerCase();

  return tokens.every((token) => haystack.includes(token));
}

export function findNextEnabledOptionIndex(
  filteredOptions: ReadonlyArray<EntityComboboxOption>,
  start: number,
  direction: 1 | -1
): number {
  if (filteredOptions.length === 0) return -1;
  let idx = start;
  for (let step = 0; step < filteredOptions.length; step++) {
    idx = (idx + direction + filteredOptions.length) % filteredOptions.length;
    if (!filteredOptions[idx]?.disabled) return idx;
  }
  return -1;
}

export interface EntityComboboxListboxProps {
  readonly listboxId: string;
  readonly value: string;
  readonly loading: boolean;
  readonly loadingLabel: string;
  readonly emptyLabel: string;
  readonly filteredOptions: ReadonlyArray<EntityComboboxOption>;
  readonly activeIndex: number;
  readonly onHoverOption: (index: number) => void;
  readonly onSelectOption: (option: EntityComboboxOption) => void;
}

export function EntityComboboxListbox({
  listboxId,
  value,
  loading,
  loadingLabel,
  emptyLabel,
  filteredOptions,
  activeIndex,
  onHoverOption,
  onSelectOption
}: EntityComboboxListboxProps) {
  return (
    <ul
      id={listboxId}
      role="listbox"
      onMouseDown={(e) => e.preventDefault()}
      style={{
        position: 'absolute',
        zIndex: 20,
        insetInlineStart: 0,
        insetInlineEnd: 0,
        marginBlockStart: '0.25rem',
        padding: '0.25rem',
        listStyle: 'none',
        maxHeight: '14rem',
        overflowY: 'auto',
        borderRadius: '0.375rem',
        border: '1px solid var(--border-subtle)',
        backgroundColor: 'var(--surface-card)',
        boxShadow: '0 8px 24px rgba(15, 23, 42, 0.14)'
      }}
    >
      {loading ? (
        <li
          role="option"
          aria-disabled="true"
          aria-selected="false"
          style={{ padding: '0.5rem 0.625rem', fontSize: '0.875rem', color: 'var(--text-muted)' }}
        >
          {loadingLabel}
        </li>
      ) : filteredOptions.length === 0 ? (
        <li
          role="option"
          aria-disabled="true"
          aria-selected="false"
          style={{ padding: '0.5rem 0.625rem', fontSize: '0.875rem', color: 'var(--text-muted)' }}
        >
          {emptyLabel}
        </li>
      ) : (
        filteredOptions.map((option, index) => {
          const isSelected = option.value === value;
          const isActive = index === activeIndex;
          return (
            <li
              key={option.value}
              id={`${listboxId}-opt-${index}`}
              role="option"
              aria-selected={isSelected}
              aria-disabled={option.disabled ? 'true' : undefined}
              onMouseEnter={() => {
                if (!option.disabled) onHoverOption(index);
              }}
              onClick={() => onSelectOption(option)}
              style={{
                padding: '0.5rem 0.625rem',
                borderRadius: '0.25rem',
                cursor: option.disabled ? 'not-allowed' : 'pointer',
                opacity: option.disabled ? 0.55 : 1,
                backgroundColor: isActive
                  ? 'color-mix(in srgb, var(--brand-accent) 10%, var(--surface-card))'
                  : isSelected
                    ? 'color-mix(in srgb, var(--brand-accent) 5%, var(--surface-card))'
                    : 'transparent'
              }}
            >
              <div
                style={{
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'center',
                  gap: '0.5rem',
                  fontWeight: isSelected ? 700 : 600,
                  fontSize: '0.875rem'
                }}
              >
                <span>
                  {option.label}
                  {option.code ? (
                    <span
                      style={{
                        marginInlineStart: '0.375rem',
                        fontWeight: 500,
                        color: 'var(--text-muted)'
                      }}
                    >
                      ({option.code})
                    </span>
                  ) : null}
                </span>
                {option.disabled && option.disabledReason ? (
                  <span style={{ fontSize: '0.75rem', color: 'var(--status-danger)', overflowWrap: 'normal', textAlign: 'end' }}>
                    {option.disabledReason}
                  </span>
                ) : option.badge ? (
                  <span style={{ fontSize: '0.75rem', color: 'var(--text-muted)', overflowWrap: 'normal', textAlign: 'end' }}>
                    {option.badge}
                  </span>
                ) : null}
              </div>
              {option.subtitle ? (
                <div style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>
                  {option.subtitle}
                </div>
              ) : null}
            </li>
          );
        })
      )}
    </ul>
  );
}
