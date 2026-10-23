import { useEffect, useId, useRef, type ReactNode } from 'react'

type ModalProps = {
  acik: boolean
  baslik: string
  kapat: () => void
  children: ReactNode
  /** Alt kısımdaki düğmeler. */
  altlik?: ReactNode
}

/** Ortada açılan iletişim kutusu. Esc ve arka plana tıklama kapatır; açılınca ilk alan odaklanır. */
export function Modal({ acik, baslik, kapat, children, altlik }: ModalProps) {
  const baslikId = useId()
  const kutu = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!acik) return
    const onceki = document.activeElement as HTMLElement | null
    const odak = kutu.current?.querySelector<HTMLElement>('input, select, textarea, button:not([data-kapat])')
    odak?.focus()
    const esc = (e: KeyboardEvent) => e.key === 'Escape' && kapat()
    document.addEventListener('keydown', esc)
    return () => {
      document.removeEventListener('keydown', esc)
      onceki?.focus()
    }
  }, [acik, kapat])

  if (!acik) return null

  return (
    <div className="fixed inset-0 z-40 flex items-center justify-center bg-gray-900/40 p-4" onMouseDown={kapat}>
      <div
        ref={kutu}
        role="dialog"
        aria-modal="true"
        aria-labelledby={baslikId}
        onMouseDown={(e) => e.stopPropagation()}
        className="w-full max-w-lg rounded-lg bg-white shadow-xl"
      >
        <div className="flex items-center justify-between border-b border-gray-100 px-6 py-4">
          <h2 id={baslikId} className="text-base font-semibold">
            {baslik}
          </h2>
          <button
            type="button"
            data-kapat
            onClick={kapat}
            aria-label="Kapat"
            className="rounded-md px-2 py-1 text-gray-400 hover:bg-gray-100 hover:text-gray-600"
          >
            ✕
          </button>
        </div>
        <div className="px-6 py-4">{children}</div>
        {altlik && <div className="flex justify-end gap-2 border-t border-gray-100 px-6 py-4">{altlik}</div>}
      </div>
    </div>
  )
}
