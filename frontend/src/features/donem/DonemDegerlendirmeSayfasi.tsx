import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Breadcrumb } from '@/components/ui/Breadcrumb'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { IndirDugmesi } from '@/components/ui/IndirDugmesi'
import { OnayModali } from '@/components/ui/OnayModali'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { sayiYaz } from '@/features/analiz/analizYardimcilari'
import { HarfDagilimiGrafigi, PuanDagilimiGrafigi } from '@/features/analiz/Grafikler'
import { useDers } from '@/features/dersler/api'
import { DersHatasi } from '@/features/dersler/DersSayfasi'
import { analizYolu, donemAdi, sinavFormatiAdi, sinavTuruAdi } from '@/features/dersler/etiketler'
import type { DersDetay } from '@/features/dersler/types'
import { yuzde } from '@/features/ogrenme-ciktilari/ciktiYardimcilari'
import { sinavTarihiYaz } from '@/features/sinav-sihirbazi/sinavTarihi'
import { donemExcelIndir, useDonemDegerlendirmesi, useDonemIslemi } from './api'
import { BasariHalkasi, SinavOrtalamalariGrafigi } from './DonemGrafikleri'
import { DURUM_RENKLERI, ortalamaAraligi } from './donemYardimcilari'
import { GanoYuklemeModali } from './GanoYuklemeModali'
import { OgrenciListesi } from './OgrenciListesi'
import type { DonemDegerlendirmesi } from './types'

const tarihYaz = (iso: string) => new Date(iso).toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })

/** /dersler/:dersId/donem-degerlendirme — Dönem Analiz Raporu (GEREKSINIMLER §9.4, §10). */
export function DonemDegerlendirmeSayfasi() {
  const { dersId } = useParams()
  const ders = useDers(dersId)
  if (ders.isPending) return <SayfaYukleniyor />
  if (ders.isError) return <DersHatasi hata={ders.error} />
  return <DonemIcerigi ders={ders.data} />
}

function DonemIcerigi({ ders }: { ders: DersDetay }) {
  const rapor = useDonemDegerlendirmesi(ders.id)
  const dersYolu = `/dersler/${ders.id}`
  const breadcrumb = (
    <div className="print:hidden">
      <Breadcrumb ogeler={[{ etiket: `${ders.kod} – ${ders.ad}`, yol: dersYolu }, { etiket: 'Dönem Değerlendirme' }]} />
    </div>
  )

  if (rapor.isPending) return <SayfaYukleniyor metin="Dönem değerlendirmesi hesaplanıyor..." />
  if (rapor.isError) {
    return (
      <div className="space-y-4">
        {breadcrumb}
        <Uyari tur="hata">{rapor.error.message}</Uyari>
        <Link to={dersYolu} className="text-sm text-gray-600 hover:underline">
          ← Ders sayfasına dön
        </Link>
      </div>
    )
  }

  return (
    <div className="space-y-6 print:space-y-4">
      {breadcrumb}
      <Rapor ders={ders} r={rapor.data} />
    </div>
  )
}

