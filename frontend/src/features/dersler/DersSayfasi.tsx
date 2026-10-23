import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { AcilirMenu } from '@/components/ui/AcilirMenu'
import { Breadcrumb } from '@/components/ui/Breadcrumb'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { ApiHatasi } from '@/lib/api'
import { useDers } from './api'
import { DersDuzenleModali } from './DersDuzenleModali'
import { DersSilModali } from './DersSilModali'
import { donemAdi, sinavFormatiYolu, sinavTuruAdi, sinavTuruYolu } from './etiketler'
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

  if (ders.isPending) return <SayfaYukleniyor metin="Ders yükleniyor..." />
  if (ders.isError) return <DersHatasi hata={ders.error} />

  const d = ders.data
  return (
    <div className="space-y-6">
      <Breadcrumb ogeler={[{ etiket: `${d.kod} – ${d.ad}` }]} />
      <div className="flex flex-wrap items-start gap-3">
        <DersBasligi ders={d} />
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

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {d.sinavlar.map((s) => (
          <SinavKartiBileseni key={s.tur} kart={s} yeniSinav={() => setYeniSinavTuru(s.tur)} />
        ))}
        <DonemDegerlendirmeKarti ders={d} />
      </div>

      <DersDuzenleModali ders={d} acik={pencere === 'duzenle'} kapat={() => setPencere(null)} />
      <DersSilModali ders={d} acik={pencere === 'sil'} kapat={() => setPencere(null)} />
      <SinavFormatiModali
        tur={yeniSinavTuru}
        kapat={() => setYeniSinavTuru(null)}
        sec={(format) =>
          yeniSinavTuru &&
          navigate(`/dersler/${d.id}/${sinavTuruYolu(yeniSinavTuru)}/yeni?format=${sinavFormatiYolu(format)}`)
        }
      />
    </div>
  )
}

function DersBasligi({ ders }: { ders: DersDetay }) {
  const bilgiler = [`${ders.yil} ${donemAdi[ders.donem]} Dönemi`, ...dersEtiketleri(ders)]
  return (
    <div>
      <h1 className="text-xl font-semibold">
        <span className="text-vurgu-600">{ders.kod}</span> · {ders.ad}
      </h1>
      <p className="mt-1 text-sm text-gray-500">{bilgiler.join(' · ')}</p>
      <p className="mt-1 text-sm text-gray-500">
        {ders.egitmenler.length > 1 ? 'Eğitmenler' : 'Eğitmen'}:{' '}
        {ders.egitmenler.map((e) => (e.unvan ? `${e.unvan} ${e.adSoyad}` : e.adSoyad)).join(', ')}
      </p>
    </div>
  )
}

const SINAV_YOK = 'Henüz sınav girişi yapılmadı.'

function SinavKartiBileseni({ kart, yeniSinav }: { kart: SinavKarti; yeniSinav: () => void }) {
  const toast = useToast()
  const ad = sinavTuruAdi[kart.tur]
  // Sınav kaydı Aşama 4'te gelecek; o zamana kadar düzenleme ve analiz pasif.
  const pasifNedeni = kart.sinavVar ? undefined : SINAV_YOK
  const yakinda = () => toast('Bu bölüm sınav sihirbazıyla birlikte eklenecek.', 'bilgi')

  return (
    <Card className="flex flex-col">
      <div className="flex items-start justify-between">
        <h2 className="text-lg font-semibold">{ad}</h2>
        <AcilirMenu
          etiket={`${ad} işlemleri`}
          ogeler={[
            { etiket: 'Yeni Sınav Girişi', tikla: yeniSinav },
            { etiket: 'Sınavı Düzenle', tikla: yakinda, pasifNedeni },
            { etiket: 'Analiz', tikla: yakinda, pasifNedeni },
          ]}
        />
      </div>
      <p className="mt-2 flex-1 text-sm text-gray-500">{kart.sinavVar ? 'Sınav girildi.' : SINAV_YOK}</p>
      {!kart.sinavVar && (
        <Button varyant="ikincil" className="mt-4" onClick={yeniSinav}>
          Yeni Sınav Girişi
        </Button>
      )}
    </Card>
  )
}

function DonemDegerlendirmeKarti({ ders }: { ders: DersDetay }) {
  const acik = ders.donemDegerlendirmeAcik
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
      <Button varyant="ikincil" className="mt-4" disabled={!acik} title={ders.donemDegerlendirmeAciklamasi ?? undefined}>
        Dönem Değerlendirmesini Aç
      </Button>
    </Card>
  )
}
