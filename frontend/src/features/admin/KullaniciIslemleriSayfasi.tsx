import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect, useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { FormAlani } from '@/components/ui/FormAlani'
import { Modal } from '@/components/ui/Modal'
import { OnayModali } from '@/components/ui/OnayModali'
import { Spinner } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { useOturum } from '@/features/auth/useOturum'
import { donemAdi } from '@/features/dersler/etiketler'
import {
  useEgitmenIslemi,
  useKullaniciEkle,
  useKullaniciIslemi,
  useYonetimDersleri,
  useYonetimKullanicilari,
  type KullaniciEklendi,
  type KullaniciIslemi,
  type YonetimDersi,
  type YonetimKullanicisi,
} from './api'

const UNVANLAR = ['Prof. Dr.', 'Doç. Dr.', 'Dr. Öğr. Üyesi', 'Öğr. Gör. Dr.', 'Öğr. Gör.', 'Arş. Gör. Dr.', 'Arş. Gör.']

/** Yönetim paneli › Kullanıcı İşlemleri (GEREKSINIMLER §11): öğretim üyesi ekleme, yetki, pasifleştirme, ders eğitmenleri. */
export function KullaniciIslemleriSayfasi() {
  const kullanicilar = useYonetimKullanicilari()
  const [ekleAcik, setEkleAcik] = useState(false)
  const bilgi = useBilgiKutusu('yonetimKullanicilar')

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">Kullanıcı İşlemleri</h1>
        <BilgiDugmesi bilgi={bilgi} className="mr-auto" />
        <Button onClick={() => setEkleAcik(true)}>Öğretim Üyesi Ekle</Button>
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

      <Uyari tur="bilgi">
        Yeni kullanıcının ilk şifresi <strong>e-postasının @ öncesi + personel numarası + *</strong> olur (örn. ali@selcuk.edu.tr, 12345 →{' '}
        <code>ali12345*</code>); kullanıcı ilk girişte değiştirmek zorundadır. Rolü değişen ya da pasifleştirilen kullanıcının oturumu kapanır.
      </Uyari>

      {kullanicilar.data && <DersEgitmenleri kullanicilar={kullanicilar.data} />}

      <KullaniciEkleModali acik={ekleAcik} kapat={() => setEkleAcik(false)} />
    </div>
  )
}

function KullaniciTablosu({ kullanicilar }: { kullanicilar: YonetimKullanicisi[] }) {
  const { kullanici: ben } = useOturum()
  const islem = useKullaniciIslemi()
  const toast = useToast()
  const [onay, setOnay] = useState<{ islem: KullaniciIslemi; baslik: string; metin: string; onayMetni: string } | null>(null)

  const sor = (k: YonetimKullanicisi, tur: 'yonetici' | 'pasif') => {
    if (tur === 'yonetici') {
      const ver = !k.yonetici
      setOnay({
        islem: { tur: 'roller', id: k.id, yonetici: ver, ogretimUyesi: k.ogretimUyesi },
        baslik: ver ? 'Yönetici Yetkisi Ver' : 'Yönetici Yetkisini Al',
        metin: ver
          ? `${k.adSoyad} yönetim paneline erişebilecek (kullanıcılar, notlandırma yönetmeliği, optik form ayarları).`
          : `${k.adSoyad} artık yönetim paneline erişemeyecek.`,
        onayMetni: ver ? 'Yetki Ver' : 'Yetkiyi Al',
      })
    } else {
      setOnay({
        islem: { tur: k.aktif ? 'pasiflestir' : 'aktiflestir', id: k.id },
        baslik: k.aktif ? 'Kullanıcıyı Pasifleştir' : 'Kullanıcıyı Aktifleştir',
        metin: k.aktif
          ? `${k.adSoyad} sisteme giriş yapamayacak; açık oturumu kapanır. Dersleri ve sınav kayıtları silinmez.`
          : `${k.adSoyad} yeniden giriş yapabilecek.`,
        onayMetni: k.aktif ? 'Pasifleştir' : 'Aktifleştir',
      })
    }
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
              <th className="px-4 py-3">Personel No</th>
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
                    {k.unvan && <div className="text-xs text-gray-500">{k.unvan}</div>}
                  </td>
                  <td className="px-4 py-3">{k.eposta}</td>
                  <td className="px-4 py-3">{k.personelNo}</td>
                  <td className="px-4 py-3">
                    <div className="flex flex-wrap gap-1">
                      {k.yonetici && <span className="rounded-full bg-vurgu-100 px-2 py-0.5 text-xs font-medium text-gray-800">Yönetici</span>}
                      {k.ogretimUyesi && <span className="rounded-full bg-sky-100 px-2 py-0.5 text-xs font-medium text-sky-800">Öğretim Üyesi</span>}
                    </div>
                  </td>
                  <td className="px-4 py-3">
                    {k.aktif ? (
                      <span className="text-green-700">Aktif</span>
                    ) : (
                      <span className="rounded-full bg-gray-200 px-2 py-0.5 text-xs text-gray-700">Pasif</span>
                    )}
                    {k.mustChangePassword && <div className="text-xs text-gray-500">İlk şifre değiştirilmedi</div>}
                  </td>
                  <td className="px-4 py-3 text-right tabular-nums">{k.dersSayisi}</td>
                  <td className="px-4 py-3">
                    <div className="flex justify-end gap-2 whitespace-nowrap">
                      <Button
                        boyut="kucuk"
                        varyant="ikincil"
                        disabled={kendisi && k.yonetici}
                        title={kendisi && k.yonetici ? 'Kendi yönetici yetkinizi alamazsınız' : undefined}
                        onClick={() => sor(k, 'yonetici')}
                      >
                        {k.yonetici ? 'Yetkiyi Al' : 'Yönetici Yap'}
                      </Button>
                      <Button
                        boyut="kucuk"
                        varyant={k.aktif ? 'hayalet' : 'ikincil'}
                        disabled={kendisi}
                        title={kendisi ? 'Kendi hesabınızı pasifleştiremezsiniz' : undefined}
                        onClick={() => sor(k, 'pasif')}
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
    </>
  )
}

