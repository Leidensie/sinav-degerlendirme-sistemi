import { OnayModali } from '@/components/ui/OnayModali'
import { useToast } from '@/components/ui/toast/useToast'
import { sinavTuruAdi } from '@/features/dersler/etiketler'
import type { SinavTuru } from '@/features/dersler/types'
import { useSinavSil } from './api'

/** "Sınavı Sil" (onaylı): taslak ya da tamamlanmış sınav, yüklenen dosyalar ve sihirbaz verisiyle birlikte silinir. */
export function SinavSilModali({ dersId, tur, acik, kapat, silindi }: { dersId: string; tur: SinavTuru; acik: boolean; kapat: () => void; silindi?: () => void }) {
  const sil = useSinavSil(dersId, tur)
  const toast = useToast()
  const kapatVeTemizle = () => {
    sil.reset()
    kapat()
  }
  return (
    <OnayModali
      acik={acik}
      kapat={kapatVeTemizle}
      baslik="Sınavı Sil"
      onayMetni="Evet, Sil"
      yukleniyor={sil.isPending}
      hata={sil.isError ? sil.error.message : null}
      onayla={() =>
        sil.mutate(undefined, {
          onSuccess: () => {
            toast(`${sinavTuruAdi[tur]} sınavı silindi`)
            kapat()
            silindi?.()
          },
        })
      }
    >
      <p>
        <strong>{sinavTuruAdi[tur]}</strong> sınavı; yüklenen dosyalar, cevap anahtarı ve eşleştirmeyle birlikte silinecek.
      </p>
      <p className="text-gray-600">Bu işlem geri alınamaz.</p>
    </OnayModali>
  )
}
