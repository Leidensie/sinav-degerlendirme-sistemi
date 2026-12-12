import { useState } from 'react'
import { Link } from 'react-router'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Breadcrumb } from '@/components/ui/Breadcrumb'
import { Button } from '@/components/ui/Button'
import { IndirDugmesi } from '@/components/ui/IndirDugmesi'
import { Card } from '@/components/ui/Card'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import { donemAdi, sihirbazYolu, sinavTuruAdi } from '@/features/dersler/etiketler'
import type { DersDetay, SinavTuru } from '@/features/dersler/types'
import { sinavTarihiYaz } from '@/features/sinav-sihirbazi/sinavTarihi'
import { yuzde } from '@/features/ogrenme-ciktilari/ciktiYardimcilari'
import { acikUcluAnalizExcelIndir, resmiFormIndir, useAcikUcluAnalizi, useKagitSayisi } from './api'
import { sayiYaz } from './analizYardimcilari'
import { PuanDagilimiGrafigi, SeviyeLejanti, SoruHalkasi } from './Grafikler'
import { CiktiBasarilari, HarfDagilimiKarti } from './RaporBolumleri'
import type { AcikUcluAnalizi } from './types'
import { IokKagitlariKarti } from './IokKagitlariKarti'
import { useRaporGezinme } from '@/features/raporlar/api'
import { DegerlendirmeKarti } from '@/features/yapay-zeka/DegerlendirmeKarti'

/**
 * Açık Uçlu Sınav Analizi (GEREKSINIMLER §9.2): kartlar, öğrenci seçimi, puan dağılımı, soru bazlı ortalamalar ve
 * "Öğrenim Çıktıları ve Soru Eşleşmeleri", harf notu dağılımı (sınava kopyalanan şemayla). Şık dağılımı yoktur.
 */
export function AcikUcluAnalizIcerigi({ ders, tur }: { ders: DersDetay; tur: SinavTuru }) {
  const analiz = useAcikUcluAnalizi(ders.id, tur)
  const bilgi = useBilgiKutusu('acikUcluAnaliz')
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
            <h1 className="text-xl font-semibold">Açık Uçlu Sınav Analizi</h1>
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
          <IndirDugmesi varyant="ikincil" indir={() => acikUcluAnalizExcelIndir(ders.id, tur)} title="Sade analiz Excel'i (özet, sorular, öğrenme çıktıları)">
            Excel İndir
          </IndirDugmesi>
          <IndirDugmesi indir={() => resmiFormIndir(ders.id, tur, kagit)} title="TF-BM-SBA-01 – Sınav Başarısı Analiz ve Değerlendirme Formu (Analiz, Liste, İOK Kağıt)">
            Resmi Form (TF-BM-SBA-01)
          </IndirDugmesi>
        </div>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <Kartlar a={a} />
      {!a.soruBazliPuanYok && a.soruPuansizGirenSayisi > 0 && (
        <Uyari>
          {a.soruPuansizGirenSayisi} öğrencinin soru bazlı puanı yok (yalnız toplam ya da elle girildi). Bu öğrenciler kartlara ve puan dağılımına katılır;
          soru ve öğrenme çıktısı analizine katılmaz ({a.soruBazliOgrenciSayisi} öğrenci).
        </Uyari>
      )}

      <div className="grid gap-6 lg:grid-cols-3 print:block print:space-y-4">
        <OgrenciSecimi a={a} />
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

      <CiktiBasarilari
        ciktilar={a.ciktilar}
        ciktiEsigi={a.kurallar.ciktiEsigi}
        soruBazliPuanYok={a.soruBazliPuanYok}
        baslik="Öğrenim Çıktıları ve Soru Eşleşmeleri"
        soruNotu="Yalnız soru bazlı puanı olan öğrenciler katılır."
      />

      <Card className="space-y-4 break-inside-avoid">
        <div className="flex flex-wrap items-center gap-2">
          <h2 className="mr-auto text-base font-semibold">Soru Bazlı Başarı</h2>
          <SeviyeLejanti />
        </div>
        {a.soruBazliPuanYok ? (
          <p className="text-sm text-gray-500">Soru bazlı puan olmadığı için soru analizi yapılamadı.</p>
        ) : (
          <>
            <p className="text-xs text-gray-500">Her sorudan alınan ortalama puanın tam puana oranı.</p>
            <div className="grid grid-cols-4 gap-3 sm:grid-cols-6 md:grid-cols-8 lg:grid-cols-10">
              {a.sorular.map((s) => (
                <SoruHalkasi
                  key={s.soruNo}
                  soruNo={s.soruNo}
                  oran={s.basariYuzdesi}
                  alt={`ort. ${sayiYaz(s.ortalama)} / ${sayiYaz(s.tamPuan)}${s.ciktilar.length ? ` · ${s.ciktilar.join(', ')}` : ''}`}
                />
              ))}
            </div>
          </>
        )}
      </Card>
      <IokKagitlariKarti dersId={ders.id} tur={tur} />
      <DegerlendirmeKarti s={{ dersId: ders.id, tur }} metin={a.genel.degerlendirme ?? null} duzenlenebilir={duzenlenebilir} />
    </div>
  )
}

