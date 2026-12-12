import { Link, useParams } from 'react-router'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Breadcrumb } from '@/components/ui/Breadcrumb'
import { Button } from '@/components/ui/Button'
import { IndirDugmesi } from '@/components/ui/IndirDugmesi'
import { Card } from '@/components/ui/Card'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import { useDers } from '@/features/dersler/api'
import { DersHatasi } from '@/features/dersler/DersSayfasi'
import { donemAdi, sihirbazYolu, sinavFormatiAdi, sinavTuruAdi, yoldanSinavTuru } from '@/features/dersler/etiketler'
import type { DersDetay, SinavTuru } from '@/features/dersler/types'
import { yuzde } from '@/features/ogrenme-ciktilari/ciktiYardimcilari'
import { useSinav } from '@/features/sinav-sihirbazi/api'
import { sinavTarihiYaz } from '@/features/sinav-sihirbazi/sinavTarihi'
import { AcikUcluAnalizIcerigi } from './AcikUcluAnaliz'
import { analizExcelIndir, resmiFormIndir, useSinavAnalizi, useKagitSayisi } from './api'
import { sayiYaz } from './analizYardimcilari'
import { PuanDagilimiGrafigi, SeviyeLejanti, SoruHalkasi } from './Grafikler'
import { CiktiBasarilari, HarfDagilimiKarti, OgrenciIncelemesi, SikDagilimiTablosu } from './RaporBolumleri'
import type { SinavAnalizi } from './types'
import { IokKagitlariKarti } from './IokKagitlariKarti'
import { useRaporGezinme } from '@/features/raporlar/api'
import { DegerlendirmeKarti } from '@/features/yapay-zeka/DegerlendirmeKarti'

/** /dersler/:dersId/:sinavTuru/analiz — Sınav Başarı Analiz Raporu (GEREKSINIMLER §9.1) ya da Açık Uçlu Sınav Analizi (§9.2). */
export function SinavAnalizSayfasi() {
  const { dersId, sinavTuru } = useParams()
  const tur = yoldanSinavTuru(sinavTuru)
  const ders = useDers(dersId)

  if (ders.isPending) return <SayfaYukleniyor />
  if (ders.isError) return <DersHatasi hata={ders.error} />
  if (!tur) return <DersHatasi hata={new Error('Sınav türü geçersiz.')} />
  return <BicimeGoreAnaliz ders={ders.data} tur={tur} />
}

/** Çoktan seçmeli ve açık uçlu sınavın analiz raporları farklıdır (GEREKSINIMLER §9.1, §9.2); sınavın biçimine göre açılır. */
function BicimeGoreAnaliz({ ders, tur }: { ders: DersDetay; tur: SinavTuru }) {
  const sinav = useSinav(ders.id, tur)
  if (sinav.isPending) return <SayfaYukleniyor />
  if (sinav.data?.format === 'AcikUclu') return <AcikUcluAnalizIcerigi ders={ders} tur={tur} />
  return <AnalizIcerigi ders={ders} tur={tur} />
}

