import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { apiPost } from '@/lib/api'
import { OTURUM_SONA_ERDI_OLAYI, tokenOku, tokenSil, tokenYaz } from '@/lib/oturumDeposu'
import { benAnahtari, useBen } from './api'
import { OturumContext, type Oturum } from './OturumContext'
import type { GirisYaniti } from './types'

export function OturumProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [token, setToken] = useState(tokenOku)
  const [elleCikildi, setElleCikildi] = useState(false)
  const ben = useBen(token !== null)

  const oturumAc = useCallback(
    (yanit: GirisYaniti) => {
      tokenYaz(yanit.token)
      queryClient.setQueryData(benAnahtari, yanit.kullanici)
      setToken(yanit.token)
      setElleCikildi(false)
    },
    [queryClient],
  )

  const oturumuKapat = useCallback(() => {
    tokenSil()
    queryClient.clear()
    setToken(null)
  }, [queryClient])

  const cikisYap = useCallback(() => {
    // Çıkış işlem kaydına yazılsın diye sunucuya bildirilir; yanıt beklenmez, hata çıkışı engellemez.
    void apiPost('/auth/cikis').catch(() => undefined)
    oturumuKapat()
    setElleCikildi(true)
  }, [oturumuKapat])

  useEffect(() => {
    window.addEventListener(OTURUM_SONA_ERDI_OLAYI, oturumuKapat)
    return () => window.removeEventListener(OTURUM_SONA_ERDI_OLAYI, oturumuKapat)
  }, [oturumuKapat])

  const deger = useMemo<Oturum>(
    () => ({
      kullanici: token ? (ben.data ?? null) : null,
      yukleniyor: token !== null && ben.isPending,
      oturumAc,
      elleCikildi,
      cikisYap,
    }),
    [token, ben.data, ben.isPending, oturumAc, elleCikildi, cikisYap],
  )

  return <OturumContext.Provider value={deger}>{children}</OturumContext.Provider>
}
