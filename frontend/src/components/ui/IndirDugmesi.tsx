import { useState, type ReactNode } from 'react'
import { Button } from './Button'
import { useToast } from './toast/useToast'

type Props = {
  indir: () => Promise<void>
  children: ReactNode
  varyant?: 'birincil' | 'ikincil'
  title?: string
}

/** Dosya indiren düğme: indirme sürerken döner, hata olursa toast gösterir. */
export function IndirDugmesi({ indir, children, varyant = 'birincil', title }: Props) {
  const toast = useToast()
  const [indiriliyor, setIndiriliyor] = useState(false)
  const tikla = async () => {
    setIndiriliyor(true)
    try {
      await indir()
    } catch (h) {
      toast(h instanceof Error ? h.message : 'Dosya indirilemedi.', 'hata')
    } finally {
      setIndiriliyor(false)
    }
  }

  return (
    <Button varyant={varyant} yukleniyor={indiriliyor} title={title} onClick={() => void tikla()}>
      {children}
    </Button>
  )
}
