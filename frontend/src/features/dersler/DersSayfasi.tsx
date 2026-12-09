import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu, type BilgiKutusuDurumu } from '@/components/bilgi/useBilgiKutusu'
import { AcilirMenu } from '@/components/ui/AcilirMenu'
import { Breadcrumb } from '@/components/ui/Breadcrumb'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import { ApiHatasi } from '@/lib/api'
import { useDers } from './api'
import { DersDuzenleModali } from './DersDuzenleModali'
import { DersSilModali } from './DersSilModali'
import { COKTAN_SECMELI_ADIMLARI } from '@/features/sinav-sihirbazi/adimlar'
import { useSinavOlustur } from '@/features/sinav-sihirbazi/api'
import { SinavSilModali } from '@/features/sinav-sihirbazi/SinavSilModali'
import { analizYolu, donemAdi, sihirbazYolu, sinavFormatiAdi, sinavTuruAdi } from './etiketler'
import { SinavFormatiModali } from './SinavFormatiModali'
import type { DersDetay, SinavKarti, SinavTuru } from './types'
import { dersEtiketleri } from './yardimcilar'

export const DERS_ERISIM_MESAJI = 'Ders bulunamadı ya da bu derse erişim yetkiniz yok.'

/** Ders sayfası ve alt sayfalarında 403/404'ü aynı mesajla gösterir (başkasının dersinin varlığı belli olmaz). */
export function DersHatasi({ hata }: { hata: Error }) {
  const erisimYok = hata instanceof ApiHatasi && (hata.durumKodu === 403 || hata.durumKodu === 404)
  return (
    <div className="space-y-4">
      <Uyari tur="hata">{erisimYok ? DERS_ERISIM_MESAJI : hata.message}</Uyari>
      <Link to="/dersler" className="text-sm text-gray-600 hover:underline">
        ← Derslerime dön
      </Link>
    </div>
  )
}

export function DersSayfasi() {
  const { dersId } = useParams()
  const ders = useDers(dersId)
  const navigate = useNavigate()
  const [yeniSinavTuru, setYeniSinavTuru] = useState<SinavTuru | null>(null)
  const [pencere, setPencere] = useState<'duzenle' | 'sil' | null>(null)
  const [silinecekSinav, setSilinecekSinav] = useState<SinavTuru | null>(null)
  const olustur = useSinavOlustur(dersId ?? '')
  const bilgi = useBilgiKutusu('dersSayfasi')

  if (ders.isPending) return <SayfaYukleniyor metin="Ders yükleniyor..." />
  if (ders.isError) return <DersHatasi hata={ders.error} />

  const d = ders.data
  return (
    <div className="space-y-6">
      <Breadcrumb ogeler={[{ etiket: `${d.kod} – ${d.ad}` }]} />
      <div className="flex flex-wrap items-start gap-3">
        <DersBasligi ders={d} bilgi={bilgi} />
        <div className="ml-auto flex gap-2">
          <Button varyant="ikincil" onClick={() => setPencere('duzenle')}>
            Dersi Düzenle
          </Button>
          <Button
            varyant="ikincil"
            className="text-red-600"
            disabled={!d.silinebilir}
            title={d.silinebilir ? undefined : 'Sınav kaydı olan ders silinemez. Önce sınavları silin.'}
            onClick={() => setPencere('sil')}
          >
            Dersi Sil
          </Button>
        </div>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {d.sinavlar.map((s) => (
          <SinavKartiBileseni
            key={s.tur}
            kart={s}
            yeniSinav={() => setYeniSinavTuru(s.tur)}
            sihirbaz={() => navigate(sihirbazYolu(d.id, s.tur))}
            analiz={() => navigate(analizYolu(d.id, s.tur))}
            sil={() => setSilinecekSinav(s.tur)}
          />
        ))}
        <DonemDegerlendirmeKarti ders={d} />
      </div>

      <DersDuzenleModali ders={d} acik={pencere === 'duzenle'} kapat={() => setPencere(null)} />
      <DersSilModali ders={d} acik={pencere === 'sil'} kapat={() => setPencere(null)} />
      {silinecekSinav && (
        <SinavSilModali dersId={d.id} tur={silinecekSinav} acik kapat={() => setSilinecekSinav(null)} />
      )}
      <SinavFormatiModali
        tur={yeniSinavTuru}
        kapat={() => {
          olustur.reset()
          setYeniSinavTuru(null)
        }}
        yukleniyor={olustur.isPending}
        hata={olustur.isError ? olustur.error.message : null}
        sec={(format) => {
          if (!yeniSinavTuru) return
          const tur = yeniSinavTuru
          olustur.mutate({ tur, format }, { onSuccess: () => navigate(sihirbazYolu(d.id, tur)) })
        }}
      />
    </div>
  )
}

