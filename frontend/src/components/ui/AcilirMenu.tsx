import { useCallback, useRef, useState } from 'react'
import { useDisariTiklama } from './useDisariTiklama'

export type MenuOgesi = {
  etiket: string
  tikla: () => void
  /** Varsa öğe pasiftir; metin ipucu olarak gösterilir. */
  pasifNedeni?: string
}

/** "⋮" düğmesiyle açılan işlem menüsü. */
export function AcilirMenu({ etiket, ogeler }: { etiket: string; ogeler: MenuOgesi[] }) {
  const [acik, setAcik] = useState(false)
  const kok = useRef<HTMLDivElement>(null)
  const kapat = useCallback(() => setAcik(false), [])
  useDisariTiklama(kok, acik, kapat)

  return (
    <div ref={kok} className="relative">
      <button
        type="button"
        aria-label={etiket}
        aria-haspopup="menu"
        aria-expanded={acik}
        onClick={() => setAcik((a) => !a)}
        className="rounded-md px-2 py-1 text-lg leading-none text-gray-500 hover:bg-gray-100 hover:text-gray-700"
      >
        ⋮
      </button>
      {acik && (
        <div role="menu" className="absolute right-0 z-20 mt-1 w-56 rounded-md border border-gray-200 bg-white py-1 shadow-lg">
          {ogeler.map((o) => (
            <button
              key={o.etiket}
              role="menuitem"
              type="button"
              disabled={o.pasifNedeni !== undefined}
              title={o.pasifNedeni}
              onClick={() => {
                setAcik(false)
                o.tikla()
              }}
              className="block w-full px-3 py-2 text-left text-sm hover:bg-gray-50 disabled:cursor-not-allowed disabled:text-gray-400 disabled:hover:bg-transparent"
            >
              {o.etiket}
              {o.pasifNedeni && <span className="block text-xs text-gray-400">{o.pasifNedeni}</span>}
            </button>
          ))}
        </div>
      )}
    </div>
  )
}
