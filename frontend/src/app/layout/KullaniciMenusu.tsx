import { useCallback, useRef, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { useDisariTiklama } from '@/components/ui/useDisariTiklama'
import { useOturum } from '@/features/auth/useOturum'
import { basHarfler, calismaAlanlari, DERS_ROLLERI, rolEtiketleri, rollerdenBiriVar } from '@/features/auth/yonlendirme'
import { menudenTur, TUR_SAYFALARI, type TurIstegi } from '@/features/tur/turSecimi'

export function KullaniciMenusu() {
  const { kullanici, cikisYap } = useOturum()
  const [acik, setAcik] = useState(false)
  const kok = useRef<HTMLDivElement>(null)
  const konum = useLocation()
  const navigate = useNavigate()

  const kapat = useCallback(() => setAcik(false), [])
  useDisariTiklama(kok, acik, kapat)

  if (!kullanici) return null
  const tur = menudenTur(kullanici, konum.pathname)

  return (
    <div ref={kok} data-tur="kullanici-menusu" className="relative">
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
        <div role="menu" className="absolute right-0 z-20 mt-1 w-64 rounded-md border border-gray-200 bg-white py-1 shadow-lg">
          <div className="border-b border-gray-100 px-3 py-2 text-xs text-gray-500">
            <div>{kullanici.eposta}</div>
            <div className="mt-1 text-gray-700">{rolEtiketleri(kullanici).join(', ')}</div>
            {kullanici.bolumAdi && <div>{kullanici.bolumAdi}</div>}
          </div>
          {calismaAlanlari(kullanici).length > 1 &&
            calismaAlanlari(kullanici).map((a) => (
              <Link
                key={a.yol}
                role="menuitem"
                to={a.yol}
                onClick={() => setAcik(false)}
                className="block px-3 py-2 text-sm hover:bg-gray-50 md:hidden"
              >
                {a.etiket}
              </Link>
            ))}
          {rollerdenBiriVar(kullanici, DERS_ROLLERI) && (
            <Link
              role="menuitem"
              to="/islem-kayitlari"
              onClick={() => setAcik(false)}
              className="block px-3 py-2 text-sm hover:bg-gray-50"
            >
              İşlem Kayıtlarım
            </Link>
          )}
          {tur && (
            <button
              role="menuitem"
              type="button"
              onClick={() => {
                setAcik(false)
                navigate(TUR_SAYFALARI[tur], { state: { turBaslat: tur, istekNo: Date.now() } satisfies TurIstegi })
              }}
              className="block w-full px-3 py-2 text-left text-sm hover:bg-gray-50"
            >
              Turu Başlat
            </button>
          )}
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
