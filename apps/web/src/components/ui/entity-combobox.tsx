'use client';

import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent } from 'react';
import { cn } from '@/lib/utils/cn';
import { Input } from './input';
import {
  EntityComboboxListbox,
  findNextEnabledOptionIndex,
  matchesMultiTokenQuery
} from './entity-combobox-listbox';

export interface EntityComboboxOption {
  readonly value: string;
  readonly label: string;
  readonly code?: string;
  readonly subtitle?: string;
  readonly badge?: string;
  readonly searchKeywords?: string;
  readonly disabled?: boolean;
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

  const handleKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if (disabled) return;

    if (e.key === 'ArrowDown') {
      e.preventDefault();
      if (!isOpen) {
        setIsOpen(true);
        return;
      }
      setActiveIndex((prev) => findNextEnabledOptionIndex(filteredOptions, prev < 0 ? -1 : prev, 1));
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      if (!isOpen) {
        setIsOpen(true);
        return;
      }
      setActiveIndex((prev) => findNextEnabledOptionIndex(filteredOptions, prev < 0 ? 0 : prev, -1));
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
        <EntityComboboxListbox
          listboxId={listboxId}
          value={value}
          loading={loading}
          loadingLabel={loadingLabel}
          emptyLabel={emptyLabel}
          filteredOptions={filteredOptions}
          activeIndex={activeIndex}
          onHoverOption={setActiveIndex}
          onSelectOption={selectOption}
        />
      ) : null}
    </div>
  );
}