import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Button } from '@/components/ui/Button'
import { FormAlani } from '@/components/ui/FormAlani'
import { Modal } from '@/components/ui/Modal'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { donemAdi } from '@/features/dersler/etiketler'
import { ogretimTuruSecenekleri, sinifSecenekleri } from '@/features/dersler/secenekler'
import { dersDuzenleFormu, dersDuzenleSemasi, dersGuncelleIstegi, type DersDuzenleFormu } from '@/features/dersler/semalar'
import { useBolumDersIslemi, type BolumDersi } from './api'

/** Ad, öğretim türü ve sınıf düzenlenir; kod ve dönem salt okunur. */
export function DersDuzenleModali({ ders, kapat }: { ders: BolumDersi | null; kapat: () => void }) {
  const guncelle = useBolumDersIslemi()
  const toast = useToast()
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<DersDuzenleFormu>({ resolver: zodResolver(dersDuzenleSemasi), values: ders ? dersDuzenleFormu(ders) : undefined })

  const kapatVeTemizle = () => {
    reset()
    guncelle.reset()
    kapat()
  }

  const gonder = handleSubmit((form) =>
    ders &&
    guncelle.mutate({ tur: 'guncelle', dersId: ders.id, istek: dersGuncelleIstegi(form) }, {
      onSuccess: () => {
        toast('Ders bilgileri güncellendi')
        kapatVeTemizle()
      },
    }),
  )

  return (
    <Modal
      acik={ders !== null}
      kapat={kapatVeTemizle}
      baslik="Dersi Düzenle"
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapatVeTemizle}>
            Vazgeç
          </Button>
          <Button type="submit" form="ders-duzenle-formu" yukleniyor={guncelle.isPending}>
            Kaydet
          </Button>
        </>
      }
    >
      <form id="ders-duzenle-formu" onSubmit={gonder} noValidate className="space-y-4">
        {guncelle.isError && <Uyari tur="hata">{guncelle.error.message}</Uyari>}
        <div className="grid gap-4 sm:grid-cols-3">
          <FormAlani etiket="Ders Kodu" value={ders?.kod ?? ''} readOnly disabled />
          <FormAlani
            etiket="Ders Adı"
            autoComplete="off"
            className="sm:col-span-2"
            hata={errors.ad?.message}
            {...register('ad')}
          />
        </div>
        <div className="grid gap-4 sm:grid-cols-3">
          <FormAlani etiket="Dönem" value={ders ? `${ders.yil} ${donemAdi[ders.donem]}` : ''} readOnly disabled />
          <SecimAlani etiket="Öğretim Türü" secenekler={ogretimTuruSecenekleri('Belirtilmedi')} {...register('ogretimTuru')} />
          <SecimAlani etiket="Sınıf" secenekler={sinifSecenekleri('Belirtilmedi')} {...register('sinif')} />
        </div>
        <p className="text-xs text-gray-500">Ders kodu ve dönemi değiştirilemez.</p>
      </form>
    </Modal>
  )
}
