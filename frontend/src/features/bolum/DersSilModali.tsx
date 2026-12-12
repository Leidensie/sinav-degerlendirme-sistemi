import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { donemAdi } from '@/features/dersler/etiketler'
import { useBolumDersIslemi, type BolumDersi } from './api'

/** Onaylı silme; sunucu derste sınav kaydı varsa reddeder. */
export function DersSilModali({ ders, kapat }: { ders: BolumDersi | null; kapat: () => void }) {
  const sil = useBolumDersIslemi()
  const toast = useToast()

  const kapatVeTemizle = () => {
    sil.reset()
    kapat()
  }

  const onayla = () =>
    ders &&
    sil.mutate(
      { tur: 'sil', dersId: ders.id },
      {
        onSuccess: () => {
          toast(`${ders.kod} – ${ders.ad} dersi silindi`)
          kapatVeTemizle()
        },
      },
    )

  return (
    <Modal
      acik={ders !== null}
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
        {ders && (
          <p>
            <strong>
              {ders.kod} – {ders.ad}
            </strong>{' '}
            ({ders.yil} {donemAdi[ders.donem]}) dersi silinecek.
          </p>
        )}
        <p className="text-gray-600">Bu işlem geri alınamaz. Sınav kaydı olan ders silinemez.</p>
      </div>
    </Modal>
  )
}
