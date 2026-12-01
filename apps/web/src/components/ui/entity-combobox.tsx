'use client';

import {
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
  type KeyboardEvent
} from 'react';
import { cn } from '@/lib/utils/cn';
import { Input } from './input';

export interface EntityComboboxOption {
  /** Immutable machine ID (UUID) bound to form state and sent to the API */
  readonly value: string;
  /** Primary human-readable label displayed in the input and option list */
  readonly label: string;
  /** Optional business code badge (e.g., EMP-101, SVC-004) */
  readonly code?: string;
  /** Secondary disambiguation line (e.g., email, department, service, status) */
  readonly subtitle?: string;
  /** Extra status badge text (e.g., Shared, Unverified, Already assigned) */
  readonly badge?: string;
  /** Optional pre-combined keywords searched alongside label/code/subtitle */
  readonly searchKeywords?: string;
  /** Prevents selection while keeping the record visible for clarity */
  readonly disabled?: boolean;
  /** Reason displayed when disabled */
  readonly disabledReason?: string;
}

export interface EntityComboboxProps {
  readonly id: string;
  readonly name: string;
  readonly value: string;
  readonly onChange: (value: string) => void;
  readonly options: ReadonlyArray<EntityComboboxOption>;
  readonly placeholder?: string;
  readonly loading?: boolean;
  readonly loadingLabel?: string;
  readonly emptyLabel?: string;
  readonly disabled?: boolean;
  readonly required?: boolean;
  readonly 'aria-describedby'?: string;
  readonly 'aria-invalid'?: true;
  readonly className?: string;
}