const ekleSemasi = z.object({
  adSoyad: z.string().trim().min(1, 'Ad soyad giriniz.').max(100, 'En fazla 100 karakter.'),
  eposta: z.string().trim().email('Geçerli bir e-posta adresi giriniz.'),
  personelNo: z
    .string()
    .trim()
    .min(1, 'Personel numarası giriniz.')
    .max(20, 'En fazla 20 karakter.')
    .regex(/^[\p{L}\p{N}]+$/u, 'Yalnız harf ve rakam.'),
  unvan: z.string().trim(),
  yonetici: z.boolean(),
})

type EkleFormu = z.infer<typeof ekleSemasi>
const BOS_FORM: EkleFormu = { adSoyad: '', eposta: '', personelNo: '', unvan: 'Dr. Öğr. Üyesi', yonetici: false }

function KullaniciEkleModali({ acik, kapat }: { acik: boolean; kapat: () => void }) {
  const ekle = useKullaniciEkle()
  const [sonuc, setSonuc] = useState<KullaniciEklendi | null>(null)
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
    ekle.mutate({ ...f, unvan: f.unvan || null, ogretimUyesi: true }, { onSuccess: (s) => setSonuc(s) }),
  )

  if (sonuc) {
    return (
      <Modal acik={acik} kapat={kapat} baslik="Kullanıcı Eklendi" altlik={<Button onClick={kapat}>Tamam</Button>}>
        <div className="space-y-3 text-sm">
          <Uyari tur="basari">
            {sonuc.kullanici.adSoyad} ({sonuc.kullanici.eposta}) eklendi{sonuc.kullanici.yonetici ? ' ve yönetici yetkisi verildi' : ''}.
          </Uyari>
          <p>
            İlk şifre: <code className="rounded bg-gray-100 px-2 py-1 text-base">{sonuc.varsayilanSifre}</code>
          </p>
          <p className="text-gray-600">Bu şifreyi kullanıcıya iletin. Kullanıcı ilk girişte yeni bir şifre belirlemek zorundadır.</p>
        </div>
      </Modal>
    )
  }

  return (
    <Modal
      acik={acik}
      kapat={kapat}
      baslik="Öğretim Üyesi Ekle"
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
        <label className="flex items-start gap-2 text-sm">
          <input type="checkbox" className="mt-0.5" {...register('yonetici')} />
          <span>
            <span className="font-medium">Yönetici yetkisi ver</span>
            <span className="block text-xs text-gray-500">Kendi derslerine ek olarak yönetim paneline erişir (Admin + Öğretim Üyesi).</span>
          </span>
        </label>
      </form>
    </Modal>
  )
}

