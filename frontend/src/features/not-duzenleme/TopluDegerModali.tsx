import { useEffect, useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { FormAlani } from '@/components/ui/FormAlani'
import { Uyari } from '@/components/ui/Uyari'
import { degerAyristir, kalemBasligi, sayiYaz } from './notYardimcilari'
import type { EkNotKalemi } from './types'

type Props = {
  acik: boolean
  kapat: () => void
  kalemler: EkNotKalemi[]
  seciliSayisi: number
  uygula: (kalem: EkNotKalemi, deger: number | null, bitti: () => void) => void
  yukleniyor: boolean
  hata: string | null
}

/** "Herkese aynı değer": seçili öğrencilere bir kalemde aynı değer; boş bırakılırsa değerleri silinir. */
export function TopluDegerModali({ acik, kapat, kalemler, seciliSayisi, uygula, yukleniyor, hata }: Props) {
  const [kalemId, setKalemId] = useState('')
  const [metin, setMetin] = useState('')
  const [yerelHata, setYerelHata] = useState<string | null>(null)

  useEffect(() => {
    if (!acik) return
    setKalemId(kalemler[0]?.id ?? '')
    setMetin('')
    setYerelHata(null)
  }, [acik, kalemler])

  const kalem = kalemler.find((k) => k.id === kalemId)
  const gonder = () => {
    if (!kalem) return
    const sonuc = degerAyristir(metin, kalem.degerEnAz, kalem.degerEnFazla)
    if ('hata' in sonuc) {
      setYerelHata(sonuc.hata)
      return
    }
    setYerelHata(null)
    uygula(kalem, sonuc.deger, kapat)
  }

  return (
    <Modal
      acik={acik}
      kapat={kapat}
      baslik="Seçili Öğrencilere Aynı Değer"
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapat}>
            Vazgeç
          </Button>
          <Button yukleniyor={yukleniyor} disabled={!kalem} onClick={gonder}>
            {seciliSayisi} Öğrenciye Uygula
          </Button>
        </>
      }
    >
      <div className="space-y-4 text-sm">
        {(yerelHata || hata) && <Uyari tur="hata">{yerelHata ?? hata}</Uyari>}
        <SecimAlani
          etiket="Kalem"
          value={kalemId}
          onChange={(e) => setKalemId(e.target.value)}
          secenekler={kalemler.map((k) => ({ deger: k.id, etiket: kalemBasligi(k) }))}
        />
        <FormAlani
          etiket={kalem ? `Değer (${sayiYaz(kalem.degerEnAz)} – ${sayiYaz(kalem.degerEnFazla)})` : 'Değer'}
          value={metin}
          inputMode="decimal"
          onChange={(e) => setMetin(e.target.value)}
          onKeyDown={(e) => e.key === 'Enter' && gonder()}
        />
        <p className="text-xs text-gray-500">
          Değer {seciliSayisi} seçili öğrencinin mevcut değerinin yerine yazılır. Boş bırakırsanız bu öğrencilerin kalemdeki değeri silinir.
        </p>
      </div>
    </Modal>
  )
}