function matchesMultiTokenQuery(option: EntityComboboxOption, rawQuery: string): boolean {
  const tokens = rawQuery.trim().toLowerCase().split(/\s+/).filter(Boolean);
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

export function EntityCombobox({
  id,
  name,
  value,
  onChange,
  options,
  placeholder = 'Type to search...',
  loading = false,
  loadingLabel = 'Loading options...',
  emptyLabel = 'No matching records found.',
  disabled = false,
  required = false,
  'aria-describedby': ariaDescribedBy,
  'aria-invalid': ariaInvalid,
  className
}: EntityComboboxProps) {
  const listboxId = useId();
  const inputRef = useRef<HTMLInputElement | null>(null);
  const containerRef = useRef<HTMLDivElement | null>(null);

  const selectedOption = useMemo(
    () => options.find((opt) => opt.value === value) ?? null,
    [options, value]
  );

  const [query, setQuery] = useState(selectedOption?.label ?? '');
  const [isOpen, setIsOpen] = useState(false);
  const [activeIndex, setActiveIndex] = useState<number>(-1);

  // Keep visible input synchronized when value changes externally (reset, parent filter change, or options finish loading)
  useEffect(() => {
    if (!value) {
      setQuery('');
    } else if (selectedOption) {
      setQuery(selectedOption.label);
    }
  }, [value, selectedOption]);

  const filteredOptions = useMemo(() => {
    // If the input text matches the currently selected option verbatim, show all options so the user can easily switch
    if (selectedOption && query === selectedOption.label) {
      return options;
    }
    return options.filter((opt) => matchesMultiTokenQuery(opt, query));
  }, [options, query, selectedOption]);

  // Reset highlighted index whenever filtered list changes
  useEffect(() => {
    if (!isOpen) {
      setActiveIndex(-1);
      return;
    }
    const firstEnabled = filteredOptions.findIndex((opt) => !opt.disabled);
    setActiveIndex(firstEnabled);
  }, [filteredOptions, isOpen]);

  // Close dropdown on outside pointer interaction
  useEffect(() => {
    if (!isOpen) return;
    const handlePointerDown = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setIsOpen(false);
        setQuery(selectedOption?.label ?? '');
      }
    };
    document.addEventListener('mousedown', handlePointerDown);
    return () => document.removeEventListener('mousedown', handlePointerDown);
  }, [isOpen, selectedOption]);

  const selectOption = (option: EntityComboboxOption) => {
    if (option.disabled) return;
    onChange(option.value);
    setQuery(option.label);
    setIsOpen(false);
  };

  const findNextEnabledIndex = (start: number, direction: 1 | -1): number => {
    if (filteredOptions.length === 0) return -1;
    let idx = start;
    for (let step = 0; step < filteredOptions.length; step++) {
      idx = (idx + direction + filteredOptions.length) % filteredOptions.length;
      if (!filteredOptions[idx]?.disabled) return idx;
    }
    return -1;
  };

  const handleKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if (disabled) return;

    if (e.key === 'ArrowDown') {
      e.preventDefault();
      if (!isOpen) {
        setIsOpen(true);
        return;
      }
      setActiveIndex((prev) => findNextEnabledIndex(prev < 0 ? -1 : prev, 1));
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      if (!isOpen) {
        setIsOpen(true);
        return;
      }
      setActiveIndex((prev) => findNextEnabledIndex(prev < 0 ? 0 : prev, -1));
    } else if (e.key === 'Enter' && isOpen) {
      e.preventDefault();
      const candidate = activeIndex >= 0 ? filteredOptions[activeIndex] : undefined;
      if (candidate && !candidate.disabled) {
        selectOption(candidate);
      }
    } else if (e.key === 'Escape' && isOpen) {
      // Stop native <dialog> from closing when Escape is intended to dismiss only the combobox listbox
      e.preventDefault();
      e.stopPropagation();
      setIsOpen(false);
      setQuery(selectedOption?.label ?? '');
    } else if (e.key === 'Tab') {
      setIsOpen(false);
      setQuery(selectedOption?.label ?? '');
    }
  };

  const activeOptionId =
    isOpen && activeIndex >= 0 ? `${listboxId}-opt-${activeIndex}` : undefined;

  return (
    <div ref={containerRef} className={cn('eq-combobox', className)} style={{ position: 'relative' }}>
      {/* Hidden input preserves form serialization of the immutable UUID */}
      <input type="hidden" name={name} value={value} />

      <div style={{ display: 'flex', alignItems: 'center', gap: '0.375rem' }}>
        <Input
          ref={inputRef}
          id={id}
          type="text"
          role="combobox"
          disableAutocorrect
          autoComplete="off"
          aria-expanded={isOpen}
          aria-controls={listboxId}
          aria-autocomplete="list"
          aria-activedescendant={activeOptionId}
          aria-describedby={ariaDescribedBy}
          aria-invalid={ariaInvalid}
          required={required}
          disabled={disabled}
          placeholder={loading ? loadingLabel : placeholder}
          value={query}
          onFocus={() => {
            if (!disabled) setIsOpen(true);
          }}
          onChange={(e) => {
            const nextQuery = e.target.value;
            setQuery(nextQuery);
            setIsOpen(true);
            // Prevent stale UUID submission if user edits text away from the selected label
            if (value && nextQuery !== selectedOption?.label) {
              onChange('');
            }
          }}
          onKeyDown={handleKeyDown}
          style={{ flex: 1 }}
        />
        {value && !disabled ? (
          <button
            type="button"
            className="eq-btn"
            aria-label="Clear selection"
            onClick={() => {
              onChange('');
              setQuery('');
              setIsOpen(true);
              inputRef.current?.focus();
            }}
            style={{ paddingInline: '0.5rem', flexShrink: 0 }}
          >
            Clear
          </button>
        ) : null}
      </div>

      {selectedOption && !isOpen ? (
        <div
          style={{
            marginBlockStart: '0.25rem',
            fontSize: '0.8125rem',
            color: 'var(--text-muted)'
          }}
        >
          {selectedOption.code ? <strong>{selectedOption.code}</strong> : null}
          {selectedOption.code && selectedOption.subtitle ? ' · ' : null}
          {selectedOption.subtitle}
        </div>
      ) : null}

      {isOpen ? (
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
            border: '1px solid var(--border-subtle, #cbd5e1)',
            backgroundColor: 'var(--surface-elevated, #ffffff)',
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
                    if (!option.disabled) setActiveIndex(index);
                  }}
                  onClick={() => selectOption(option)}
                  style={{
                    padding: '0.5rem 0.625rem',
                    borderRadius: '0.25rem',
                    cursor: option.disabled ? 'not-allowed' : 'pointer',
                    opacity: option.disabled ? 0.55 : 1,
                    backgroundColor: isActive
                      ? 'var(--surface-hover, #f1f5f9)'
                      : isSelected
                        ? 'var(--surface-selected, #eff6ff)'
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
                      <span style={{ fontSize: '0.75rem', color: 'var(--status-danger)' }}>
                        {option.disabledReason}
                      </span>
                    ) : option.badge ? (
                      <span style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>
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
      ) : null}
    </div>
  );
}