import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import {
  matchesMultiTokenQuery,
  normalizeComboboxQueryTokens
} from '@/components/ui/entity-combobox-listbox';

const EMPLOYEE_OPTIONS: ReadonlyArray<EntityComboboxOption> = [
  {
    value: '11111111-1111-7111-8111-111111111111',
    label: 'Carlo Mendoza',
    code: 'EMP-101',
    subtitle: 'carlo@company.com \u00b7 Engineering \u00b7 Systems Engineer',
    badge: 'Engineering',
    searchKeywords: 'EMP-101 Carlo Mendoza carlo@company.com Engineering Systems Engineer'
  },
  {
    value: '22222222-2222-7222-8222-222222222222',
    label: 'Ana Reyes',
    code: 'EMP-102',
    subtitle: 'ana.reyes@company.com \u00b7 Finance \u00b7 Terminated',
    badge: 'Terminated',
    searchKeywords: 'EMP-102 Ana Reyes ana.reyes@company.com Finance',
    disabled: true,
    disabledReason: 'Status: Terminated'
  }
];

describe('EntityCombobox @mention normalization and regression guards', () => {
  it('normalizes leading @ only when mentionTrigger="@" and preserves email @', () => {
    expect(normalizeComboboxQueryTokens('@carlo', '@')).toEqual(['carlo']);
    expect(normalizeComboboxQueryTokens('@EMP-101', '@')).toEqual(['emp-101']);
    expect(normalizeComboboxQueryTokens('carlo@company.com', '@')).toEqual(['carlo@company.com']);
    expect(normalizeComboboxQueryTokens('@', '@')).toEqual([]);

    expect(normalizeComboboxQueryTokens('@carlo', false)).toEqual(['@carlo']);
    expect(matchesMultiTokenQuery(EMPLOYEE_OPTIONS[0], '@carlo', { mentionTrigger: false })).toBe(false);
    expect(matchesMultiTokenQuery(EMPLOYEE_OPTIONS[0], '@carlo', { mentionTrigger: '@' })).toBe(true);
    expect(matchesMultiTokenQuery(EMPLOYEE_OPTIONS[0], 'carlo@company.com', { mentionTrigger: '@' })).toBe(true);
  });

  it('filters active employees on @carlo, preserves immutable UUID, emits query updates, and blocks disabled options', () => {
    const onChange = vi.fn();
    const onQueryChange = vi.fn();
    const { container, rerender } = render(
      <EntityCombobox
        id="emp-mention"
        name="employeeId"
        mentionTrigger="@"
        value=""
        onChange={onChange}
        onQueryChange={onQueryChange}
        options={EMPLOYEE_OPTIONS}
      />
    );

    const input = screen.getByRole('combobox');
    fireEvent.focus(input);
    fireEvent.change(input, { target: { value: '@carlo' } });

    expect(onQueryChange).toHaveBeenCalledWith('@carlo');
    expect(screen.getByRole('option', { name: /Carlo Mendoza/i })).toBeInTheDocument();
    expect(screen.queryByRole('option', { name: /Ana Reyes/i })).not.toBeInTheDocument();

    fireEvent.keyDown(input, { key: 'Enter' });
    expect(onChange).toHaveBeenCalledWith('11111111-1111-7111-8111-111111111111');

    rerender(
      <EntityCombobox
        id="emp-mention"
        name="employeeId"
        mentionTrigger="@"
        value="11111111-1111-7111-8111-111111111111"
        onChange={onChange}
        onQueryChange={onQueryChange}
        options={EMPLOYEE_OPTIONS}
      />
    );
    const hidden = container.querySelector('input[type="hidden"][name="employeeId"]') as HTMLInputElement;
    expect(hidden.value).toBe('11111111-1111-7111-8111-111111111111');

    fireEvent.change(input, { target: { value: '@EMP-102' } });
    expect(onChange).toHaveBeenLastCalledWith('');

    const disabledOption = screen.getByRole('option', { name: /Ana Reyes/i });
    expect(disabledOption).toHaveAttribute('aria-disabled', 'true');
    fireEvent.click(disabledOption);
    expect(onChange).toHaveBeenLastCalledWith('');
  });
});
