import { Fragment } from 'react'
import { Link } from 'react-router'

export type BreadcrumbOgesi = { etiket: string; yol?: string }

/** Sınav Değerlendirme Sistemi › Ders › Sınav Türü › Sayfa (GEREKSINIMLER §13). Son öğe bağlantısızdır. */
export function Breadcrumb({ ogeler }: { ogeler: BreadcrumbOgesi[] }) {
  const tum: BreadcrumbOgesi[] = [{ etiket: 'Sınav Değerlendirme Sistemi', yol: '/dersler' }, ...ogeler]
  return (
    <nav aria-label="Konum" className="text-sm text-gray-500">
      <ol className="flex flex-wrap items-center gap-1.5">
        {tum.map((o, i) => {
          const son = i === tum.length - 1
          return (
            <Fragment key={`${i}-${o.etiket}`}>
              {i > 0 && (
                <li aria-hidden className="text-gray-300">
                  ›
                </li>
              )}
              <li>
                {o.yol && !son ? (
                  <Link to={o.yol} className="hover:text-gray-700 hover:underline">
                    {o.etiket}
                  </Link>
                ) : (
                  <span aria-current={son ? 'page' : undefined} className={son ? 'font-medium text-gray-700' : undefined}>
                    {o.etiket}
                  </span>
                )}
              </li>
            </Fragment>
          )
        })}
      </ol>
    </nav>
  )
}
