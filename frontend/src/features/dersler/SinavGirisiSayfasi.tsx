import { Link, Navigate, useNavigate, useParams, useSearchParams } from 'react-router'
import { Breadcrumb } from '@/components/ui/Breadcrumb'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import { useSinavOlustur } from '@/features/sinav-sihirbazi/api'
import { useDers } from './api'
import { DersHatasi } from './DersSayfasi'
import { sihirbazYolu, sinavFormatiAdi, sinavTuruAdi, yoldanSinavFormati, yoldanSinavTuru } from './etiketler'

/**
 * /dersler/:id/:tur/yeni?format=... Çoktan seçmeli sınav için taslak açılıp sihirbaza gidilir (ders sayfası bunu kendisi
 * yapar; bu sayfa adresin doğrudan açılması içindir). Açık uçlu sihirbaz Aşama 7'de.
 */
export function SinavGirisiSayfasi() {
  const { dersId, sinavTuru } = useParams()
  const [arama] = useSearchParams()
  const ders = useDers(dersId)
  const olustur = useSinavOlustur(dersId ?? '')
  const navigate = useNavigate()
  const tur = yoldanSinavTuru(sinavTuru)
  const format = yoldanSinavFormati(arama.get('format'))

  if (ders.isPending) return <SayfaYukleniyor />
  if (ders.isError) return <DersHatasi hata={ders.error} />

  const d = ders.data
  const dersYolu = `/dersler/${d.id}`
  const mevcut = d.sinavlar.find((s) => s.tur === tur)
  if (tur && mevcut?.sinavVar) return <Navigate to={sihirbazYolu(d.id, tur)} replace />

  return (
    <div className="space-y-6">
      <Breadcrumb
        ogeler={[
          { etiket: `${d.kod} – ${d.ad}`, yol: dersYolu },
          { etiket: tur ? sinavTuruAdi[tur] : 'Sınav', yol: dersYolu },
          { etiket: 'Yeni Sınav Girişi' },
        ]}
      />
      <Card className="space-y-3">
        <h1 className="text-lg font-semibold">
          {tur ? sinavTuruAdi[tur] : 'Sınav'}
          {format ? ` · ${sinavFormatiAdi[format]}` : ''}
        </h1>
        {format === 'CoktanSecmeli' && tur ? (
          <>
            {olustur.isError && <Uyari tur="hata">{olustur.error.message}</Uyari>}
            <p className="text-sm text-gray-600">Yeni bir {sinavTuruAdi[tur]} sınavı taslağı açılacak.</p>
            <Button
              yukleniyor={olustur.isPending}
              onClick={() => olustur.mutate({ tur, format }, { onSuccess: () => navigate(sihirbazYolu(d.id, tur), { replace: true }) })}
            >
              Sınav Girişine Başla
            </Button>
          </>
        ) : (
          <p className="text-sm text-gray-600">Açık uçlu sınav sihirbazı ilerleyen bir aşamada eklenecek.</p>
        )}
        <Link to={dersYolu} className="inline-block text-sm text-gray-600 hover:underline">
          ← Ders sayfasına dön
        </Link>
      </Card>
    </div>
  )
}