function Kartlar({ a }: { a: AcikUcluAnalizi }) {
  const kutu = (etiket: string, deger: string, alt?: string) => (
    <div className="rounded-md bg-gray-50 px-3 py-2">
      <p className="text-xs text-gray-500">{etiket}</p>
      <p className="text-lg font-semibold tabular-nums">{deger}</p>
      {alt && <p className="text-xs text-gray-500">{alt}</p>}
    </div>
  )
  return (
    <Card className="grid grid-cols-2 gap-3 sm:grid-cols-4 break-inside-avoid">
      {kutu('Toplam Öğrenci', String(a.ozet.toplam), `${a.ozet.giren} giren`)}
      {kutu('Ortalama', sayiYaz(a.ozet.ortalama), `medyan ${sayiYaz(a.ozet.medyan)}`)}
      {kutu('Başarı Oranı', yuzde(a.basariOrani), `${a.basariliSayisi} öğrenci ≥ ${sayiYaz(a.kurallar.gecmeEsigi)}`)}
      {kutu('Soru Sayısı', String(a.genel.soruSayisi), `maks. ${sayiYaz(a.genel.maksPuan)} puan`)}
    </Card>
  )
}

/** Öğrenci seçilince ham/düzeltilmiş puan, harf notu, soru puanları ve çıktı başarıları. */
function OgrenciSecimi({ a }: { a: AcikUcluAnalizi }) {
  const [no, setNo] = useState(a.ogrenciler[0]?.ogrenciNo ?? '')
  const o = a.ogrenciler.find((x) => x.ogrenciNo === no)
  return (
    <Card className="space-y-3 break-inside-avoid">
      <h2 className="text-base font-semibold">Öğrenci</h2>
      <select
        aria-label="Öğrenci seç"
        value={no}
        onChange={(e) => setNo(e.target.value)}
        className="w-full rounded-md border border-gray-300 bg-white px-3 py-2 text-sm print:hidden"
      >
        {a.ogrenciler.map((x) => (
          <option key={x.ogrenciNo} value={x.ogrenciNo}>
            {x.ogrenciNo} – {x.adSoyad}
          </option>
        ))}
      </select>
      {o && (
        <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5 text-sm">
          <dt className="text-gray-500">Ham puan</dt>
          <dd className="tabular-nums">{sayiYaz(o.hamPuan)}</dd>
          <dt className="text-gray-500">Düzeltilmiş puan</dt>
          <dd className="font-semibold tabular-nums">{sayiYaz(o.duzeltilmisPuan)}</dd>
          <dt className="text-gray-500">Harf notu</dt>
          <dd className="font-semibold">{o.harf}</dd>
          {o.soruPuanlari ? (
            <>
              <dt className="text-gray-500">Soru puanları</dt>
              <dd className="tabular-nums">{o.soruPuanlari.map((p, i) => `S${i + 1}: ${sayiYaz(p)}`).join(' · ')}</dd>
              {a.ciktilar.map((c) => (
                <div key={c.id} className="contents">
                  <dt className="text-gray-500">{c.kod}</dt>
                  <dd className="tabular-nums">{yuzde(o.ciktiBasarilari[c.id])}</dd>
                </div>
              ))}
            </>
          ) : (
            <>
              <dt className="text-gray-500">Soru puanları</dt>
              <dd className="text-gray-500">Yok (yalnız toplam puan); çıktı analizine katılmaz.</dd>
            </>
          )}
        </dl>
      )}
    </Card>
  )
}
