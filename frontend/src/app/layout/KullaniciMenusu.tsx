import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router'
import { useOturum } from '@/features/auth/useOturum'
import { basHarfler } from '@/features/auth/yonlendirme'

export function KullaniciMenusu() {
  const { kullanici, cikisYap } = useOturum()
  const [acik, setAcik] = useState(false)
  const kok = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!acik) return
    const disariTiklama = (e: MouseEvent) => {
      if (!kok.current?.contains(e.target as Node)) setAcik(false)
    }
    const esc = (e: KeyboardEvent) => e.key === 'Escape' && setAcik(false)
    document.addEventListener('mousedown', disariTiklama)
    document.addEventListener('keydown', esc)
    return () => {
      document.removeEventListener('mousedown', disariTiklama)
      document.removeEventListener('keydown', esc)
    }
  }, [acik])

  if (!kullanici) return null

  return (
    <div ref={kok} className="relative">
      <button
        type="button"
        onClick={() => setAcik((a) => !a)}
        aria-expanded={acik}
        aria-haspopup="menu"
        className="flex items-center gap-2 rounded-md px-2 py-1 hover:bg-gray-100"
      >
        <span className="flex h-8 w-8 items-center justify-center rounded-full bg-vurgu-500 text-xs font-semibold text-gray-900">
          {basHarfler(kullanici.adSoyad)}
        </span>
        <span className="hidden text-left leading-tight sm:block">
          <span className="block text-sm font-medium">{kullanici.adSoyad}</span>
          {kullanici.unvan && <span className="block text-xs text-gray-500">{kullanici.unvan}</span>}
        </span>
        <span aria-hidden className="text-xs text-gray-400">▾</span>
      </button>
      {acik && (
        <div role="menu" className="absolute right-0 z-20 mt-1 w-56 rounded-md border border-gray-200 bg-white py-1 shadow-lg">
          <div className="border-b border-gray-100 px-3 py-2 text-xs text-gray-500">{kullanici.eposta}</div>
          <Link
            role="menuitem"
            to="/sifre-degistir"
            onClick={() => setAcik(false)}
            className="block px-3 py-2 text-sm hover:bg-gray-50"
          >
            Şifre Değiştir
          </Link>
          <button
            role="menuitem"
            type="button"
            onClick={cikisYap}
            className="block w-full px-3 py-2 text-left text-sm text-red-600 hover:bg-gray-50"
          >
            Çıkış Yap
          </button>
        </div>
      )}
    </div>
  )
}
