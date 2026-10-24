import { useState } from 'react'
import type { DosyaMesaji } from './types'

const ILK_GOSTERILEN = 5

/** Dosya okuma hataları / uyarıları; satır numarasıyla, uzunsa "tümünü göster". */
export function MesajListesi({ mesajlar, tur }: { mesajlar: DosyaMesaji[]; tur: 'hata' | 'uyari' }) {
  const [tumu, setTumu] = useState(false)
  if (mesajlar.length === 0) return null
  const gosterilen = tumu ? mesajlar : mesajlar.slice(0, ILK_GOSTERILEN)
  const renk = tur === 'hata' ? 'border-red-200 bg-red-50 text-red-700' : 'border-vurgu-400 bg-vurgu-50 text-gray-800'
  return (
    <div role={tur === 'hata' ? 'alert' : undefined} className={`rounded-md border px-3 py-2 text-sm ${renk}`}>
      <p className="font-medium">
        {tur === 'hata' ? `${mesajlar.length} hata` : `${mesajlar.length} uyarı`}
        {tur === 'hata' && ' (bu satırlar okunmadı)'}
      </p>
      <ul className="mt-1 space-y-0.5">
        {gosterilen.map((m, i) => (
          <li key={i}>
            {m.satir !== null && <span className="font-mono text-xs font-semibold">Satır {m.satir}: </span>}
            {m.mesaj}
          </li>
        ))}
      </ul>
      {mesajlar.length > ILK_GOSTERILEN && (
        <button type="button" className="mt-1 text-xs font-medium underline" onClick={() => setTumu((t) => !t)}>
          {tumu ? 'Daha az göster' : `Tümünü göster (${mesajlar.length})`}
        </button>
      )}
    </div>
  )
}
