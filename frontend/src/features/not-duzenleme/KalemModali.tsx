import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { Button } from '@/components/ui/Button'
import { FormAlani } from '@/components/ui/FormAlani'
import { Modal } from '@/components/ui/Modal'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { Uyari } from '@/components/ui/Uyari'
import type { KalemGirdisi } from './api'
import {
  agirlikToplamiHatasi,
  kalemTuruAdi,
  SINAV_PUANI_KATILMAZ_UYARISI,
  sayiYaz,
  sinavPuaniKatilmazMi,
  yeniAgirlikToplami,
} from './notYardimcilari'
import { BOS_KALEM_FORMU, kalemSemasi, type KalemFormuGirdisi } from './semalar'
import type { EkNotKalemi } from './types'

type Props = {
  acik: boolean
  kapat: () => void
  /** Boşsa yeni kalem. */
  kalem: EkNotKalemi | null
  kalemler: EkNotKalemi[]
  maksPuan: number
  kaydet: (k: KalemGirdisi, bitti: () => void) => void
  sil: (k: EkNotKalemi, bitti: () => void) => void
  yukleniyor: boolean
  hata: string | null
}

/** Ek not kalemi ekleme / düzenleme. Ağırlıklar toplamı %100'e ulaşırsa kaydetmeden önce sorar. */
export function KalemModali({ acik, kapat, kalem, kalemler, maksPuan, kaydet, sil, yukleniyor, hata }: Props) {
  const [onayBekleyen, setOnayBekleyen] = useState<KalemGirdisi | null>(null)
  const [silOnayi, setSilOnayi] = useState(false)
  const [yerelHata, setYerelHata] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    reset,
    control,
    formState: { errors },
  } = useForm<KalemFormuGirdisi, unknown, KalemGirdisi>({ resolver: zodResolver(kalemSemasi), defaultValues: BOS_KALEM_FORMU })
  const tur = useWatch({ control, name: 'tur' })
  const agirlikMetni = useWatch({ control, name: 'agirlik' })

  useEffect(() => {
    if (!acik) return
    reset(kalem ? { ad: kalem.ad, tur: kalem.tur, agirlik: kalem.agirlik === null ? '' : String(kalem.agirlik) } : BOS_KALEM_FORMU)
    setOnayBekleyen(null)
    setSilOnayi(false)
    setYerelHata(null)
  }, [acik, kalem, reset])

  const digerToplam = yeniAgirlikToplami(kalemler, kalem?.id ?? null, 'EkPuan', null)
  const tahmini = yeniAgirlikToplami(kalemler, kalem?.id ?? null, tur, Number(agirlikMetni.replace(',', '.')) || 0)
  const bitti = () => kapat()

  const gonder = handleSubmit((k) => {
    const toplam = yeniAgirlikToplami(kalemler, kalem?.id ?? null, k.tur, k.agirlik)
    setYerelHata(agirlikToplamiHatasi(toplam))
    if (agirlikToplamiHatasi(toplam)) return
    if (sinavPuaniKatilmazMi(toplam)) setOnayBekleyen(k)
    else kaydet(k, bitti)
  })

  const formId = 'kalem-formu'
  return (
    <Modal
      acik={acik}
      kapat={kapat}
      baslik={kalem ? `Kalemi Düzenle: ${kalem.ad}` : 'Not Kalemi Ekle'}
      altlik={
        onayBekleyen ? (
          <>
            <Button varyant="ikincil" onClick={() => setOnayBekleyen(null)}>
              Vazgeç
            </Button>
            <Button varyant="tehlike" yukleniyor={yukleniyor} onClick={() => kaydet(onayBekleyen, bitti)}>
              Evet, kaydet
            </Button>
          </>
        ) : silOnayi && kalem ? (
          <>
            <Button varyant="ikincil" onClick={() => setSilOnayi(false)}>
              Vazgeç
            </Button>
            <Button varyant="tehlike" yukleniyor={yukleniyor} onClick={() => sil(kalem, bitti)}>
              Kalemi Sil
            </Button>
          </>
        ) : (
          <>
            {kalem && (
              <Button varyant="hayalet" className="mr-auto text-red-600" onClick={() => setSilOnayi(true)}>
                Sil
              </Button>
            )}
            <Button varyant="ikincil" onClick={kapat}>
              Vazgeç
            </Button>
            <Button type="submit" form={formId} yukleniyor={yukleniyor}>
              {kalem ? 'Kaydet' : 'Kalemi Ekle'}
            </Button>
          </>
        )
      }
    >
      <div className="space-y-4">
        {(yerelHata || hata) && <Uyari tur="hata">{yerelHata ?? hata}</Uyari>}
        {onayBekleyen && (
          <Uyari tur="uyari">
            <p className="font-medium">{SINAV_PUANI_KATILMAZ_UYARISI}</p>
            <p className="mt-1">Ağırlıklı kalemlerin toplamı %100 olacak; düzeltilmiş puan yalnızca kalem notlarından hesaplanır.</p>
          </Uyari>
        )}
        {silOnayi && kalem && (
          <Uyari tur="uyari">
            <strong>{kalem.ad}</strong> kalemi ve {kalem.degerSayisi} öğrencinin bu kalemdeki değeri silinecek.
          </Uyari>
        )}
        <form id={formId} onSubmit={gonder} noValidate className="space-y-4">
          <FormAlani etiket="Kalem Adı" placeholder="Proje, Sunum, Ödev, Bonus..." autoComplete="off" hata={errors.ad?.message} {...register('ad')} />
          <div className="grid gap-4 sm:grid-cols-2">
            <SecimAlani
              etiket="Tür"
              secenekler={(['AgirlikliNot', 'EkPuan'] as const).map((t) => ({ deger: t, etiket: kalemTuruAdi[t] }))}
              {...register('tur')}
            />
            {tur === 'AgirlikliNot' && (
              <FormAlani etiket="Ağırlık (%)" inputMode="decimal" placeholder="30" hata={errors.agirlik?.message} {...register('agirlik')} />
            )}
          </div>
        </form>
        <div className="rounded-md bg-gray-50 px-3 py-2 text-xs text-gray-600">
          {tur === 'AgirlikliNot' ? (
            <>
              <p>
                Öğrenciye 0–100 arası bir not girilir. Düzeltilmiş puan = sınav puanı × (100 − Σ ağırlık)% + Σ (kalem notu × ağırlık%).
              </p>
              <p className="mt-1">
                Diğer ağırlıklı kalemler: %{sayiYaz(digerToplam)} · Bu kalemle toplam: <strong>%{sayiYaz(tahmini)}</strong> · Sınav puanının ağırlığı:{' '}
                <strong>%{sayiYaz(Math.max(0, 100 - tahmini))}</strong>
              </p>
            </>
          ) : (
            <p>
              Değer, ağırlıklı kalemler uygulandıktan sonra doğrudan puana eklenir: {sayiYaz(-maksPuan)} ile +{sayiYaz(maksPuan)} arası (negatif değer ceza).
              Sonuç her zaman 0–{sayiYaz(maksPuan)} aralığına kırpılır.
            </p>
          )}
        </div>
      </div>
    </Modal>
  )
}
