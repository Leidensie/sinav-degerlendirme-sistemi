import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Button } from '@/components/ui/Button'
import { FormAlani } from '@/components/ui/FormAlani'
import { Modal } from '@/components/ui/Modal'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { useDersOlustur } from './api'
import { donemAdi, ogretimTuruUzunAdi } from './etiketler'
import { dersIstegi, SINIFLAR, yeniDersSemasi, type YeniDersFormu, type YeniDersFormuGirdisi } from './semalar'
import type { Donem, OgretimTuru } from './types'

type Props = {
  acik: boolean
  kapat: () => void
  yil: string
  varsayilanDonem: Donem
}

const ogretimTuruSecenekleri = [
  { deger: '', etiket: 'Belirtilmedi' },
  ...(Object.keys(ogretimTuruUzunAdi) as OgretimTuru[]).map((t) => ({ deger: t, etiket: ogretimTuruUzunAdi[t] })),
]
const sinifSecenekleri = [
  { deger: '', etiket: 'Belirtilmedi' },
  ...SINIFLAR.map((s) => ({ deger: String(s), etiket: `${s}. Sınıf` })),
]
const donemSecenekleri = (['Guz', 'Bahar'] as const).map((d) => ({ deger: d, etiket: donemAdi[d] }))

export function YeniDersModali({ acik, kapat, yil, varsayilanDonem }: Props) {
  const olustur = useDersOlustur()
  const toast = useToast()
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<YeniDersFormuGirdisi, unknown, YeniDersFormu>({
    resolver: zodResolver(yeniDersSemasi),
    values: { kod: '', ad: '', donem: varsayilanDonem, ogretimTuru: '', sinif: '' },
  })

  const kapatVeTemizle = () => {
    reset()
    olustur.reset()
    kapat()
  }

  const gonder = handleSubmit((form) =>
    olustur.mutate(dersIstegi(form, yil), {
      onSuccess: (ders) => {
        toast(`${ders.kod} – ${ders.ad} dersi eklendi`)
        kapatVeTemizle()
      },
    }),
  )

  return (
    <Modal
      acik={acik}
      kapat={kapatVeTemizle}
      baslik="Yeni Ders Ekle"
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapatVeTemizle}>
            Vazgeç
          </Button>
          <Button type="submit" form="yeni-ders-formu" yukleniyor={olustur.isPending}>
            Dersi Ekle
          </Button>
        </>
      }
    >
      <form id="yeni-ders-formu" onSubmit={gonder} noValidate className="space-y-4">
        {olustur.isError && <Uyari tur="hata">{olustur.error.message}</Uyari>}
        <div className="grid gap-4 sm:grid-cols-3">
          <FormAlani etiket="Ders Kodu" placeholder="BİL301" autoComplete="off" hata={errors.kod?.message} {...register('kod')} />
          <FormAlani
            etiket="Ders Adı"
            placeholder="Veri Yapıları"
            autoComplete="off"
            className="sm:col-span-2"
            hata={errors.ad?.message}
            {...register('ad')}
          />
        </div>
        <div className="grid gap-4 sm:grid-cols-3">
          <SecimAlani etiket="Dönem" secenekler={donemSecenekleri} {...register('donem')} />
          <SecimAlani etiket="Öğretim Türü" secenekler={ogretimTuruSecenekleri} {...register('ogretimTuru')} />
          <SecimAlani etiket="Sınıf" secenekler={sinifSecenekleri} {...register('sinif')} />
        </div>
        <p className="text-xs text-gray-500">
          Ders <strong>{yil}</strong> akademik yılına eklenir (üstteki yıl seçiciden değiştirebilirsiniz). Dersi ekleyen siz
          eğitmen olarak atanırsınız. Öğretim türü ve sınıf resmi raporlarda kullanılır.
        </p>
      </form>
    </Modal>
  )
}