function Rapor({ ders, r }: { ders: DersDetay; r: DonemDegerlendirmesi }) {
  const [ganoAcik, setGanoAcik] = useState(false)
  const [seciliHarf, setSeciliHarf] = useState<string | null>(null)
  const bilgi = useBilgiKutusu('donemDegerlendirme')
  const y = r.kurallar.yonetmelik
  const dersYolu = `/dersler/${ders.id}`

  return (
    <>
      <div className="flex flex-wrap items-start gap-3">
        <div className="mr-auto">
          <div className="flex flex-wrap items-center gap-3">
            <h1 className="text-xl font-semibold">Dönem Değerlendirme</h1>
            <BilgiDugmesi bilgi={bilgi} />
          </div>
          <p className="mt-1 text-sm text-gray-500">
            {r.ders.kod} – {r.ders.ad} · {r.ders.akademikYil} {donemAdi[r.ders.donem]}
          </p>
        </div>
        <div className="flex flex-wrap gap-2 print:hidden">
          <Link to={dersYolu} className="rounded-md px-4 py-2 text-sm text-gray-600 hover:bg-gray-100">
            ← Derse Geri Dön
          </Link>
          {r.sinavlar.map((s) => (
            <Link
              key={s.tur}
              to={analizYolu(ders.id, s.tur)}
              className="rounded-md border border-gray-300 bg-white px-4 py-2 text-sm text-gray-700 hover:bg-gray-50"
            >
              {sinavTuruAdi[s.tur]}
            </Link>
          ))}
          <Button varyant="ikincil" onClick={() => window.print()}>
            Yazdır
          </Button>
          <IndirDugmesi indir={() => donemExcelIndir(ders.id)} title="Kurs Özeti, Öğrenci Puanları, Sınav İstatistikleri, Öğrenme Çıktıları">
            Excel İndir
          </IndirDugmesi>
        </div>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <KuralBilgisi dersId={ders.id} r={r} />
      {r.uyarilar.map((u) => (
        <Uyari key={u} tur="uyari">
          {u}
        </Uyari>
      ))}

      <Kartlar r={r} />

      <div className="grid gap-6 lg:grid-cols-2 print:block print:space-y-4 [&>*]:min-w-0">
        <Card className="space-y-3 break-inside-avoid">
          <h2 className="text-base font-semibold">Sınav Ortalamaları Karşılaştırması</h2>
          <SinavOrtalamalariGrafigi
            satirlar={[
              ...r.sinavlar.map((s) => ({ ad: sinavTuruAdi[s.tur], ortalama: yuzluk(s.ozet.ortalama, s.maksPuan), ogrenci: s.ozet.giren })),
              { ad: 'Ağırlıklı Ort.', ortalama: r.ozet.agirlikli.ortalama, ogrenci: r.ozet.agirlikli.giren },
            ]}
          />
          <div className="flex flex-wrap gap-x-6 gap-y-1 text-sm text-gray-600">
            <span className="font-medium text-gray-700">Ağırlıklı ortalama:</span>
            <span>En düşük: {sayiYaz(r.ozet.agirlikli.enDusuk)}</span>
            <span>En yüksek: {sayiYaz(r.ozet.agirlikli.enYuksek)}</span>
            <span>Medyan: {sayiYaz(r.ozet.agirlikli.medyan)}</span>
            <span>Std. sapma: {sayiYaz(r.ozet.agirlikli.stdSapma)}</span>
          </div>
          {r.sinavlar.some((s) => s.maksPuan !== 100) && (
            <p className="text-xs text-gray-500">Maksimum puanı 100 olmayan sınavların ortalaması 100 üzerinden gösterilir.</p>
          )}
        </Card>

        <Card className="space-y-4 break-inside-avoid">
          <h2 className="text-base font-semibold">Dönem Başarı Özeti</h2>
          <BasariHalkasi
            dilimler={[
              { ad: 'Başarılı (Geçti)', sayi: r.ozet.gecti, renk: DURUM_RENKLERI.Gecti },
              { ad: 'Şartlı (GANO bekliyor)', sayi: r.ozet.sartli, renk: DURUM_RENKLERI.Sartli },
              { ad: 'Başarısız (Kaldı)', sayi: r.ozet.kaldi, renk: DURUM_RENKLERI.Kaldi },
            ]}
            ortaMetin={yuzde(r.ozet.basariOrani)}
            ortaAlt={`${r.ozet.giren} giren`}
          />
          {r.ozet.sinavlaraGirmedi > 0 && (
            <p className="text-xs text-gray-500">
              Hiçbir sınava girmeyen {r.ozet.sinavlaraGirmedi} öğrenci başarı oranına katılmaz (listede "Sınavlara girmedi").
            </p>
          )}
          <SinavIstatistikleri r={r} />
        </Card>

        <Card className="space-y-2 break-inside-avoid">
          <div className="flex flex-wrap items-baseline gap-2">
            <h2 className="mr-auto text-base font-semibold">Harf Notu Dağılımı</h2>
            {seciliHarf ? (
              <button type="button" className="text-xs text-gray-600 underline print:hidden" onClick={() => setSeciliHarf(null)}>
                {seciliHarf} süzgecini kaldır
              </button>
            ) : (
              <span className="text-xs text-gray-500 print:hidden">Çubuğa tıklayınca liste o harfe süzülür.</span>
            )}
          </div>
          <HarfDagilimiGrafigi dagilim={r.harfDagilimi} secili={seciliHarf} onSec={(h) => setSeciliHarf((s) => (s === h ? null : h))} />
          <p className="text-xs text-gray-500">
            Şema: {y.harfSemasi.ad} (sürüm {y.harfSemasi.surum}) · {y.harfSemasi.araliklar.map((a) => `${a.harf} ≥ ${a.altSinir}`).join(', ')}
          </p>
        </Card>

        <Card className="space-y-2 break-inside-avoid">
          <h2 className="text-base font-semibold">Ağırlıklı Puan Dağılımı</h2>
          <PuanDagilimiGrafigi dagilim={r.agirlikliDagilim} vurgu={ortalamaAraligi(r.ozet.agirlikli.ortalama)} />
          <p className="text-xs text-gray-500">Koyu çubuk ortalamanın ({sayiYaz(r.ozet.agirlikli.ortalama)}) bulunduğu aralık. Yalnız sınavlara girenler.</p>
        </Card>
      </div>

      <DonemCiktilari r={r} />

      <OgrenciListesi dersId={ders.id} r={r} seciliHarf={seciliHarf} setSeciliHarf={setSeciliHarf} ganoYukle={() => setGanoAcik(true)} />
      <GanoYuklemeModali acik={ganoAcik} kapat={() => setGanoAcik(false)} dersId={ders.id} ganoEsigi={y.ganoEsigi} />
    </>
  )
}

