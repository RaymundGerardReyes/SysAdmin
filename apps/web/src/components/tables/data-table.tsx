import { RecordToggle } from './record-toggle';
import { useId, type ReactNode } from 'react';

export interface DataTableColumn<Row> {
  readonly key: string;
  readonly header: string;
  readonly isRowHeader?: boolean;
  readonly secondary?: boolean;
  readonly align?: 'start' | 'end';
  readonly render: (row: Row) => ReactNode;
}

export interface DataTableProps<Row> {
  readonly caption: string;
  readonly rows: ReadonlyArray<Row>;
  readonly getRowKey: (row: Row) => string;
  readonly columns: ReadonlyArray<DataTableColumn<Row>>;
  readonly emptyMessage?: string;
}

export function DataTable<Row>({
  caption,
  rows,
  getRowKey,
  columns,
  emptyMessage = 'No records match the current view.'
}: DataTableProps<Row>) {
  const captionId = useId();
  const expandable = columns.some((col) => col.secondary) && columns.some((col) => col.isRowHeader);

  return (
    <div tabIndex={0} role="region" aria-labelledby={captionId} className="table-wrapper">
      <table className="eq-table">
        <caption
          id={captionId}
          className="border-b border-border-subtle bg-surface-card px-4 py-3.5 text-start text-sm font-semibold tracking-tight text-text-primary"
        >
          {caption}
        </caption>
        <thead>
          <tr>
            {columns.map((col) => (
              <th key={col.key} scope="col" style={{ textAlign: col.align ?? 'start' }}>
                {col.header}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.length === 0 ? (
            <tr>
              <td colSpan={columns.length} className="py-8 text-center text-sm text-text-muted">
                {emptyMessage}
              </td>
            </tr>
          ) : (
            rows.map((row) => (
              <tr key={getRowKey(row)}>
                {columns.map((col) =>
                  col.isRowHeader ? (
                    <th key={col.key} scope="row">
                      <div className="eq-row-heading">
                        <div>{col.render(row)}</div>
                        {expandable && <RecordToggle />}
                      </div>
                    </th>
                  ) : (
                    <td
                      key={col.key}
                      data-label={col.header}
                      className={expandable && col.secondary ? 'eq-secondary' : undefined}
                      style={{ textAlign: col.align ?? 'start' }}
                    >
                      <div>{col.render(row)}</div>
                    </td>
                  )
                )}
              </tr>
            ))
          )}
        </tbody>
      </table>
    </div>
  );
}
