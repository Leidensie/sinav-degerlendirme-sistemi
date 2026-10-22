import { useCallback, useRef, useState, type ReactNode } from 'react'
import { ToastContext, type ToastTuru } from './ToastContext'

type Toast = { id: number; mesaj: string; tur: ToastTuru }

const SURE_MS = 4000

const turSiniflari: Record<ToastTuru, string> = {
  basari: 'border-l-green-500',
  hata: 'border-l-red-500',
  bilgi: 'border-l-vurgu-500',
}

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toastlar, setToastlar] = useState<Toast[]>([])
  const sayac = useRef(0)

  const kapat = useCallback((id: number) => setToastlar((l) => l.filter((t) => t.id !== id)), [])

  const goster = useCallback(
    (mesaj: string, tur: ToastTuru = 'basari') => {
      const id = ++sayac.current
      setToastlar((l) => [...l, { id, mesaj, tur }])
      window.setTimeout(() => kapat(id), SURE_MS)
    },
    [kapat],
  )

  return (
    <ToastContext.Provider value={goster}>
      {children}
      <div aria-live="polite" className="pointer-events-none fixed top-4 right-4 z-50 flex w-80 flex-col gap-2">
        {toastlar.map((t) => (
          <div
            key={t.id}
            role={t.tur === 'hata' ? 'alert' : 'status'}
            className={`pointer-events-auto flex items-start gap-3 rounded-md border border-l-4 border-gray-200 bg-white px-4 py-3 text-sm shadow-lg ${turSiniflari[t.tur]}`}
          >
            <span className="flex-1">{t.mesaj}</span>
            <button
              type="button"
              onClick={() => kapat(t.id)}
              className="text-gray-400 hover:text-gray-600"
              aria-label="Kapat"
            >
              ×
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}
