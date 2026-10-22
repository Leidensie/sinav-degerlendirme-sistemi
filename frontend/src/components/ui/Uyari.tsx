import type { ReactNode } from 'react'

type Tur = 'bilgi' | 'basari' | 'hata' | 'uyari'

const turSiniflari: Record<Tur, string> = {
  bilgi: 'border-blue-200 bg-blue-50 text-blue-800',
  basari: 'border-green-200 bg-green-50 text-green-800',
  hata: 'border-red-200 bg-red-50 text-red-700',
  uyari: 'border-vurgu-400 bg-vurgu-50 text-gray-800',
}

export function Uyari({ tur = 'bilgi', children }: { tur?: Tur; children: ReactNode }) {
  return (
    <div role={tur === 'hata' ? 'alert' : undefined} className={`rounded-md border px-3 py-2 text-sm ${turSiniflari[tur]}`}>
      {children}
    </div>
  )
}
