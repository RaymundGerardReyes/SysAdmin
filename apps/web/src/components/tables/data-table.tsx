import { useId, type ReactNode } from 'react';

export interface DataTableColumn<Row> {
  readonly key: string;
  readonly header: string;
  readonly isRowHeader?: boolean;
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

  return (
    <div tabIndex={0} role="region" aria-labelledby={captionId} className="table-wrapper">
      <table className="eq-table">
        <caption
          id={captionId}
          style={{
            textAlign: 'start',
            fontWeight: 700,
            padding: '0.875rem 1rem',
            borderBlockEnd: '1px solid var(--border-subtle)'
          }}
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
              <td colSpan={columns.length} style={{ color: 'var(--text-muted)' }}>
                {emptyMessage}
              </td>
            </tr>
          ) : (
            rows.map((row) => (
              <tr key={getRowKey(row)}>
                {columns.map((col) =>
                  col.isRowHeader ? (
                    <th key={col.key} scope="row">
                      {col.render(row)}
                    </th>
                  ) : (
                    <td key={col.key} data-label={col.header} style={{ textAlign: col.align ?? 'start' }}>
                      {col.render(row)}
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
