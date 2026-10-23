import type { ReactNode } from 'react'
import { Button } from './Button'
import { Modal } from './Modal'
import { Uyari } from './Uyari'

type OnayModaliProps = {
  acik: boolean
  baslik: string
  children: ReactNode
  onayMetni: string
  kapat: () => void
  onayla: () => void
  yukleniyor?: boolean
  hata?: string | null
  tehlikeli?: boolean
}

/** "Emin misiniz?" penceresi (Sıfırla, Sil). */
export function OnayModali({ acik, baslik, children, onayMetni, kapat, onayla, yukleniyor, hata, tehlikeli = true }: OnayModaliProps) {
  return (
    <Modal
      acik={acik}
      kapat={kapat}
      baslik={baslik}
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapat}>
            Vazgeç
          </Button>
          <Button varyant={tehlikeli ? 'tehlike' : 'birincil'} yukleniyor={yukleniyor} onClick={onayla}>
            {onayMetni}
          </Button>
        </>
      }
    >
      <div className="space-y-3 text-sm">
        {hata && <Uyari tur="hata">{hata}</Uyari>}
        {children}
      </div>
    </Modal>
  )
}