/** Bir akademik yılın dersleri ve eğitmenleri: eğitmen ata / çıkar. */
function DersEgitmenleri({ kullanicilar }: { kullanicilar: YonetimKullanicisi[] }) {
  const [yil, setYil] = useState<string | null>(null)
  const dersler = useYonetimDersleri(yil)
  const [arama, setArama] = useState('')
  const veri = dersler.data

  const gorunen = useMemo(() => {
    const q = arama.trim().toLocaleLowerCase('tr-TR')
    return (veri?.dersler ?? []).filter(
      (d) => !q || `${d.kod} ${d.ad} ${d.egitmenler.map((e) => e.adSoyad).join(' ')}`.toLocaleLowerCase('tr-TR').includes(q),
    )
  }, [veri, arama])

  return (
    <Card className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        <div className="mr-auto">
          <h2 className="text-base font-semibold">Ders Eğitmenleri</h2>
          <p className="text-sm text-gray-500">Derse eğitmen atayın ya da çıkarın. Eğitmen dersin sınavlarını girer ve raporlarını görür.</p>
        </div>
        <input
          type="search"
          placeholder="Ders ya da eğitmen ara"
          value={arama}
          onChange={(e) => setArama(e.target.value)}
          className="rounded-md border border-gray-300 px-3 py-2 text-sm"
        />
        <select
          aria-label="Akademik yıl"
          value={veri?.yil ?? ''}
          onChange={(e) => setYil(e.target.value)}
          className="rounded-md border border-gray-300 bg-white px-3 py-2 text-sm"
        >
          {(veri?.yillar ?? []).map((y) => (
            <option key={y} value={y}>
              {y}
            </option>
          ))}
        </select>
      </div>
      {dersler.isPending ? (
        <div className="flex justify-center py-6 text-vurgu-500">
          <Spinner />
        </div>
      ) : dersler.isError ? (
        <Uyari tur="hata">{dersler.error.message}</Uyari>
      ) : gorunen.length === 0 ? (
        <p className="py-6 text-center text-sm text-gray-500">{veri?.dersler.length ? 'Aramaya uyan ders yok.' : 'Bu akademik yılda ders yok.'}</p>
      ) : (
        <ul className="divide-y divide-gray-100">
          {gorunen.map((d) => (
            <DersSatiri key={d.id} ders={d} kullanicilar={kullanicilar} />
          ))}
        </ul>
      )}
    </Card>
  )
}

function DersSatiri({ ders, kullanicilar }: { ders: YonetimDersi; kullanicilar: YonetimKullanicisi[] }) {
  const islem = useEgitmenIslemi()
  const toast = useToast()
  const [secili, setSecili] = useState('')
  const adaylar = kullanicilar.filter((k) => k.aktif && k.ogretimUyesi && !ders.egitmenler.some((e) => e.id === k.id))

  const yap = (kullaniciId: string, ekle: boolean, ad: string) =>
    islem.mutate(
      { dersId: ders.id, kullaniciId, ekle },
      {
        onSuccess: () => {
          toast(ekle ? `${ad}, ${ders.kod} dersine eğitmen atandı` : `${ad}, ${ders.kod} dersinden çıkarıldı`)
          setSecili('')
        },
        onError: (h) => toast(h.message, 'hata'),
      },
    )

  return (
    <li className="flex flex-wrap items-center gap-3 py-3">
      <div className="min-w-48 flex-1">
        <div className="font-medium">
          {ders.kod} – {ders.ad}
        </div>
        <div className="text-xs text-gray-500">
          {ders.akademikYil} {donemAdi[ders.donem]}
        </div>
      </div>
      <div className="flex flex-wrap gap-2">
        {ders.egitmenler.map((e) => (
          <span key={e.id} className="inline-flex items-center gap-1 rounded-full bg-gray-100 py-1 pr-1 pl-3 text-xs">
            {e.adSoyad}
            {!e.aktif && <span className="text-gray-500">(pasif)</span>}
            <button
              type="button"
              aria-label={`${e.adSoyad} eğitmenini çıkar`}
              title={ders.egitmenler.length === 1 ? 'Dersin en az bir eğitmeni olmalıdır' : 'Dersten çıkar'}
              disabled={ders.egitmenler.length === 1 || islem.isPending}
              onClick={() => yap(e.id, false, e.adSoyad)}
              className="rounded-full px-1.5 text-gray-500 hover:bg-gray-200 hover:text-red-600 disabled:cursor-not-allowed disabled:opacity-40"
            >
              ×
            </button>
          </span>
        ))}
      </div>
      <div className="flex gap-2">
        <select
          aria-label={`${ders.kod} için eğitmen seç`}
          value={secili}
          onChange={(e) => setSecili(e.target.value)}
          className="rounded-md border border-gray-300 bg-white px-2 py-1 text-sm"
        >
          <option value="">Eğitmen seçin…</option>
          {adaylar.map((k) => (
            <option key={k.id} value={k.id}>
              {k.unvan ? `${k.unvan} ` : ''}
              {k.adSoyad}
            </option>
          ))}
        </select>
        <Button
          boyut="kucuk"
          varyant="ikincil"
          disabled={!secili}
          yukleniyor={islem.isPending}
          onClick={() => yap(secili, true, adaylar.find((k) => k.id === secili)?.adSoyad ?? '')}
        >
          Ata
        </Button>
      </div>
    </li>
  )
}