function AnalizIcerigi({ ders, tur }: { ders: DersDetay; tur: SinavTuru }) {
  const analiz = useSinavAnalizi(ders.id, tur)
  const bilgi = useBilgiKutusu('sinavAnalizi')
  const { dersYolu, geriEtiketi, duzenlenebilir } = useRaporGezinme(ders)
  const [kagit] = useKagitSayisi()

  const breadcrumb = (
    <div className="print:hidden">
      <Breadcrumb
        ogeler={[
          { etiket: `${ders.kod} – ${ders.ad}`, yol: dersYolu },
          { etiket: sinavTuruAdi[tur], yol: dersYolu },
          { etiket: 'Analiz' },
        ]}
      />
    </div>
  )

  if (analiz.isPending) return <SayfaYukleniyor metin="Analiz verileri yükleniyor..." />
  if (analiz.isError) {
    return (
      <div className="space-y-4">
        {breadcrumb}
        <Uyari tur="hata">{analiz.error.message}</Uyari>
        <div className="flex gap-4 text-sm">
          {duzenlenebilir && (
            <Link to={sihirbazYolu(ders.id, tur)} className="text-gray-700 underline">
              Sınav girişine git
            </Link>
          )}
          <Link to={dersYolu} className="text-gray-600 hover:underline">
            ← {geriEtiketi}
          </Link>
        </div>
      </div>
    )
  }

  const a = analiz.data
  return (
    <div className="space-y-6 print:space-y-4">
      {breadcrumb}
      <div className="flex flex-wrap items-start gap-3">
        <div className="mr-auto">
          <div className="flex flex-wrap items-center gap-3">
            <h1 className="text-xl font-semibold">Sınav Başarı Analiz Raporu</h1>
            <BilgiDugmesi bilgi={bilgi} />
          </div>
          <p className="mt-1 text-sm text-gray-500">
            {a.genel.dersKodu} – {a.genel.dersAdi} · {sinavTuruAdi[a.genel.sinavTuru]} · {a.genel.akademikYil} {donemAdi[a.genel.donem]}
            {sinavTarihiYaz(a.genel.sinavTarihi) && ` · Sınav tarihi: ${sinavTarihiYaz(a.genel.sinavTarihi)}`}
          </p>
        </div>
        <div className="flex flex-wrap gap-2 print:hidden">
          <Link to={dersYolu} className="rounded-md px-4 py-2 text-sm text-gray-600 hover:bg-gray-100">
            ← {geriEtiketi}
          </Link>
          {duzenlenebilir && (
            <Link to={sihirbazYolu(ders.id, tur)} className="rounded-md border border-gray-300 bg-white px-4 py-2 text-sm text-gray-700 hover:bg-gray-50">
              Sınavı Düzenle
            </Link>
          )}
          <Button varyant="ikincil" onClick={() => window.print()}>
            Yazdır
          </Button>
          <IndirDugmesi varyant="ikincil" indir={() => analizExcelIndir(ders.id, tur)} title="Sade analiz Excel'i (özet, sorular, öğrenme çıktıları)">
            Excel İndir
          </IndirDugmesi>
          <IndirDugmesi indir={() => resmiFormIndir(ders.id, tur, kagit)} title="TF-BM-SBA-01 – Sınav Başarısı Analiz ve Değerlendirme Formu (Analiz, Liste, İOK Kağıt)">
            Resmi Form (TF-BM-SBA-01)
          </IndirDugmesi>
        </div>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <Kartlar a={a} />
      {a.optiksizGirenSayisi > 0 && (
        <Uyari>
          {a.optiksizGirenSayisi} öğrencinin puanı elle girildi (optik cevabı yok). Bu öğrenciler kartlara, başarı oranına ve puan dağılımına katılır;
          soru, şık ve öğrenme çıktısı analizine katılmaz ({a.soruAnaliziOgrenciSayisi} öğrenci).
        </Uyari>
      )}

      <div className="grid gap-6 lg:grid-cols-3 print:block print:space-y-4">
        <GenelBilgiler a={a} />
        <Card className="space-y-3 lg:col-span-2 break-inside-avoid">
          <h2 className="text-base font-semibold">Puan Dağılımı</h2>
          <PuanDagilimiGrafigi dagilim={a.puanDagilimi} />
          <div className="flex flex-wrap gap-x-6 gap-y-1 text-sm text-gray-600">
            <span>En düşük: {sayiYaz(a.ozet.enDusuk)}</span>
            <span>En yüksek: {sayiYaz(a.ozet.enYuksek)}</span>
            <span>Medyan: {sayiYaz(a.ozet.medyan)}</span>
            <span>Std. sapma: {sayiYaz(a.ozet.stdSapma)}</span>
          </div>
        </Card>
      </div>

      <HarfDagilimiKarti dagilim={a.harfDagilimi} sema={a.harfSemasi} />

      <CiktiBasarilari ciktilar={a.ciktilar} ciktiEsigi={a.kurallar.ciktiEsigi} />

      <Card className="space-y-4 break-inside-avoid">
        <div className="flex flex-wrap items-center gap-2">
          <h2 className="mr-auto text-base font-semibold">Soru Bazlı Başarı Analizi</h2>
          <SeviyeLejanti />
        </div>
        <p className="text-xs text-gray-500">Her soruyu doğru cevaplayanların yüzdesi, A kitapçığı numarasıyla.</p>
        <div className="grid grid-cols-4 gap-3 sm:grid-cols-6 md:grid-cols-8 lg:grid-cols-10">
          {a.sorular.map((s) => (
            <SoruHalkasi
              key={s.soruNo}
              soruNo={s.soruNo}
              oran={s.dogruOrani}
              alt={`${s.dogruSayisi}/${s.ogrenciSayisi} doğru · ${sayiYaz(s.puan)} puan${s.ciktilar.length ? ` · ${s.ciktilar.join(', ')}` : ''}`}
            />
          ))}
        </div>
      </Card>

      <SikDagilimiTablosu a={a} />
      <OgrenciIncelemesi a={a} />
      <IokKagitlariKarti dersId={ders.id} tur={tur} />
      <DegerlendirmeKarti s={{ dersId: ders.id, tur }} metin={a.genel.degerlendirme ?? null} duzenlenebilir={duzenlenebilir} />
    </div>
  )
}

