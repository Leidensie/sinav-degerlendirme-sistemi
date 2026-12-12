import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect } from 'react'
import { useForm } from 'react-hook-form'
import { Button } from '@/components/ui/Button'
import { FormAlani } from '@/components/ui/FormAlani'
import { Modal } from '@/components/ui/Modal'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { donemAdi } from '@/features/dersler/etiketler'
import { ogretimTuruSecenekleri, sinifSecenekleri } from '@/features/dersler/secenekler'
import { useBolumDersIslemi, useBolumKullanicilari, type AcikDonem } from './api'
import { BOS_BOLUM_DERS_FORMU, bolumDersIstegi, donemDegeri, bolumDersSemasi, type BolumDersFormu, type BolumDersFormuGirdisi } from './semalar'

type Props = {
  acik: boolean
  kapat: () => void
  /** Yalnız Dekanlığın açtığı (durumu Açık) dönemlere ders eklenir. */
  acikDonemler: AcikDonem[]
}

export function YeniDersModali({ acik, kapat, acikDonemler }: Props) {
  const islem = useBolumDersIslemi()
  const kullanicilar = useBolumKullanicilari()
  const toast = useToast()
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<BolumDersFormuGirdisi, unknown, BolumDersFormu>({
    resolver: zodResolver(bolumDersSemasi),
    defaultValues: BOS_BOLUM_DERS_FORMU,
  })
  const { reset: hatayiTemizle } = islem

  useEffect(() => {
    if (acik) {
      reset(BOS_BOLUM_DERS_FORMU)
      hatayiTemizle()
    }
  }, [acik, reset, hatayiTemizle])

  const egitmenler = (kullanicilar.data ?? []).filter((k) => k.aktif && k.ogretimElemani)

  const gonder = handleSubmit((form) =>
    islem.mutate(
      { tur: 'ekle', istek: bolumDersIstegi(form) },
      {
        onSuccess: () => {
          toast(`${form.kod} – ${form.ad} dersi eklendi`)
          kapat()
        },
      },
    ),
  )

  return (
    <Modal
      acik={acik}
      kapat={kapat}
      baslik="Yeni Ders Ekle"
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapat}>
            Vazgeç
          </Button>
          <Button type="submit" form="yeni-ders-formu" yukleniyor={islem.isPending} disabled={acikDonemler.length === 0}>
            Dersi Ekle
          </Button>
        </>
      }
    >
      <form id="yeni-ders-formu" onSubmit={gonder} noValidate className="space-y-4">
        {islem.isError && <Uyari tur="hata">{islem.error.message}</Uyari>}
        {acikDonemler.length === 0 && <Uyari tur="uyari">Açık akademik dönem yok. Ders eklemek için önce Dekanlığın dönemi açması gerekir.</Uyari>}
        <div className="grid gap-4 sm:grid-cols-3">
          <FormAlani etiket="Ders Kodu" autoComplete="off" hata={errors.kod?.message} {...register('kod')} />
          <FormAlani etiket="Ders Adı" autoComplete="off" className="sm:col-span-2" hata={errors.ad?.message} {...register('ad')} />
        </div>
        <div className="grid gap-4 sm:grid-cols-3">
          <SecimAlani
            etiket="Dönem"
            secenekler={[{ deger: '', etiket: 'Seçiniz' }, ...acikDonemler.map((d) => ({ deger: donemDegeri(d), etiket: `${d.yil} ${donemAdi[d.donem]}` }))]}
            hata={errors.donem?.message}
            {...register('donem')}
          />
          <SecimAlani etiket="Öğretim Türü" secenekler={ogretimTuruSecenekleri('')} {...register('ogretimTuru')} />
          <SecimAlani etiket="Sınıf" secenekler={sinifSecenekleri('')} {...register('sinif')} />
        </div>
        <SecimAlani
          etiket="Eğitmen"
          secenekler={[
            { deger: '', etiket: 'Sonra atanacak' },
            ...egitmenler.map((k) => ({ deger: k.id, etiket: `${k.unvan ? `${k.unvan} ` : ''}${k.adSoyad}` })),
          ]}
          {...register('egitmenId')}
        />
        <p className="text-xs text-gray-500">Eğitmen bölümünüzdeki öğretim elemanlarından seçilir. Öğretim türü ve sınıf resmi raporlarda kullanılır.</p>
      </form>
    </Modal>
  )
}
