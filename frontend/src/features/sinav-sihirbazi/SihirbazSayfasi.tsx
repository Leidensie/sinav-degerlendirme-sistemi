import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { Breadcrumb } from '@/components/ui/Breadcrumb'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { Stepper } from '@/components/ui/Stepper'
import { Uyari } from '@/components/ui/Uyari'
import { CevapAnahtariAdimi } from '@/features/coktan-secmeli/CevapAnahtariAdimi'
import { DosyaYuklemeAdimi } from '@/features/coktan-secmeli/DosyaYuklemeAdimi'
import { EslestirmeAdimi } from '@/features/coktan-secmeli/EslestirmeAdimi'
import { useDers } from '@/features/dersler/api'
import { DersHatasi } from '@/features/dersler/DersSayfasi'
import { NotDuzenlemeAdimi } from '@/features/not-duzenleme/NotDuzenlemeAdimi'
import { sinavFormatiAdi, sinavTuruAdi, yoldanSinavTuru } from '@/features/dersler/etiketler'
import type { DersDetay, SinavTuru } from '@/features/dersler/types'
import { ApiHatasi } from '@/lib/api'
import { COKTAN_SECMELI_ADIMLARI, gecerliAdim, HAZIR_ADIM_SAYISI } from './adimlar'
import { useSinav } from './api'
import { SinavSilModali } from './SinavSilModali'

/** /dersler/:dersId/:sinavTuru/sihirbaz?adim=N — sihirbazın durumu sunucudaki taslaktadır, sayfa yenilense de kalınan yerden açılır. */
export function SihirbazSayfasi() {
  const { dersId, sinavTuru } = useParams()
  const tur = yoldanSinavTuru(sinavTuru)
  const ders = useDers(dersId)

  if (ders.isPending) return <SayfaYukleniyor />
  if (ders.isError) return <DersHatasi hata={ders.error} />
  if (!tur) return <DersHatasi hata={new Error('Sınav türü geçersiz.')} />
  return <SihirbazIcerigi ders={ders.data} tur={tur} />
}

function SihirbazIcerigi({ ders, tur }: { ders: DersDetay; tur: SinavTuru }) {
  const sinav = useSinav(ders.id, tur)
  const [arama, setArama] = useSearchParams()
  const navigate = useNavigate()
  const [silAcik, setSilAcik] = useState(false)
  const dersYolu = `/dersler/${ders.id}`
  const istenen = arama.get('adim')
  const tamamlanan = sinav.data?.tamamlananAdim

  // Adım adreste yoksa kalınan yer adrese yazılır; böylece bir adım tamamlanınca sayfa kendiliğinden ilerlemez.
  useEffect(() => {
    if (istenen === null && tamamlanan !== undefined) setArama({ adim: String(gecerliAdim(null, tamamlanan)) }, { replace: true })
  }, [istenen, tamamlanan, setArama])

  const breadcrumb = (
    <Breadcrumb
      ogeler={[
        { etiket: `${ders.kod} – ${ders.ad}`, yol: dersYolu },
        { etiket: sinavTuruAdi[tur], yol: dersYolu },
        { etiket: 'Sınav Girişi' },
      ]}
    />
  )

  if (sinav.isPending) return <SayfaYukleniyor metin="Sınav yükleniyor..." />
  if (sinav.isError) {
    const yok = sinav.error instanceof ApiHatasi && sinav.error.durumKodu === 404
    return (
      <div className="space-y-4">
        {breadcrumb}
        <Uyari tur={yok ? 'bilgi' : 'hata'}>{yok ? `Bu derste ${sinavTuruAdi[tur]} sınavı yok.` : sinav.error.message}</Uyari>
        <Link to={dersYolu} className="text-sm text-gray-600 hover:underline">
          ← Ders sayfasına dön
        </Link>
      </div>
    )
  }

  const s = sinav.data
  const adim = gecerliAdim(istenen === null ? null : Number(istenen), s.tamamlananAdim)
  const git = (n: number) => {
    setArama({ adim: String(n) })
    window.scrollTo({ top: 0 })
  }
  const ref = { dersId: ders.id, tur }

  return (
    <div className="space-y-6">
      {breadcrumb}
      <div className="flex flex-wrap items-start gap-3">
        <div>
          <h1 className="text-xl font-semibold">
            {sinavTuruAdi[tur]} · {sinavFormatiAdi[s.format]}
          </h1>
          <p className="mt-1 text-sm text-gray-500">
            {ders.kod} – {ders.ad} · Taslak, her değişiklik sunucuya kaydedilir.
          </p>
        </div>
        <Button varyant="ikincil" className="ml-auto text-red-600" onClick={() => setSilAcik(true)}>
          Sınavı Sil
        </Button>
      </div>

      {s.format === 'AcikUclu' ? (
        <Uyari>Açık uçlu sınav sihirbazı ilerleyen bir aşamada eklenecek.</Uyari>
      ) : (
        <>
          <Card>
            <Stepper
              adimlar={COKTAN_SECMELI_ADIMLARI}
              aktif={adim}
              tamamlanan={s.tamamlananAdim}
              izinli={Math.min(s.tamamlananAdim + 1, HAZIR_ADIM_SAYISI)}
              hazir={HAZIR_ADIM_SAYISI}
              sec={git}
            />
          </Card>
          {adim === 1 && <DosyaYuklemeAdimi s={ref} ileri={() => git(2)} />}
          {adim === 2 && <CevapAnahtariAdimi s={ref} geri={() => git(1)} ileri={() => git(3)} />}
          {adim === 3 && <EslestirmeAdimi s={ref} geri={() => git(2)} ileri={() => git(4)} />}
          {adim === 4 && <NotDuzenlemeAdimi s={ref} geri={() => git(3)} dersYolu={dersYolu} />}
        </>
      )}

      <SinavSilModali
        dersId={ders.id}
        tur={tur}
        acik={silAcik}
        kapat={() => setSilAcik(false)}
        silindi={() => navigate(dersYolu, { replace: true })}
      />
    </div>
  )
}