const yuzluk = (puan: number | null, maks: number) => (puan === null ? null : maks === 100 ? puan : (puan / maks) * 100)

function KuralBilgisi({ dersId, r }: { dersId: string; r: DonemDegerlendirmesi }) {
  const islem = useDonemIslemi(dersId)
  const toast = useToast()
  const [onay, setOnay] = useState(false)
  const y = r.kurallar.yonetmelik
  const ganoMetni = y.ganoEsigi.toLocaleString('tr-TR', { minimumFractionDigits: 2 })
  return (
    <>
      <div className="flex flex-wrap items-center gap-x-4 gap-y-1 rounded-md border border-gray-200 bg-white px-4 py-2 text-xs text-gray-600">
        <span>
          <span className="font-medium text-gray-700">Kurallar:</span> Vize %{y.vizeAgirligi} · Final %{y.finalAgirligi} (Bütünleme finalin yerine) · Geçme{' '}
          {y.gecmeEsigi} · {y.sartliHarfler.join(', ')}: GANO ≥ {ganoMetni} ise geçer
        </span>
        <span>
          {y.harfSemasi.ad} şeması, sürüm {y.harfSemasi.surum}
        </span>
        <span>{tarihYaz(r.kuralTarihi)} tarihinde kopyalandı</span>
        {!r.guncelKurallarFarkli && (
          <Button varyant="hayalet" boyut="kucuk" className="ml-auto print:hidden" onClick={() => setOnay(true)}>
            Yeniden hesapla
          </Button>
        )}
      </div>
      {r.guncelKurallarFarkli && (
        <Uyari tur="uyari">
          <div className="flex flex-wrap items-center gap-3">
            <span className="mr-auto">
              Yönetici notlandırma kurallarını değiştirmiş. Bu rapor, değerlendirme ilk açıldığında ({tarihYaz(r.kuralTarihi)}) kopyalanan kurallarla
              hesaplanıyor; eski raporlar kendiliğinden değişmez.
            </span>
            <Button boyut="kucuk" onClick={() => setOnay(true)} className="print:hidden">
              Güncel kurallarla yeniden hesapla
            </Button>
          </div>
        </Uyari>
      )}
      <OnayModali
        acik={onay}
        baslik="Güncel kurallarla yeniden hesapla"
        onayMetni="Yeniden hesapla"
        tehlikeli={false}
        kapat={() => setOnay(false)}
        yukleniyor={islem.isPending}
        hata={islem.error?.message ?? null}
        onayla={() =>
          islem.mutate(
            { tur: 'yeniden-hesapla' },
            {
              onSuccess: () => {
                setOnay(false)
                toast('Dönem değerlendirmesi güncel kurallarla yeniden hesaplandı')
              },
            },
          )
        }
      >
        <p className="text-sm text-gray-700">
          Notlandırma yönetmeliğinin güncel hali (ağırlıklar, harf şeması, geçme ve GANO kuralı) bu dönem değerlendirmesine kopyalanacak. Harf notları ve
          durumlar değişebilir. Girilen GANO'lar korunur.
        </p>
      </OnayModali>
    </>
  )
}

function Kartlar({ r }: { r: DonemDegerlendirmesi }) {
  const y = r.kurallar.yonetmelik
  const kutu = (etiket: string, deger: string, alt?: string) => (
    <div className="rounded-md bg-gray-50 px-3 py-2">
      <p className="text-xs text-gray-500">{etiket}</p>
      <p className="text-lg font-semibold tabular-nums">{deger}</p>
      {alt && <p className="text-xs text-gray-500">{alt}</p>}
    </div>
  )
  return (
    <Card className="grid grid-cols-2 gap-3 sm:grid-cols-4 break-inside-avoid">
      {kutu(
        'Toplam Öğrenci',
        String(r.ozet.toplam),
        `${r.ozet.giren} giren${r.ozet.sinavlaraGirmedi ? ` · ${r.ozet.sinavlaraGirmedi} sınavlara girmedi` : ''}`,
      )}
      {kutu('Ağırlıklı Ortalama', sayiYaz(r.ozet.agirlikli.ortalama), `medyan ${sayiYaz(r.ozet.agirlikli.medyan)}`)}
      {kutu('Başarı Oranı', yuzde(r.ozet.basariOrani), `Başarılı ${r.ozet.gecti} · Şartlı ${r.ozet.sartli} · Başarısız ${r.ozet.kaldi}`)}
      {kutu('Sınav Ağırlığı', `Vize %${y.vizeAgirligi} · Final %${y.finalAgirligi}`, 'Bütünleme finalin yerine geçer')}
    </Card>
  )
}

