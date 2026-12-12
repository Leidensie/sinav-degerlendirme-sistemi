import type { ReactNode } from 'react'
import type { BilgiAnahtari } from '@/lib/bilgiMetinleri'
import { useBilgiKutusu, type BilgiKutusuDurumu } from './useBilgiKutusu'

const kutuId = (b: BilgiKutusuDurumu) => `bilgi-${b.anahtar}`

/** Başlığın yanındaki "Bilgi" düğmesi. */
export function BilgiDugmesi({ bilgi, className = '' }: { bilgi: BilgiKutusuDurumu; className?: string }) {
  return (
    <button
      type="button"
      onClick={bilgi.degistir}
      aria-expanded={bilgi.acik}
      aria-controls={kutuId(bilgi)}
      data-tur="bilgi-dugmesi"
      title={bilgi.acik ? 'Bilgi kutusunu kapat' : 'Bu sayfa hakkında bilgi'}
      className={`inline-flex shrink-0 items-center gap-1.5 rounded-md border px-2 py-0.5 align-middle text-xs font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-gray-400 print:hidden ${
        bilgi.acik ? 'border-gray-400 bg-gray-100 text-gray-800' : 'border-gray-300 bg-white text-gray-600 hover:bg-gray-50'
      } ${className}`}
    >
      <span aria-hidden className="flex h-3.5 w-3.5 items-center justify-center rounded-full border border-current text-[9px] font-bold leading-none">
        i
      </span>
      Bilgi
    </button>
  )
}

/** Başlığın hemen altında açılan sade bilgi kutusu. */
export function BilgiKutusu({ bilgi }: { bilgi: BilgiKutusuDurumu }) {
  if (!bilgi.acik) return null
  return (
    <div
      id={kutuId(bilgi)}
      role="note"
      className="rounded-md border border-gray-200 border-l-4 border-l-gray-400 bg-gray-50 px-4 py-3 text-sm leading-relaxed text-gray-700 print:hidden"
    >
      {bilgi.metin}
    </div>
  )
}

/** Başlığın yalnız durduğu sayfalar için: başlık, "Bilgi" düğmesi ve altında kutu. */
export function BilgiliBaslik({ anahtar, children }: { anahtar: BilgiAnahtari; children: ReactNode }) {
  const bilgi = useBilgiKutusu(anahtar)
  return (
    <>
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">{children}</h1>
        <BilgiDugmesi bilgi={bilgi} />
      </div>
      <BilgiKutusu bilgi={bilgi} />
    </>
  )
}
