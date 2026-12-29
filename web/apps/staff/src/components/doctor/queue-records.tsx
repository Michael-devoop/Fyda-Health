import { useTranslation } from '@fyda/i18n'
import { Link } from '@tanstack/react-router'
import type { ReactNode } from 'react'

export function QueueRecords({
  columns,
  rows,
  isLoading,
  error,
  emptyKey,
}: {
  columns: string[]
  rows: { id: string; visitId: string; patient: string; cells: ReactNode[] }[]
  isLoading: boolean
  error: Error | null
  emptyKey: string
}) {
  const { t } = useTranslation()

  if (isLoading) {
    return (
      <p role="status" className="text-sm text-slate-600">
        {t('common.loading')}
      </p>
    )
  }
  // One patient can be refused (no consent) while the others load fine.
  const alert = error ? (
    <p role="alert" className="text-sm text-red-700">
      {error.message}
    </p>
  ) : null

  if (rows.length === 0) {
    return alert ?? <p className="text-sm text-slate-600">{t(emptyKey)}</p>
  }

  return (
    <div className="flex flex-col gap-3">
      {alert}
    <div className="overflow-x-auto rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] shadow-sm">
      <table className="w-full min-w-[640px] border-collapse text-left text-sm">
        <thead>
          <tr className="border-b border-[#D9E8F5] bg-[#E6F5FF]/60 text-xs font-medium text-[#052337] uppercase">
            <th scope="col" className="px-4 py-3">
              {t('doctor.patient')}
            </th>
            {columns.map((column) => (
              <th key={column} scope="col" className="px-4 py-3">
                {t(column)}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.id} className="border-b border-slate-100 last:border-0">
              <th scope="row" className="px-4 py-3 font-medium">
                <Link
                  to="/doctor/visits/$visitId"
                  params={{ visitId: row.visitId }}
                  className="text-[#0066B3] hover:underline"
                >
                  {row.patient}
                </Link>
              </th>
              {row.cells.map((cell, index) => (
                <td key={columns[index]} className="px-4 py-3 text-slate-700">
                  {cell}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
    </div>
  )
}