function DersBasligi({ ders, bilgi }: { ders: DersDetay; bilgi: BilgiKutusuDurumu }) {
  const bilgiler = [`${ders.yil} ${donemAdi[ders.donem]} Dönemi`, ...dersEtiketleri(ders)]
  return (
    <div>
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">
          <span className="text-vurgu-600">{ders.kod}</span> · {ders.ad}
        </h1>
        <BilgiDugmesi bilgi={bilgi} />
      </div>
      <p className="mt-1 text-sm text-gray-500">{bilgiler.join(' · ')}</p>
      <p className="mt-1 text-sm text-gray-500">
        {ders.egitmenler.length > 1 ? 'Eğitmenler' : 'Eğitmen'}:{' '}
        {ders.egitmenler.map((e) => (e.unvan ? `${e.unvan} ${e.adSoyad}` : e.adSoyad)).join(', ')}
      </p>
    </div>
  )
}

const SINAV_YOK = 'Henüz sınav girişi yapılmadı.'

type KartProps = { kart: SinavKarti; yeniSinav: () => void; sihirbaz: () => void; analiz: () => void; sil: () => void }

function SinavKartiBileseni({ kart, yeniSinav, sihirbaz, analiz, sil }: KartProps) {
  const ad = sinavTuruAdi[kart.tur]
  const taslak = kart.durum === 'Taslak'

  return (
    <Card className="flex flex-col">
      <div className="flex items-start justify-between gap-2">
        <h2 className="text-lg font-semibold">{ad}</h2>
        {taslak && <span className="rounded-full bg-vurgu-100 px-2 py-0.5 text-xs font-medium text-gray-700">Taslak</span>}
        <AcilirMenu
          etiket={`${ad} işlemleri`}
          ogeler={[
            { etiket: 'Yeni Sınav Girişi', tikla: yeniSinav, pasifNedeni: kart.sinavVar ? 'Bu türde sınav zaten var.' : undefined },
            { etiket: 'Sınavı Düzenle', tikla: sihirbaz, pasifNedeni: kart.sinavVar ? undefined : SINAV_YOK },
            { etiket: 'Analiz', tikla: analiz, pasifNedeni: !kart.sinavVar ? SINAV_YOK : taslak ? 'Sınav girişi henüz tamamlanmadı.' : undefined },
            { etiket: 'Sınavı Sil', tikla: sil, pasifNedeni: kart.sinavVar ? undefined : SINAV_YOK },
          ]}
        />
      </div>
      <p className="mt-2 flex-1 text-sm text-gray-500">
        {!kart.sinavVar
          ? SINAV_YOK
          : taslak
            ? `${kart.format ? sinavFormatiAdi[kart.format] : ''} sınav girişi devam ediyor: ${kart.tamamlananAdim ?? 0}/${COKTAN_SECMELI_ADIMLARI.length} adım tamamlandı.`
            : `${kart.format ? sinavFormatiAdi[kart.format] : ''} sınav girişi tamamlandı.`}
      </p>
      {!kart.sinavVar ? (
        <Button varyant="ikincil" className="mt-4" onClick={yeniSinav}>
          Yeni Sınav Girişi
        </Button>
      ) : taslak ? (
        <Button className="mt-4" onClick={sihirbaz}>
          Kaldığınız Yerden Devam Edin
        </Button>
      ) : (
        <Button varyant="ikincil" className="mt-4" onClick={analiz}>
          Analizi Gör
        </Button>
      )}
    </Card>
  )
}

function DonemDegerlendirmeKarti({ ders }: { ders: DersDetay }) {
  const acik = ders.donemDegerlendirmeAcik
  const navigate = useNavigate()
  return (
    <Card className={`flex flex-col ${acik ? '' : 'bg-gray-50'}`}>
      <div className="flex items-start justify-between">
        <h2 className={`text-lg font-semibold ${acik ? '' : 'text-gray-400'}`}>Dönem Değerlendirme</h2>
        {!acik && (
          <span className="rounded-full bg-gray-200 px-2 py-0.5 text-xs font-medium text-gray-500">Kapalı</span>
        )}
      </div>
      <p className="mt-2 flex-1 text-sm text-gray-500">
        {acik ? 'Ağırlıklı ortalama, harf notları ve dönem raporu.' : ders.donemDegerlendirmeAciklamasi}
      </p>
      <Button
        varyant="ikincil"
        className="mt-4"
        disabled={!acik}
        title={ders.donemDegerlendirmeAciklamasi ?? undefined}
        onClick={() => navigate(`/dersler/${ders.id}/donem-degerlendirme`)}
      >
        Dönem Değerlendirmesini Aç
      </Button>
    </Card>
  )
}
