import type { Driver } from 'driver.js'
import { useEffect, useRef } from 'react'
import { useLocation, useNavigate } from 'react-router'
import { useOturum } from '@/features/auth/useOturum'
import { TURLAR } from './turMetinleri'
import { baslatilacakTur, gosterilecekAdimlar, hedeflerHazirMi, turGorulduMu, turGorulduYaz, turIstegiOku } from './turSecimi'

/** Sayfa verisi gelene kadar en çok bu kadar beklenir; sonra bulunamayan hedefler ortada gösterilir. */
const EN_FAZLA_BEKLEME_MS = 3000
const YOKLAMA_ARALIGI_MS = 150

/** Görünür (gizli menüde ya da dar ekranda saklanmamış) `data-tur` öğesi. */
function bul(hedef: string): Element | null {
  const oge = document.querySelector(`[data-tur="${hedef}"]`)
  return oge && oge.getClientRects().length > 0 ? oge : null
}

/**
 * Rol tanıtım turu (GEREKSINIMLER-v2 §9). Ana düzende durur: çalışma alanının giriş sayfası ilk kez açıldığında o rolün turunu
 * bir kez başlatır, kullanıcı menüsündeki "Turu Başlat" (gezinme durumu) ile istenince yeniden başlatır.
 */
export function TurYoneticisi() {
  const { kullanici } = useOturum()
  const konum = useLocation()
  const navigate = useNavigate()
  const aktif = useRef<Driver | null>(null)
  const istek = turIstegiOku(konum.state)
  const kullaniciId = kullanici?.id
  const istenen = istek?.turBaslat
  const istekNo = istek?.istekNo

  // Sayfa değişince (geri düğmesi vb.) açık tur kapanır.
  useEffect(
    () => () => {
      aktif.current?.destroy()
      aktif.current = null
    },
    [konum.pathname],
  )

  useEffect(() => {
    if (!kullanici || !kullaniciId) return
    const anahtar = baslatilacakTur(kullanici, konum.pathname, istenen, (a) => turGorulduMu(kullaniciId, a))
    if (!anahtar || aktif.current?.isActive()) return

    const { adimlar } = TURLAR[anahtar]
    const baslangic = Date.now()
    let zamanlayici = 0
    let iptal = false

    const baslat = () => {
      if (!hedeflerHazirMi(adimlar, bul) && Date.now() - baslangic < EN_FAZLA_BEKLEME_MS) {
        zamanlayici = window.setTimeout(baslat, YOKLAMA_ARALIGI_MS)
        return
      }

      void import('./turBaslatici').then(({ turuCalistir }) => {
        if (iptal || aktif.current?.isActive()) return
        turGorulduYaz(kullaniciId, anahtar)
        aktif.current = turuCalistir(gosterilecekAdimlar(adimlar, bul), (tur) => {
          if (aktif.current === tur) aktif.current = null
        })

        // İstek bir kez karşılanır: sayfa yenilenince tur yeniden açılmasın.
        if (istekNo !== undefined) navigate(`${konum.pathname}${konum.search}`, { replace: true, state: null })
      })
    }

    baslat()
    return () => {
      iptal = true
      window.clearTimeout(zamanlayici)
    }
  }, [kullanici, kullaniciId, konum.pathname, konum.search, istenen, istekNo, navigate])

  return null
}