function SinavIstatistikleri({ r }: { r: DonemDegerlendirmesi }) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-sm">
        <thead className="text-left text-xs text-gray-500">
          <tr>
            <th className="py-1 pr-2 font-medium">Sınav</th>
            <th className="px-2 py-1 text-right font-medium">Giren</th>
            <th className="px-2 py-1 text-right font-medium">Ort.</th>
            <th className="px-2 py-1 text-right font-medium">Medyan</th>
            <th className="px-2 py-1 text-right font-medium">Std.</th>
            <th className="px-2 py-1 text-right font-medium">En düşük–yüksek</th>
            <th className="py-1 pl-2 text-right font-medium">Başarı</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-100">
          {r.sinavlar.map((s) => (
            <tr key={s.tur}>
              <td className="py-1 pr-2">
                {sinavTuruAdi[s.tur]}
                {sinavTarihiYaz(s.sinavTarihi) && <span className="tabular-nums"> · {sinavTarihiYaz(s.sinavTarihi)}</span>}{' '}
                <span className="text-xs text-gray-500">({sinavFormatiAdi[s.format]})</span>
              </td>
              <td className="px-2 py-1 text-right tabular-nums">
                {s.ozet.giren} / {s.ozet.toplam}
              </td>
              <td className="px-2 py-1 text-right tabular-nums">{sayiYaz(s.ozet.ortalama)}</td>
              <td className="px-2 py-1 text-right tabular-nums">{sayiYaz(s.ozet.medyan)}</td>
              <td className="px-2 py-1 text-right tabular-nums">{sayiYaz(s.ozet.stdSapma)}</td>
              <td className="px-2 py-1 text-right tabular-nums">
                {sayiYaz(s.ozet.enDusuk)}–{sayiYaz(s.ozet.enYuksek)}
              </td>
              <td className="py-1 pl-2 text-right tabular-nums">{yuzde(s.basariOrani)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

/** Öğrenme çıktılarının dönem başarısı (GEREKSINIMLER §7.6 dönem düzeyi): kimliğe göre, vize + etkin sınav ağırlıklarıyla. */
function DonemCiktilari({ r }: { r: DonemDegerlendirmesi }) {
  if (r.ciktilar.length === 0) return null
  const y = r.kurallar.yonetmelik
  return (
    <Card className="space-y-3 break-inside-avoid">
      <h2 className="text-base font-semibold">Öğrenme Çıktıları (Dönem)</h2>
      <p className="text-xs text-gray-500">
        Aynı çıktı (aynı kimlik) birden fazla sınavda kullanıldıysa öğrenci başarısı vize (%{y.vizeAgirligi}) ve etkin sınav (%{y.finalAgirligi}) ağırlıklarıyla
        birleştirilir; çıktının olmadığı ya da hesaplanamadığı sınavın ağırlığı diğerine geçer. Ulaşan: öğrenci başarısı ≥ %{r.kurallar.ciktiEsigi}.
      </p>
      <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="text-left text-xs text-gray-500">
            <tr>
              <th className="py-1 pr-2 font-medium">Çıktı</th>
              {r.sinavlar.map((s) => (
                <th key={s.tur} className="px-2 py-1 text-right font-medium">
                  {sinavTuruAdi[s.tur]}
                </th>
              ))}
              <th className="py-1 pl-2 text-right font-medium">Dönem</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-100">
            {r.ciktilar.map((c) => (
              <tr key={c.ogrenmeCiktisiId}>
                <td className="py-1.5 pr-2">
                  <span className="font-medium">{c.kod}</span> <span className="text-gray-600">{c.aciklama}</span>
                </td>
                {r.sinavlar.map((s) => {
                  const x = c.sinavlar.find((k) => k.tur === s.tur)
                  return (
                    <td key={s.tur} className="px-2 py-1.5 text-right tabular-nums text-gray-600">
                      {x ? (x.ortalama === null ? 'hesaplanamadı' : yuzde(x.ortalama)) : '–'}
                    </td>
                  )
                })}
                <td className="py-1.5 pl-2 text-right tabular-nums">
                  {c.ortalama === null ? (
                    <span className="text-gray-500" title="Soru bazlı puan olmadığı için hesaplanamadı">
                      hesaplanamadı
                    </span>
                  ) : (
                    <>
                      <span className="font-semibold">ort. {yuzde(c.ortalama)}</span>
                      <span className="text-gray-500"> · ulaşan {yuzde(c.ulasanOrani)}</span>
                    </>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Card>
  )
}