function Kartlar({ a }: { a: SinavAnalizi }) {
  const kutu = (etiket: string, deger: string, alt?: string) => (
    <div className="rounded-md bg-gray-50 px-3 py-2">
      <p className="text-xs text-gray-500">{etiket}</p>
      <p className="text-lg font-semibold tabular-nums">{deger}</p>
      {alt && <p className="text-xs text-gray-500">{alt}</p>}
    </div>
  )
  return (
    <Card className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6 break-inside-avoid">
      {kutu('Toplam Öğrenci', String(a.ozet.toplam), `${a.ozet.giren} giren`)}
      {kutu('Ortalama Puan', sayiYaz(a.ozet.ortalama))}
      {kutu('Başarı Oranı', yuzde(a.basariOrani), `${a.basariliSayisi} öğrenci ≥ ${sayiYaz(a.kurallar.gecmeEsigi)}`)}
      {kutu('Medyan', sayiYaz(a.ozet.medyan))}
      {kutu('Standart Sapma', sayiYaz(a.ozet.stdSapma))}
      {kutu('Min / Maks', `${sayiYaz(a.ozet.enDusuk)} / ${sayiYaz(a.ozet.enYuksek)}`)}
    </Card>
  )
}

function GenelBilgiler({ a }: { a: SinavAnalizi }) {
  const g = a.genel
  const satirlar: [string, string][] = [
    ['Ders adı', g.dersAdi],
    ['Ders kodu', g.dersKodu],
    ['Sınav türü', sinavTuruAdi[g.sinavTuru]],
    ['Sınav formatı', sinavFormatiAdi[g.format]],
    ['Sınav tarihi', sinavTarihiYaz(g.sinavTarihi) ?? '-'],
    ['Soru sayısı', String(g.soruSayisi)],
    ['Maks. puan', sayiYaz(g.maksPuan)],
    ['Kitapçık sayısı', String(g.kitapcikSayisi)],
    ['Geçme eşiği', sayiYaz(a.kurallar.gecmeEsigi)],
    ['Çıktı eşiği', `%${sayiYaz(a.kurallar.ciktiEsigi)}`],
  ]
  return (
    <Card className="break-inside-avoid">
      <h2 className="mb-3 text-base font-semibold">Genel Bilgiler</h2>
      <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5 text-sm">
        {satirlar.map(([k, v]) => (
          <div key={k} className="contents">
            <dt className="text-gray-500">{k}</dt>
            <dd>{v}</dd>
          </div>
        ))}
      </dl>
      {g.tamamlanmaTarihi && (
        <p className="mt-3 text-xs text-gray-500">Tamamlanma: {new Date(g.tamamlanmaTarihi).toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })}</p>
      )}
    </Card>
  )
}
