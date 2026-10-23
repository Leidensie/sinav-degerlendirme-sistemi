import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect } from 'react'
import { useForm } from 'react-hook-form'
import { Button } from '@/components/ui/Button'
import { FormAlani } from '@/components/ui/FormAlani'
import { Modal } from '@/components/ui/Modal'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { useDersOlustur } from './api'
import { donemSecenekleri, ogretimTuruSecenekleri, sinifSecenekleri } from './secenekler'
import { BOS_YENI_DERS_FORMU, dersIstegi, yeniDersSemasi, type YeniDersFormu, type YeniDersFormuGirdisi } from './semalar'

type Props = {
  acik: boolean
  kapat: () => void
  yil: string
}

export function YeniDersModali({ acik, kapat, yil }: Props) {
  const olustur = useDersOlustur()
  const toast = useToast()
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<YeniDersFormuGirdisi, unknown, YeniDersFormu>({
    resolver: zodResolver(yeniDersSemasi),
    defaultValues: BOS_YENI_DERS_FORMU,
  })
  const { reset: hatayiTemizle } = olustur

  // Her açılışta tamamen boş başla: önceki giriş, doğrulama mesajları ve sunucu hatası kalmasın.
  useEffect(() => {
    if (acik) {
      reset(BOS_YENI_DERS_FORMU)
      hatayiTemizle()
    }
  }, [acik, reset, hatayiTemizle])

  const kapatVeTemizle = () => {
    reset(BOS_YENI_DERS_FORMU)
    hatayiTemizle()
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
          <FormAlani etiket="Ders Kodu" autoComplete="off" hata={errors.kod?.message} {...register('kod')} />
          <FormAlani
            etiket="Ders Adı"
            autoComplete="off"
            className="sm:col-span-2"
            hata={errors.ad?.message}
            {...register('ad')}
          />
        </div>
        <div className="grid gap-4 sm:grid-cols-3">
          <SecimAlani etiket="Dönem" secenekler={donemSecenekleri} hata={errors.donem?.message} {...register('donem')} />
          <SecimAlani etiket="Öğretim Türü" secenekler={ogretimTuruSecenekleri('')} {...register('ogretimTuru')} />
          <SecimAlani etiket="Sınıf" secenekler={sinifSecenekleri('')} {...register('sinif')} />
        </div>
        <p className="text-xs text-gray-500">
          Ders <strong>{yil}</strong> akademik yılına eklenir (üstteki yıl seçiciden değiştirebilirsiniz). Dersi ekleyen siz
          eğitmen olarak atanırsınız. Öğretim türü ve sınıf resmi raporlarda kullanılır.
        </p>
      </form>
    </Modal>
  )
}
