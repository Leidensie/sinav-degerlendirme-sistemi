import { Link, useParams, useSearchParams } from 'react-router'
import { Breadcrumb } from '@/components/ui/Breadcrumb'
import { Card } from '@/components/ui/Card'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { useDers } from './api'
import { DersHatasi } from './DersSayfasi'
import { sinavFormatiAdi, sinavTuruAdi, yoldanSinavFormati, yoldanSinavTuru } from './etiketler'

/** Yeni sınav girişi: sihirbazlar Aşama 4 (çoktan seçmeli) ve 7'de (açık uçlu) bu sayfanın yerini alacak. */
export function SinavGirisiSayfasi() {
  const { dersId, sinavTuru } = useParams()
  const [arama] = useSearchParams()
  const ders = useDers(dersId)
  const tur = yoldanSinavTuru(sinavTuru)
  const format = yoldanSinavFormati(arama.get('format'))

  if (ders.isPending) return <SayfaYukleniyor />
  if (ders.isError) return <DersHatasi hata={ders.error} />

  const d = ders.data
  const dersYolu = `/dersler/${d.id}`
  return (
    <div className="space-y-6">
      <Breadcrumb
        ogeler={[
          { etiket: `${d.kod} – ${d.ad}`, yol: dersYolu },
          { etiket: tur ? sinavTuruAdi[tur] : 'Sınav', yol: dersYolu },
          { etiket: 'Yeni Sınav Girişi' },
        ]}
      />
      <Card>
        <h1 className="text-lg font-semibold">
          {tur ? sinavTuruAdi[tur] : 'Sınav'}
          {format ? ` · ${sinavFormatiAdi[format]}` : ''}
        </h1>
        <p className="mt-2 text-sm text-gray-600">
          {format === 'AcikUclu'
            ? 'Açık uçlu sınav sihirbazı ilerleyen bir aşamada eklenecek.'
            : 'Çoktan seçmeli sınav sihirbazı (dosya yükleme, cevap anahtarı, eşleştirme) bir sonraki aşamada eklenecek.'}
        </p>
        <Link to={dersYolu} className="mt-4 inline-block text-sm text-gray-600 hover:underline">
          ← Ders sayfasına dön
        </Link>
      </Card>
    </div>
  )
}
