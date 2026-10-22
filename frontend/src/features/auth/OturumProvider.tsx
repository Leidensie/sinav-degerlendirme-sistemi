import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { OTURUM_SONA_ERDI_OLAYI, tokenOku, tokenSil, tokenYaz } from '@/lib/oturumDeposu'
import { benAnahtari, useBen } from './api'
import { OturumContext, type Oturum } from './OturumContext'
import type { GirisYaniti } from './types'

export function OturumProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [token, setToken] = useState(tokenOku)
  const ben = useBen(token !== null)

  const oturumAc = useCallback(
    (yanit: GirisYaniti) => {
      tokenYaz(yanit.token)
      queryClient.setQueryData(benAnahtari, yanit.kullanici)
      setToken(yanit.token)
    },
    [queryClient],
  )

  const cikisYap = useCallback(() => {
    tokenSil()
    queryClient.clear()
    setToken(null)
  }, [queryClient])

  useEffect(() => {
    window.addEventListener(OTURUM_SONA_ERDI_OLAYI, cikisYap)
    return () => window.removeEventListener(OTURUM_SONA_ERDI_OLAYI, cikisYap)
  }, [cikisYap])

  const deger = useMemo<Oturum>(
    () => ({
      kullanici: token ? (ben.data ?? null) : null,
      yukleniyor: token !== null && ben.isPending,
      oturumAc,
      cikisYap,
    }),
    [token, ben.data, ben.isPending, oturumAc, cikisYap],
  )

  return <OturumContext.Provider value={deger}>{children}</OturumContext.Provider>
}
