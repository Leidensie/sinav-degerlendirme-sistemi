import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { SayfaYukleniyor, Spinner } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import { useAkademikYillar, useDersler } from './api'
import { donemAdi } from './etiketler'
import type { DersOzeti } from './types'
import { YeniDersModali } from './YeniDersModali'
import { dersEtiketleri, donemlereAyir, yilSecenekleri } from './yardimcilar'

export function DersPanosuSayfasi() {
  const yillar = useAkademikYillar()
  const [arama, setArama] = useSearchParams()
  const [modalAcik, setModalAcik] = useState(false)
  const bilgi = useBilgiKutusu('dersPanosu')

  const seciliYil = arama.get('yil') ?? yillar.data?.guncelYil
  const dersler = useDersler(seciliYil)

  if (yillar.isPending) return <SayfaYukleniyor metin="Dersler yükleniyor..." />
  if (yillar.isError) return <Uyari tur="hata">{yillar.error.message}</Uyari>

  const { guncelYil } = yillar.data
  const yil = seciliYil ?? guncelYil

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end gap-3">
        <div className="mr-auto">
          <div className="flex items-center gap-3">
            <h1 className="text-xl font-semibold">Derslerim</h1>
            <BilgiDugmesi bilgi={bilgi} />
          </div>
          <p className="text-sm text-gray-500">Eğitmeni olduğunuz dersler</p>
        </div>
        <label className="flex items-center gap-2 text-sm text-gray-600">
          Akademik Yıl
          <select
            value={yil}
            onChange={(e) => setArama(e.target.value === guncelYil ? {} : { yil: e.target.value })}
            className="rounded-md border border-gray-300 bg-white px-3 py-2 text-sm font-medium text-gray-900 shadow-xs outline-none focus:border-vurgu-500 focus:ring-2 focus:ring-vurgu-100"
          >
            {yilSecenekleri(yillar.data.yillar, yil).map((y) => (
              <option key={y} value={y}>
                {y}
                {y === guncelYil ? ' (güncel)' : ''}
              </option>
            ))}
          </select>
        </label>
        <Button onClick={() => setModalAcik(true)}>+ Yeni Ders Ekle</Button>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      {yil !== guncelYil && (
        <Uyari tur="bilgi">
          Geçmiş bir akademik yılı (<strong>{yil}</strong>) görüntülüyorsunuz.
        </Uyari>
      )}

      {dersler.isPending ? (
        <div className="flex justify-center py-12 text-vurgu-500">
          <Spinner />
        </div>
      ) : dersler.isError ? (
        <Uyari tur="hata">{dersler.error.message}</Uyari>
      ) : dersler.data.length === 0 ? (
        <Card className="py-12 text-center">
          <p className="font-medium">{yil} akademik yılında dersiniz yok.</p>
          <p className="mt-1 text-sm text-gray-500">Ders kodu ve adını girerek yeni bir ders ekleyebilirsiniz.</p>
          <Button className="mt-4" onClick={() => setModalAcik(true)}>
            + Yeni Ders Ekle
          </Button>
        </Card>
      ) : (
        donemlereAyir(dersler.data).map(({ donem, dersler: donemDersleri }) => (
          <section key={donem} className="space-y-3">
            <h2 className="text-sm font-semibold tracking-wide text-gray-500 uppercase">{donemAdi[donem]} Dönemi</h2>
            {donemDersleri.length === 0 ? (
              <p className="text-sm text-gray-400">Bu dönemde dersiniz yok.</p>
            ) : (
              <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {donemDersleri.map((d) => (
                  <DersKarti key={d.id} ders={d} />
                ))}
              </div>
            )}
          </section>
        ))
      )}

      <YeniDersModali acik={modalAcik} kapat={() => setModalAcik(false)} yil={yil} />
    </div>
  )
}

function DersKarti({ ders }: { ders: DersOzeti }) {
  const etiketler = dersEtiketleri(ders)
  return (
    <Link
      to={`/dersler/${ders.id}`}
      className="group block rounded-lg border border-gray-200 border-l-4 border-l-vurgu-500 bg-white p-5 shadow-sm transition hover:shadow-md focus-visible:outline-2 focus-visible:outline-vurgu-600"
    >
      <div className="text-sm font-semibold text-vurgu-600">{ders.kod}</div>
      <div className="mt-1 font-medium text-gray-900 group-hover:underline">{ders.ad}</div>
      {etiketler.length > 0 && (
        <div className="mt-3 flex flex-wrap gap-1.5">
          {etiketler.map((e) => (
            <span key={e} className="rounded-full bg-gray-100 px-2 py-0.5 text-xs text-gray-600">
              {e}
            </span>
          ))}
        </div>
      )}
    </Link>
  )
}
