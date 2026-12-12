import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { FormAlani } from '@/components/ui/FormAlani'
import { GeciciSifreKutusu } from '@/components/ui/GeciciSifreKutusu'
import { Modal } from '@/components/ui/Modal'
import { OnayModali } from '@/components/ui/OnayModali'
import { Spinner } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { UNVANLAR } from '@/features/bolum/unvanlar'
import {
  useBaskanAta,
  useBaskanSifreSifirla,
  useBolumKisileri,
  useBolumler,
  useDekanlikIslemi,
  useFakulte,
  type Bolum,
  type GeciciSifre,
} from './api'

/** Dekanlık › Bölümler (GEREKSINIMLER-v2 §1): fakülte adı, bölüm ekleme ve adlandırma, bölüm başkanı atama, başkanın şifresini sıfırlama. */
export function BolumlerSayfasi() {
  const fakulte = useFakulte()
  const bolumler = useBolumler()
  const bilgi = useBilgiKutusu('dekanlikBolumler')
  const [adPenceresi, setAdPenceresi] = useState<{ tur: 'fakulte-adi' | 'bolum-ekle' | 'bolum-adi'; id?: string; ad: string } | null>(null)
  const [baskanBolumu, setBaskanBolumu] = useState<Bolum | null>(null)
  const [sifirlanacak, setSifirlanacak] = useState<Bolum | null>(null)

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center gap-3">
        <div className="mr-auto">
          <div className="flex items-center gap-3">
            <h1 className="text-xl font-semibold">Bölümler</h1>
            <BilgiDugmesi bilgi={bilgi} />
          </div>
          <p className="text-sm text-gray-500">
            {fakulte.data?.ad ?? 'Fakülte'}{' '}
            {fakulte.data && (
              <button type="button" className="ml-1 text-xs text-vurgu-700 hover:underline" onClick={() => setAdPenceresi({ tur: 'fakulte-adi', ad: fakulte.data.ad })}>
                Adı değiştir
              </button>
            )}
          </p>
        </div>
        <Button onClick={() => setAdPenceresi({ tur: 'bolum-ekle', ad: '' })}>Bölüm Ekle</Button>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <Card dolgusuz>
        {bolumler.isPending ? (
          <div className="flex justify-center py-8 text-vurgu-500">
            <Spinner />
          </div>
        ) : bolumler.isError ? (
          <div className="p-4">
            <Uyari tur="hata">{bolumler.error.message}</Uyari>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full text-sm">
              <thead className="bg-gray-50 text-left text-xs font-medium text-gray-500 uppercase">
                <tr>
                  <th className="px-4 py-3">Bölüm</th>
                  <th className="px-4 py-3">Bölüm Başkanı</th>
                  <th className="px-4 py-3 text-right">Kullanıcı</th>
                  <th className="px-4 py-3 text-right">Ders</th>
                  <th className="px-4 py-3 text-right">İşlem</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {bolumler.data.map((b) => (
                  <tr key={b.id}>
                    <td className="px-4 py-3 font-medium">{b.ad}</td>
                    <td className="px-4 py-3">
                      {b.baskan ? (
                        <>
                          <div>
                            {b.baskan.unvan ? `${b.baskan.unvan} ` : ''}
                            {b.baskan.adSoyad}
                          </div>
                          <div className="text-xs text-gray-500">
                            {b.baskan.eposta}
                            {b.baskan.mustChangePassword && ' · ilk şifre değiştirilmedi'}
                            {!b.baskan.aktif && ' · pasif'}
                          </div>
                        </>
                      ) : (
                        <span className="text-gray-400">Atanmadı</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-right tabular-nums">{b.kullaniciSayisi}</td>
                    <td className="px-4 py-3 text-right tabular-nums">{b.dersSayisi}</td>
                    <td className="px-4 py-3">
                      <div className="flex justify-end gap-2 whitespace-nowrap">
                        <Button boyut="kucuk" varyant="ikincil" onClick={() => setAdPenceresi({ tur: 'bolum-adi', id: b.id, ad: b.ad })}>
                          Adı Değiştir
                        </Button>
                        <Button boyut="kucuk" varyant="ikincil" onClick={() => setBaskanBolumu(b)}>
                          {b.baskan ? 'Başkanı Değiştir' : 'Başkan Ata'}
                        </Button>
                        <Button boyut="kucuk" varyant="hayalet" disabled={!b.baskan} onClick={() => setSifirlanacak(b)}>
                          Başkanın Şifresini Sıfırla
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>

      <AdModali durum={adPenceresi} kapat={() => setAdPenceresi(null)} />
      <BaskanAtaModali bolum={baskanBolumu} kapat={() => setBaskanBolumu(null)} />
      <BaskanSifreModali bolum={sifirlanacak} kapat={() => setSifirlanacak(null)} />
    </div>
  )
}

function AdModali({ durum, kapat }: { durum: { tur: 'fakulte-adi' | 'bolum-ekle' | 'bolum-adi'; id?: string; ad: string } | null; kapat: () => void }) {
  const islem = useDekanlikIslemi()
  const toast = useToast()
  const [ad, setAd] = useState('')
  const { reset } = islem

  useEffect(() => {
    if (durum) {
      setAd(durum.ad)
      reset()
    }
  }, [durum, reset])

  const baslik = durum?.tur === 'bolum-ekle' ? 'Bölüm Ekle' : durum?.tur === 'fakulte-adi' ? 'Fakülte Adı' : 'Bölüm Adı'
  const kaydet = () => {
    if (!durum) return
    const i = durum.tur === 'bolum-adi' ? { tur: durum.tur, id: durum.id ?? '', ad } : { tur: durum.tur, ad }
    islem.mutate(i, {
      onSuccess: () => {
        toast(durum.tur === 'bolum-ekle' ? `${ad.trim()} bölümü eklendi` : 'Ad güncellendi')
        kapat()
      },
    })
  }

  return (
    <Modal
      acik={durum !== null}
      kapat={kapat}
      baslik={baslik}
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapat}>
            Vazgeç
          </Button>
          <Button yukleniyor={islem.isPending} disabled={ad.trim().length === 0} onClick={kaydet}>
            Kaydet
          </Button>
        </>
      }
    >
      <div className="space-y-3">
        {islem.isError && <Uyari tur="hata">{islem.error.message}</Uyari>}
        <FormAlani etiket="Ad" autoComplete="off" value={ad} onChange={(e) => setAd(e.target.value)} />
      </div>
    </Modal>
  )
}

const yeniBaskanSemasi = z.object({
  adSoyad: z.string().trim().min(1, 'Ad soyad giriniz.').max(100, 'En fazla 100 karakter.'),
  eposta: z.string().trim().email('Geçerli bir e-posta adresi giriniz.'),
  personelNo: z
    .string()
    .trim()
    .min(1, 'Personel numarası giriniz.')
    .max(20, 'En fazla 20 karakter.')
    .regex(/^[\p{L}\p{N}]+$/u, 'Yalnız harf ve rakam.'),
  unvan: z.string().trim(),
  ogretimElemani: z.boolean(),
})

type YeniBaskanFormu = z.infer<typeof yeniBaskanSemasi>
const BOS_BASKAN: YeniBaskanFormu = { adSoyad: '', eposta: '', personelNo: '', unvan: 'Prof. Dr.', ogretimElemani: true }

function BaskanAtaModali({ bolum, kapat }: { bolum: Bolum | null; kapat: () => void }) {
  const ata = useBaskanAta()
  const kisiler = useBolumKisileri(bolum?.id ?? null)
  const toast = useToast()
  const [yol, setYol] = useState<'mevcut' | 'yeni'>('mevcut')
  const [secili, setSecili] = useState('')
  const [sifre, setSifre] = useState<GeciciSifre | null>(null)
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<YeniBaskanFormu>({ resolver: zodResolver(yeniBaskanSemasi), defaultValues: BOS_BASKAN })
  const { reset: hatayiTemizle } = ata

  useEffect(() => {
    if (bolum) {
      reset(BOS_BASKAN)
      hatayiTemizle()
      setSecili('')
      setSifre(null)
      setYol('mevcut')
    }
  }, [bolum, reset, hatayiTemizle])

  const adaylar = (kisiler.data ?? []).filter((k) => k.id !== bolum?.baskan?.id)

  const bitti = (adSoyad: string, geciciSifre: string | null, eposta: string, kullaniciId: string) => {
    toast(`${adSoyad}, ${bolum?.ad} bölüm başkanı olarak atandı`)
    if (geciciSifre) setSifre({ kullaniciId, adSoyad, eposta, geciciSifre })
    else kapat()
  }

  const gonder =
    yol === 'mevcut'
      ? () =>
          bolum &&
          ata.mutate(
            { bolumId: bolum.id, istek: { kullaniciId: secili } },
            { onSuccess: (s) => bitti(s.bolum.baskan?.adSoyad ?? '', null, '', '') },
          )
      : handleSubmit((f) =>
          bolum
            ? ata.mutate(
                { bolumId: bolum.id, istek: { ...f, unvan: f.unvan || null } },
                { onSuccess: (s) => bitti(f.adSoyad, s.geciciSifre, f.eposta.toLowerCase(), s.bolum.baskan?.id ?? '') },
              )
            : undefined,
        )

  if (sifre) {
    return (
      <Modal acik={bolum !== null} kapat={kapat} baslik="Bölüm Başkanı Hesabı Açıldı" altlik={<Button onClick={kapat}>Tamam</Button>}>
        <GeciciSifreKutusu adSoyad={sifre.adSoyad} eposta={sifre.eposta} sifre={sifre.geciciSifre} />
      </Modal>
    )
  }

  return (
    <Modal
      acik={bolum !== null}
      kapat={kapat}
      baslik={`${bolum?.ad ?? ''} · Bölüm Başkanı`}
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapat}>
            Vazgeç
          </Button>
          <Button yukleniyor={ata.isPending} disabled={yol === 'mevcut' && !secili} onClick={() => void gonder()}>
            Ata
          </Button>
        </>
      }
    >
      <div className="space-y-4 text-sm">
        {ata.isError && <Uyari tur="hata">{ata.error.message}</Uyari>}
        {bolum?.baskan && (
          <p className="text-gray-600">
            Şu anki başkan: <strong>{bolum.baskan.adSoyad}</strong>. Yeni başkan atandığında önceki başkanın başkanlık yetkisi kalkar, hesabı ve dersleri
            korunur.
          </p>
        )}
        <div className="flex gap-4">
          <label className="flex items-center gap-2">
            <input type="radio" checked={yol === 'mevcut'} onChange={() => setYol('mevcut')} /> Bölümdeki bir kullanıcı
          </label>
          <label className="flex items-center gap-2">
            <input type="radio" checked={yol === 'yeni'} onChange={() => setYol('yeni')} /> Yeni hesap aç
          </label>
        </div>
        {yol === 'mevcut' ? (
          adaylar.length === 0 ? (
            <Uyari tur="bilgi">Bu bölümde seçilebilecek kullanıcı yok. Yeni hesap açarak başkan atayın.</Uyari>
          ) : (
            <select
              aria-label="Başkan olacak kullanıcı"
              value={secili}
              onChange={(e) => setSecili(e.target.value)}
              className="w-full rounded-md border border-gray-300 bg-white px-3 py-2"
            >
              <option value="">Kullanıcı seçin…</option>
              {adaylar.map((k) => (
                <option key={k.id} value={k.id}>
                  {k.unvan ? `${k.unvan} ` : ''}
                  {k.adSoyad} ({k.eposta})
                </option>
              ))}
            </select>
          )
        ) : (
          <form onSubmit={(e) => e.preventDefault()} noValidate className="space-y-4">
            <FormAlani etiket="Ad Soyad" autoComplete="off" hata={errors.adSoyad?.message} {...register('adSoyad')} />
            <div className="grid gap-4 sm:grid-cols-2">
              <FormAlani etiket="E-posta" type="email" autoComplete="off" hata={errors.eposta?.message} {...register('eposta')} />
              <FormAlani etiket="Personel No" autoComplete="off" hata={errors.personelNo?.message} {...register('personelNo')} />
            </div>
            <FormAlani etiket="Unvan" list="baskan-unvanlar" autoComplete="off" {...register('unvan')} />
            <datalist id="baskan-unvanlar">
              {UNVANLAR.map((u) => (
                <option key={u} value={u} />
              ))}
            </datalist>
            <label className="flex items-start gap-2">
              <input type="checkbox" className="mt-0.5" {...register('ogretimElemani')} />
              <span>
                <span className="font-medium">Aynı zamanda öğretim elemanı</span>
                <span className="block text-xs text-gray-500">Kendisine ders atanabilir ve ders panosunu kullanır.</span>
              </span>
            </label>
          </form>
        )}
      </div>
    </Modal>
  )
}

function BaskanSifreModali({ bolum, kapat }: { bolum: Bolum | null; kapat: () => void }) {
  const sifirla = useBaskanSifreSifirla()
  const [sonuc, setSonuc] = useState<GeciciSifre | null>(null)
  const { reset } = sifirla

  useEffect(() => {
    if (bolum) {
      setSonuc(null)
      reset()
    }
  }, [bolum, reset])

  if (sonuc) {
    return (
      <Modal acik={bolum !== null} kapat={kapat} baslik="Şifre Sıfırlandı" altlik={<Button onClick={kapat}>Tamam</Button>}>
        <GeciciSifreKutusu adSoyad={sonuc.adSoyad} eposta={sonuc.eposta} sifre={sonuc.geciciSifre} />
      </Modal>
    )
  }

  return (
    <OnayModali
      acik={bolum !== null}
      baslik="Başkanın Şifresini Sıfırla"
      onayMetni="Şifreyi Sıfırla"
      kapat={kapat}
      onayla={() => bolum?.baskan && sifirla.mutate(bolum.baskan.id, { onSuccess: setSonuc })}
      yukleniyor={sifirla.isPending}
      hata={sifirla.isError ? sifirla.error.message : null}
    >
      <p>
        {bolum?.baskan?.adSoyad} için rastgele bir geçici şifre üretilecek. Açık oturumu kapanır ve ilk girişte yeni şifre belirlemesi gerekir.
      </p>
    </OnayModali>
  )
}
