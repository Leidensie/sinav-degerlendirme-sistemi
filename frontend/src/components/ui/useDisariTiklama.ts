import { useEffect, type RefObject } from 'react'

/** Açıkken öğenin dışına tıklanınca ya da Esc'ye basılınca kapat() çağrılır (menüler için). */
export function useDisariTiklama(kok: RefObject<HTMLElement | null>, acik: boolean, kapat: () => void) {
  useEffect(() => {
    if (!acik) return
    const disariTiklama = (e: MouseEvent) => {
      if (!kok.current?.contains(e.target as Node)) kapat()
    }
    const esc = (e: KeyboardEvent) => e.key === 'Escape' && kapat()
    document.addEventListener('mousedown', disariTiklama)
    document.addEventListener('keydown', esc)
    return () => {
      document.removeEventListener('mousedown', disariTiklama)
      document.removeEventListener('keydown', esc)
    }
  }, [kok, acik, kapat])
}
