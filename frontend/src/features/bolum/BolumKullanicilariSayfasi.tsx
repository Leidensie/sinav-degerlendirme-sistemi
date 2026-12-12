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
import type { GeciciSifre } from '@/features/admin/api'
import { useOturum } from '@/features/auth/useOturum'
import {
  useBolumKullaniciEkle,
  useBolumKullaniciIslemi,
  useBolumKullanicilari,
  useBolumSifreSifirla,
  type BolumKullaniciIslemi,
  type BolumKullanicisi,
} from './api'
import { UNVANLAR } from './unvanlar'

/**
 * Bölüm başkanı › Bölüm Kullanıcıları (GEREKSINIMLER-v2 §1, §2): öğretim elemanı ve yardımcı hesabı açma (rastgele geçici şifre),
 * roller, pasifleştirme, şifre sıfırlama. Bölüm başkanının kendi şifresini Dekanlık sıfırlar.
 */
export function BolumKullanicilariSayfasi() {
  const kullanicilar = useBolumKullanicilari()
  const [ekleAcik, setEkleAcik] = useState(false)
  const bilgi = useBilgiKutusu('bolumKullanicilar')

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">Bölüm Kullanıcıları</h1>
        <BilgiDugmesi bilgi={bilgi} className="mr-auto" />
        <Button onClick={() => setEkleAcik(true)}>Kullanıcı Ekle</Button>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <Card dolgusuz>
        {kullanicilar.isPending ? (
          <div className="flex justify-center py-8 text-vurgu-500">
            <Spinner />
          </div>
        ) : kullanicilar.isError ? (
          <div className="p-4">
            <Uyari tur="hata">{kullanicilar.error.message}</Uyari>
          </div>
        ) : (
          <KullaniciTablosu kullanicilar={kullanicilar.data} />
        )}
      </Card>

      <KullaniciEkleModali acik={ekleAcik} kapat={() => setEkleAcik(false)} />
    </div>
  )
}

