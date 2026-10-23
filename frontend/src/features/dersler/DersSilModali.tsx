import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { useDersSil } from './api'
import { donemAdi } from './etiketler'
import type { DersDetay } from './types'

/** Onaylı silme; yalnızca derste hiç sınav kaydı yoksa açılır. Silinince dersin yılındaki panoya dönülür. */
export function DersSilModali({ ders, acik, kapat }: { ders: DersDetay; acik: boolean; kapat: () => void }) {
  const sil = useDersSil(ders.id)
  const toast = useToast()
  const navigate = useNavigate()

  const kapatVeTemizle = () => {
    sil.reset()
    kapat()
  }

  const onayla = () =>
    sil.mutate(undefined, {
      onSuccess: () => {
        toast(`${ders.kod} – ${ders.ad} dersi silindi`)
        navigate(`/dersler?yil=${ders.yil}`, { replace: true })
      },
    })

  return (
    <Modal
      acik={acik}
      kapat={kapatVeTemizle}
      baslik="Dersi Sil"
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapatVeTemizle}>
            Vazgeç
          </Button>
          <Button varyant="tehlike" yukleniyor={sil.isPending} onClick={onayla}>
            Evet, Sil
          </Button>
        </>
      }
    >
      <div className="space-y-3 text-sm">
        {sil.isError && <Uyari tur="hata">{sil.error.message}</Uyari>}
        <p>
          <strong>
            {ders.kod} – {ders.ad}
          </strong>{' '}
          ({ders.yil} {donemAdi[ders.donem]}) dersi silinecek.
        </p>
        <p className="text-gray-600">Bu işlem geri alınamaz. Derste sınav kaydı olmadığı için silinecek başka veri yok.</p>
      </div>
    </Modal>
  )
}
