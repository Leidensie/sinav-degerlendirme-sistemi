import { useState } from 'react'
import { Link } from 'react-router'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Modal } from '@/components/ui/Modal'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { Spinner } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { donemAdi, donemDurumuAdi, donemDurumuRozeti } from '@/features/dersler/etiketler'
import { dersEtiketleri } from '@/features/dersler/yardimcilar'
import { useBolumDersIslemi, useBolumDersleri, useBolumKullanicilari, type BolumDersi } from './api'
import { DersDuzenleModali } from './DersDuzenleModali'
import { DersSilModali } from './DersSilModali'
import { YeniDersModali } from './YeniDersModali'

/** Bölüm başkanı › Bölüm Dersleri (GEREKSINIMLER-v2 §1): ders ekleme, düzenleme, silme ve öğretim elemanı atama. */
export function BolumDersleriSayfasi() {
  const [yil, setYil] = useState<string | null>(null)
  const dersler = useBolumDersleri(yil)
  const bilgi = useBilgiKutusu('bolumDersler')
  const [yeniAcik, setYeniAcik] = useState(false)
  const [duzenlenecek, setDuzenlenecek] = useState<BolumDersi | null>(null)
  const [silinecek, setSilinecek] = useState<BolumDersi | null>(null)
  const [atanacak, setAtanacak] = useState<BolumDersi | null>(null)

  const veri = dersler.data
  const atanacakGuncel = atanacak && veri ? (veri.dersler.find((d) => d.id === atanacak.id) ?? null) : null

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">Bölüm Dersleri</h1>
        <BilgiDugmesi bilgi={bilgi} className="mr-auto" />
        {veri && (
          <label className="flex items-center gap-2 text-sm text-gray-600">
            Akademik Yıl
            <select
              value={veri.yil}
              onChange={(e) => setYil(e.target.value)}
              className="rounded-md border border-gray-300 bg-white px-3 py-2 text-sm font-medium text-gray-900 shadow-xs outline-none focus:border-vurgu-500 focus:ring-2 focus:ring-vurgu-100"
            >
              {veri.yillar.map((y) => (
                <option key={y} value={y}>
                  {y}
                </option>
              ))}
            </select>
          </label>
        )}
        <Link
          to="/bolum/dersler/aktarim"
          data-tur="bologna-aktar"
          className="rounded-md border border-gray-300 bg-white px-4 py-2 text-sm font-medium text-gray-800 shadow-xs hover:bg-gray-50"
        >
          Bologna'dan Ders Verisi Aktar
        </Link>
        <Button onClick={() => setYeniAcik(true)} disabled={!veri}>
          + Yeni Ders Ekle
        </Button>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <Card dolgusuz>
        {dersler.isPending ? (
          <div className="flex justify-center py-8 text-vurgu-500">
            <Spinner />
          </div>
        ) : dersler.isError ? (
          <div className="p-4">
            <Uyari tur="hata">{dersler.error.message}</Uyari>
          </div>
        ) : dersler.data.dersler.length === 0 ? (
          <p className="p-8 text-center text-sm text-gray-500">{dersler.data.yil} akademik yılında bölümünüzde ders yok.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full text-sm">
              <thead className="bg-gray-50 text-left text-xs font-medium text-gray-500 uppercase">
                <tr>
                  <th className="px-4 py-3">Ders</th>
                  <th className="px-4 py-3">Dönem</th>
                  <th className="px-4 py-3">Eğitmen</th>
                  <th className="px-4 py-3">Yardımcı</th>
                  <th className="px-4 py-3 text-right">İşlem</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {dersler.data.dersler.map((d) => {
                  const arsiv = d.donemDurumu === 'Arsiv'
                  return (
                    <tr key={d.id}>
                      <td className="px-4 py-3">
                        <div className="font-medium">
                          <span className="text-vurgu-600">{d.kod}</span> · {d.ad}
                        </div>
                        <div className="text-xs text-gray-500">{dersEtiketleri(d).join(' · ')}</div>
                      </td>
                      <td className="px-4 py-3 whitespace-nowrap">
                        {donemAdi[d.donem]}{' '}
                        <span className={`ml-1 rounded-full px-2 py-0.5 text-xs font-medium ${donemDurumuRozeti[d.donemDurumu]}`}>
                          {donemDurumuAdi[d.donemDurumu]}
                        </span>
                      </td>
                      <td className="px-4 py-3">
                        {d.egitmenler.length === 0 ? <span className="text-amber-700">Atanmadı</span> : kisiler(d.egitmenler)}
                      </td>
                      <td className="px-4 py-3 text-gray-600">{d.yardimcilar.length === 0 ? '–' : kisiler(d.yardimcilar)}</td>
                      <td className="px-4 py-3">
                        <div className="flex flex-wrap justify-end gap-2">
                          <Button boyut="kucuk" varyant="ikincil" disabled={arsiv} onClick={() => setAtanacak(d)}>
                            Eğitmenler
                          </Button>
                          <Button boyut="kucuk" varyant="ikincil" disabled={arsiv} onClick={() => setDuzenlenecek(d)}>
                            Düzenle
                          </Button>
                          <Button boyut="kucuk" varyant="hayalet" className="text-red-600" disabled={arsiv} onClick={() => setSilinecek(d)}>
                            Sil
                          </Button>
                        </div>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </Card>

      <YeniDersModali acik={yeniAcik} kapat={() => setYeniAcik(false)} acikDonemler={veri?.acikDonemler ?? []} />
      <DersDuzenleModali ders={duzenlenecek} kapat={() => setDuzenlenecek(null)} />
      <DersSilModali ders={silinecek} kapat={() => setSilinecek(null)} />
      <EgitmenAtamaModali ders={atanacakGuncel} kapat={() => setAtanacak(null)} />
    </div>
  )
}

const kisiler = (k: { id: string; adSoyad: string; aktif: boolean }[]) =>
  k.map((x) => (
    <div key={x.id} className={x.aktif ? '' : 'text-gray-400'}>
      {x.adSoyad}
      {x.aktif ? '' : ' (pasif)'}
    </div>
  ))

function EgitmenAtamaModali({ ders, kapat }: { ders: BolumDersi | null; kapat: () => void }) {
  const kullanicilar = useBolumKullanicilari()
  const islem = useBolumDersIslemi()
  const toast = useToast()
  const [secili, setSecili] = useState('')

  const kapatVeTemizle = () => {
    islem.reset()
    setSecili('')
    kapat()
  }

  const adaylar = (kullanicilar.data ?? []).filter((k) => k.aktif && k.ogretimElemani && !ders?.egitmenler.some((e) => e.id === k.id))

  const ekle = () =>
    ders &&
    secili &&
    islem.mutate(
      { tur: 'egitmen-ekle', dersId: ders.id, kullaniciId: secili },
      {
        onSuccess: () => {
          toast('Eğitmen atandı')
          setSecili('')
        },
      },
    )

  const cikar = (kullaniciId: string) =>
    ders && islem.mutate({ tur: 'egitmen-cikar', dersId: ders.id, kullaniciId }, { onSuccess: () => toast('Eğitmen dersten çıkarıldı') })

  return (
    <Modal acik={ders !== null} kapat={kapatVeTemizle} baslik="Eğitmenler" altlik={<Button onClick={kapatVeTemizle}>Kapat</Button>}>
      {ders && (
        <div className="space-y-4 text-sm">
          <p>
            <strong>
              {ders.kod} – {ders.ad}
            </strong>{' '}
            ({ders.yil} {donemAdi[ders.donem]})
          </p>
          {islem.isError && <Uyari tur="hata">{islem.error.message}</Uyari>}
          {ders.egitmenler.length === 0 ? (
            <p className="text-gray-500">Bu derse henüz eğitmen atanmadı.</p>
          ) : (
            <ul className="divide-y divide-gray-100 rounded-md border border-gray-200">
              {ders.egitmenler.map((e) => (
                <li key={e.id} className="flex items-center justify-between px-3 py-2">
                  <span>{e.adSoyad}</span>
                  <Button boyut="kucuk" varyant="hayalet" className="text-red-600" disabled={islem.isPending} onClick={() => cikar(e.id)}>
                    Çıkar
                  </Button>
                </li>
              ))}
            </ul>
          )}
          <div className="flex items-end gap-2">
            <SecimAlani
              etiket="Eğitmen ekle"
              className="flex-1"
              value={secili}
              onChange={(e) => setSecili(e.target.value)}
              secenekler={[
                { deger: '', etiket: adaylar.length === 0 ? 'Atanabilecek öğretim elemanı yok' : 'Seçiniz' },
                ...adaylar.map((k) => ({ deger: k.id, etiket: `${k.unvan ? `${k.unvan} ` : ''}${k.adSoyad}` })),
              ]}
            />
            <Button onClick={ekle} disabled={!secili} yukleniyor={islem.isPending}>
              Ata
            </Button>
          </div>
          <p className="text-xs text-gray-500">Yardımcıları dersin eğitmeni kendi ders sayfasından atar.</p>
        </div>
      )}
    </Modal>
  )
}