const rozet = (renk: string, metin: string) => <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${renk}`}>{metin}</span>

function KullaniciTablosu({ kullanicilar }: { kullanicilar: BolumKullanicisi[] }) {
  const { kullanici: ben } = useOturum()
  const islem = useBolumKullaniciIslemi()
  const sifirla = useBolumSifreSifirla()
  const toast = useToast()
  const [onay, setOnay] = useState<{ islem: BolumKullaniciIslemi; baslik: string; metin: string; onayMetni: string } | null>(null)
  const [sifirlanacak, setSifirlanacak] = useState<BolumKullanicisi | null>(null)
  const [sifre, setSifre] = useState<GeciciSifre | null>(null)

  const rolSor = (k: BolumKullanicisi, rol: 'ogretimElemani' | 'yardimci') => {
    const yeni = { ogretimElemani: k.ogretimElemani, yardimci: k.yardimci, [rol]: !k[rol] }
    const ad = rol === 'ogretimElemani' ? 'öğretim elemanı' : 'yardımcı öğretim elemanı'
    setOnay({
      islem: { tur: 'roller', id: k.id, ...yeni },
      baslik: k[rol] ? 'Rolü Kaldır' : 'Rol Ver',
      metin: k[rol] ? `${k.adSoyad} kişisinin ${ad} rolü kaldırılacak.` : `${k.adSoyad} kişisine ${ad} rolü verilecek.`,
      onayMetni: k[rol] ? 'Kaldır' : 'Ver',
    })
    islem.reset()
  }

  const aktiflikSor = (k: BolumKullanicisi) => {
    setOnay({
      islem: { tur: k.aktif ? 'pasiflestir' : 'aktiflestir', id: k.id },
      baslik: k.aktif ? 'Kullanıcıyı Pasifleştir' : 'Kullanıcıyı Aktifleştir',
      metin: k.aktif
        ? `${k.adSoyad} sisteme giriş yapamayacak, açık oturumu kapanır. Dersleri ve sınav kayıtları silinmez.`
        : `${k.adSoyad} yeniden giriş yapabilecek.`,
      onayMetni: k.aktif ? 'Pasifleştir' : 'Aktifleştir',
    })
    islem.reset()
  }

  const onayla = () =>
    onay &&
    islem.mutate(onay.islem, {
      onSuccess: (k) => {
        toast(`${k.adSoyad}: işlem tamamlandı`)
        setOnay(null)
      },
    })

  return (
    <>
      <div className="overflow-x-auto">
        <table className="min-w-full text-sm">
          <thead className="bg-gray-50 text-left text-xs font-medium text-gray-500 uppercase">
            <tr>
              <th className="px-4 py-3">Ad Soyad</th>
              <th className="px-4 py-3">E-posta</th>
              <th className="px-4 py-3">Rol</th>
              <th className="px-4 py-3">Durum</th>
              <th className="px-4 py-3 text-right">Ders</th>
              <th className="px-4 py-3 text-right">İşlem</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-100">
            {kullanicilar.map((k) => {
              const kendisi = k.id === ben?.id
              return (
                <tr key={k.id} className={k.aktif ? '' : 'bg-gray-50 text-gray-500'}>
                  <td className="px-4 py-3">
                    <div className="font-medium">{k.adSoyad}</div>
                    <div className="text-xs text-gray-500">
                      {k.unvan ? `${k.unvan} · ` : ''}
                      {k.personelNo}
                    </div>
                  </td>
                  <td className="px-4 py-3">{k.eposta}</td>
                  <td className="px-4 py-3">
                    <div className="flex flex-wrap gap-1">
                      {k.bolumBaskani && rozet('bg-vurgu-100 text-gray-800', 'Bölüm Başkanı')}
                      {k.ogretimElemani && rozet('bg-sky-100 text-sky-800', 'Öğretim Elemanı')}
                      {k.yardimci && rozet('bg-violet-100 text-violet-800', 'Yardımcı')}
                    </div>
                  </td>
                  <td className="px-4 py-3">
                    {k.aktif ? <span className="text-green-700">Aktif</span> : rozet('bg-gray-200 text-gray-700', 'Pasif')}
                    {k.mustChangePassword && <div className="text-xs text-gray-500">Geçici şifre değiştirilmedi</div>}
                  </td>
                  <td className="px-4 py-3 text-right text-xs whitespace-nowrap tabular-nums">
                    {k.dersSayisi > 0 && <div>{k.dersSayisi} eğitmen</div>}
                    {k.yardimciDersSayisi > 0 && <div>{k.yardimciDersSayisi} yardımcı</div>}
                    {k.dersSayisi + k.yardimciDersSayisi === 0 && '0'}
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex flex-wrap justify-end gap-2">
                      <Button boyut="kucuk" varyant="ikincil" onClick={() => rolSor(k, 'ogretimElemani')}>
                        {k.ogretimElemani ? 'Öğretim Elemanlığını Kaldır' : 'Öğretim Elemanı Yap'}
                      </Button>
                      <Button boyut="kucuk" varyant="ikincil" onClick={() => rolSor(k, 'yardimci')}>
                        {k.yardimci ? 'Yardımcılığı Kaldır' : 'Yardımcı Yap'}
                      </Button>
                      <Button
                        boyut="kucuk"
                        varyant="ikincil"
                        disabled={kendisi || k.bolumBaskani}
                        title={k.bolumBaskani ? 'Bölüm başkanının şifresini Dekanlık sıfırlar' : undefined}
                        onClick={() => {
                          sifirla.reset()
                          setSifirlanacak(k)
                        }}
                      >
                        Şifre Sıfırla
                      </Button>
                      <Button
                        boyut="kucuk"
                        varyant={k.aktif ? 'hayalet' : 'ikincil'}
                        disabled={kendisi}
                        title={kendisi ? 'Kendi hesabınızı pasifleştiremezsiniz' : undefined}
                        onClick={() => aktiflikSor(k)}
                      >
                        {k.aktif ? 'Pasifleştir' : 'Aktifleştir'}
                      </Button>
                    </div>
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
      <OnayModali
        acik={onay !== null}
        baslik={onay?.baslik ?? ''}
        onayMetni={onay?.onayMetni ?? ''}
        kapat={() => setOnay(null)}
        onayla={onayla}
        yukleniyor={islem.isPending}
        hata={islem.isError ? islem.error.message : null}
        tehlikeli={onay?.islem.tur === 'pasiflestir'}
      >
        <p>{onay?.metin}</p>
      </OnayModali>
      <OnayModali
        acik={sifirlanacak !== null && sifre === null}
        baslik="Şifre Sıfırla"
        onayMetni="Şifreyi Sıfırla"
        kapat={() => setSifirlanacak(null)}
        onayla={() =>
          sifirlanacak &&
          sifirla.mutate(sifirlanacak.id, {
            onSuccess: (s) => {
              setSifre(s)
              setSifirlanacak(null)
            },
          })
        }
        yukleniyor={sifirla.isPending}
        hata={sifirla.isError ? sifirla.error.message : null}
      >
        <p>{sifirlanacak?.adSoyad} için rastgele bir geçici şifre üretilecek. Açık oturumu kapanır ve ilk girişte yeni şifre belirlemesi gerekir.</p>
      </OnayModali>
      <Modal acik={sifre !== null} kapat={() => setSifre(null)} baslik="Şifre Sıfırlandı" altlik={<Button onClick={() => setSifre(null)}>Tamam</Button>}>
        {sifre && <GeciciSifreKutusu adSoyad={sifre.adSoyad} eposta={sifre.eposta} sifre={sifre.geciciSifre} />}
      </Modal>
    </>
  )
}

const ekleSemasi = z
  .object({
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
    yardimci: z.boolean(),
  })
  .refine((f) => f.ogretimElemani || f.yardimci, { message: 'En az bir rol seçiniz.', path: ['yardimci'] })

type EkleFormu = z.infer<typeof ekleSemasi>
const BOS_FORM: EkleFormu = { adSoyad: '', eposta: '', personelNo: '', unvan: 'Dr. Öğr. Üyesi', ogretimElemani: true, yardimci: false }

function KullaniciEkleModali({ acik, kapat }: { acik: boolean; kapat: () => void }) {
  const ekle = useBolumKullaniciEkle()
  const [sonuc, setSonuc] = useState<{ adSoyad: string; eposta: string; sifre: string } | null>(null)
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<EkleFormu>({ resolver: zodResolver(ekleSemasi), defaultValues: BOS_FORM })
  const { reset: hatayiTemizle } = ekle

  useEffect(() => {
    if (acik) {
      reset(BOS_FORM)
      hatayiTemizle()
      setSonuc(null)
    }
  }, [acik, reset, hatayiTemizle])

  const gonder = handleSubmit((f) =>
    ekle.mutate(
      { ...f, unvan: f.unvan || null },
      { onSuccess: (s) => setSonuc({ adSoyad: s.kullanici.adSoyad, eposta: s.kullanici.eposta, sifre: s.geciciSifre }) },
    ),
  )

  if (sonuc) {
    return (
      <Modal acik={acik} kapat={kapat} baslik="Kullanıcı Eklendi" altlik={<Button onClick={kapat}>Tamam</Button>}>
        <GeciciSifreKutusu adSoyad={sonuc.adSoyad} eposta={sonuc.eposta} sifre={sonuc.sifre} />
      </Modal>
    )
  }

  return (
    <Modal
      acik={acik}
      kapat={kapat}
      baslik="Kullanıcı Ekle"
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapat}>
            Vazgeç
          </Button>
          <Button type="submit" form="kullanici-ekle-formu" yukleniyor={ekle.isPending}>
            Ekle
          </Button>
        </>
      }
    >
      <form id="kullanici-ekle-formu" onSubmit={gonder} noValidate className="space-y-4">
        {ekle.isError && <Uyari tur="hata">{ekle.error.message}</Uyari>}
        <FormAlani etiket="Ad Soyad" autoComplete="off" hata={errors.adSoyad?.message} {...register('adSoyad')} />
        <div className="grid gap-4 sm:grid-cols-2">
          <FormAlani etiket="E-posta" type="email" autoComplete="off" hata={errors.eposta?.message} {...register('eposta')} />
          <FormAlani etiket="Personel No" autoComplete="off" hata={errors.personelNo?.message} {...register('personelNo')} />
        </div>
        <FormAlani etiket="Unvan" list="unvanlar" autoComplete="off" {...register('unvan')} />
        <datalist id="unvanlar">
          {UNVANLAR.map((u) => (
            <option key={u} value={u} />
          ))}
        </datalist>
        <fieldset className="space-y-2 text-sm">
          <legend className="mb-1 font-medium">Rol</legend>
          <label className="flex items-start gap-2">
            <input type="checkbox" className="mt-0.5" {...register('ogretimElemani')} />
            <span>
              Öğretim Elemanı
              <span className="block text-xs text-gray-500">Sorumlu olduğu derslerin sınavlarını girer, yardımcı atar, raporu bölüme gönderir.</span>
            </span>
          </label>
          <label className="flex items-start gap-2">
            <input type="checkbox" className="mt-0.5" {...register('yardimci')} />
            <span>
              Yardımcı Öğretim Elemanı
              <span className="block text-xs text-gray-500">Yalnız atandığı derslerde sınav işlemlerini yapar.</span>
            </span>
          </label>
          {errors.yardimci && <p className="text-xs text-red-600">{errors.yardimci.message}</p>}
        </fieldset>
        <p className="text-xs text-gray-500">İlk şifre rastgele üretilir ve yalnız bir kez gösterilir. Kullanıcı ilk girişte kendi şifresini belirler.</p>
      </form>
    </Modal>
  )
}
