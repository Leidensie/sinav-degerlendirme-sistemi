import { useState } from 'react'
import { Card } from '@/components/ui/Card'
import { Uyari } from '@/components/ui/Uyari'
import { yuzde } from '@/features/ogrenme-ciktilari/ciktiYardimcilari'
import type { HarfNotuSemasi, HarfSayisi } from '@/features/not-duzenleme/types'
import { SIKLAR, sayiYaz, siklariBirlestir } from './analizYardimcilari'
import { HarfDagilimiGrafigi } from './Grafikler'
import type { CiktiAnalizi, SinavAnalizi } from './types'

type CiktiProps = {
  ciktilar: CiktiAnalizi[]
  ciktiEsigi: number
  /** Açık uçlu: hiç soru bazlı puan yok, çıktı başarısı hesaplanamadı (%0 gösterilmez). */
  soruBazliPuanYok?: boolean
  baslik?: string
  soruNotu?: string
}

/**
 * Öğrenme çıktıları başarısı (GEREKSINIMLER §7.6): her çıktı için sınıf ortalaması ve eşiğe ulaşan öğrenci oranı birlikte.
 * Soru bağlanmamış çıktıda ya da soru bazlı puan yokken değer hesaplanamaz; %0 gösterilmez. İki sınav türünde ortak.
 */
export function CiktiBasarilari({
  ciktilar,
  ciktiEsigi,
  soruBazliPuanYok = false,
  baslik = 'Öğrenme Çıktıları Başarısı',
  soruNotu = 'Sorular A kitapçığı numarasıyladır.',
}: CiktiProps) {
  return (
    <Card className="space-y-4 break-inside-avoid">
      <div>
        <h2 className="text-base font-semibold">{baslik}</h2>
        <p className="mt-1 text-xs text-gray-500">
          Öğrenci çıktı başarısı = çıktının sorularından aldığı puan / bu soruların toplam puanı. Ortalama: sınava girenlerin ortalaması. Ulaşan:
          başarısı %{sayiYaz(ciktiEsigi)} ve üzerinde olanlar. {soruNotu}
        </p>
      </div>
      {soruBazliPuanYok && <Uyari>Soru bazlı puan olmadığı için öğrenme çıktısı başarısı hesaplanamadı.</Uyari>}
      <div className="overflow-x-auto">
        <table className="w-full min-w-[640px] text-sm">
          <thead>
            <tr className="border-b border-gray-200 text-left text-xs text-gray-500">
              <th className="py-2 pr-3 font-medium">Çıktı</th>
              <th className="py-2 pr-3 font-medium">Sorular</th>
              <th className="py-2 pr-3 text-right font-medium">Puan</th>
              <th className="w-56 py-2 pr-3 font-medium">Ortalama başarı</th>
              <th className="py-2 text-right font-medium">Ulaşan öğrenci</th>
            </tr>
          </thead>
          <tbody>
            {ciktilar.map((c) => (
              <tr key={c.id} className="border-b border-gray-100 align-top">
                <td className="py-2 pr-3">
                  <span className="font-semibold">{c.kod}</span> <span className="text-gray-700">{c.aciklama}</span>
                </td>
                <td className="py-2 pr-3 text-gray-600">{c.sorular.length > 0 ? c.sorular.join(', ') : '–'}</td>
                <td className="py-2 pr-3 text-right tabular-nums">{sayiYaz(c.toplamPuan)}</td>
                {c.ortalama === null ? (
                  <td colSpan={2} className="py-2 text-gray-500">
                    {soruBazliPuanYok && c.sorular.length > 0
                      ? 'Soru bazlı puan olmadığı için hesaplanamadı.'
                      : 'Soru bağlanmadığı için öğrenme çıktısı başarısı hesaplanamadı.'}
                  </td>
                ) : (
                  <>
                    <td className="py-2 pr-3">
                      <div className="flex items-center gap-2">
                        <div className="h-2 flex-1 rounded-full bg-gray-100" aria-hidden>
                          <div className="h-2 rounded-full bg-gray-700" style={{ width: `${Math.min(c.ortalama, 100)}%` }} />
                        </div>
                        <span className="w-14 text-right font-semibold tabular-nums">{yuzde(c.ortalama)}</span>
                      </div>
                    </td>
                    <td className="py-2 text-right whitespace-nowrap tabular-nums">
                      <span className="font-semibold">{yuzde(c.ulasanOrani)}</span>{' '}
                      <span className="text-xs text-gray-500">
                        ({c.ulasanSayisi}/{c.ogrenciSayisi})
                      </span>
                    </td>
                  </>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <ul className="space-y-0.5 text-sm text-gray-700">
        {ciktilar
          .filter((c) => c.ortalama !== null)
          .map((c) => (
            <li key={c.id}>
              <strong>{c.kod}</strong>: ortalama {yuzde(c.ortalama)} · ulaşan öğrenci {yuzde(c.ulasanOrani)}
            </li>
          ))}
      </ul>
    </Card>
  )
}

/** Şık Bazlı Seçenek Dağılımı (GEREKSINIMLER §9.1): her soru (A numarası) için A–E ve boş seçilme oranları; kitapçık süzgeci. */
export function SikDagilimiTablosu({ a }: { a: SinavAnalizi }) {
  const [kitapcik, setKitapcik] = useState<string | null>(null)
  const kitapciklar = [...new Set(a.sorular.flatMap((s) => s.siklar.map((k) => k.kitapcik)))].sort()
  const satirlar = a.sorular.map((s) => ({ s, b: siklariBirlestir(s.siklar, kitapcik) }))
  const farkliVar = satirlar.some((x) => x.b.dogruSiklar === null && x.b.ogrenciSayisi > 0)

  return (
    <Card className="space-y-3">
      <div className="flex flex-wrap items-center gap-2">
        <h2 className="mr-auto text-base font-semibold">Şık Bazlı Seçenek Dağılımı</h2>
        {kitapciklar.length > 1 && (
          <div className="flex gap-1 print:hidden" role="group" aria-label="Kitapçık">
            {[null, ...kitapciklar].map((k) => (
              <button
                key={k ?? 'tumu'}
                type="button"
                aria-pressed={kitapcik === k}
                onClick={() => setKitapcik(k)}
                className={`rounded-md border px-2.5 py-1 text-xs ${kitapcik === k ? 'border-vurgu-600 bg-vurgu-100 font-semibold' : 'border-gray-300 bg-white hover:bg-gray-50'}`}
              >
                {k === null ? 'Tümü' : `${k} kitapçığı`}
              </button>
            ))}
          </div>
        )}
      </div>
      <p className="text-xs text-gray-500">
        Sorular A kitapçığı numarasıyla. Doğru şık ✓ ile işaretli. Oranlar soru analizine katılan öğrencilere göre.
        {farkliVar && ' "Kitapçıklarda farklı" yazan sorularda doğru şık kitapçıklarda farklıdır; ayrıntı için kitapçık seçin.'}
      </p>
      <div className="overflow-x-auto">
        <table className="w-full min-w-[560px] text-sm tabular-nums">
          <thead>
            <tr className="border-b border-gray-200 text-xs text-gray-500">
              <th className="py-2 pr-2 text-left font-medium">Soru</th>
              {SIKLAR.map((h) => (
                <th key={h} className="px-1 py-2 text-center font-medium">
                  {h === '-' ? 'Boş' : h}
                </th>
              ))}
              <th className="py-2 pl-2 text-left font-medium">Doğru</th>
            </tr>
          </thead>
          <tbody>
            {satirlar.map(({ s, b }) => (
              <tr key={s.soruNo} className="border-b border-gray-100">
                <td className="py-1.5 pr-2 font-medium">{s.soruNo}</td>
                {SIKLAR.map((h) => {
                  const oran = b.ogrenciSayisi === 0 ? 0 : (b.sayilar[h] / b.ogrenciSayisi) * 100
                  const dogru = h !== '-' && b.dogruSiklar?.includes(h)
                  return (
                    <td key={h} className="px-1 py-1">
                      <div
                        className={`rounded px-1 py-0.5 text-center text-xs ${dogru ? 'bg-green-100 font-semibold text-green-900 ring-1 ring-green-600' : ''}`}
                        style={dogru ? undefined : { backgroundColor: `rgba(75, 85, 99, ${(oran / 100) * 0.35})` }}
                        title={`${b.sayilar[h]} öğrenci`}
                      >
                        {dogru && '✓ '}%{Math.round(oran)}
                      </div>
                    </td>
                  )
                })}
                <td className="py-1.5 pl-2 text-xs text-gray-600">{b.dogruSiklar ?? (b.ogrenciSayisi > 0 ? 'Kitapçıklarda farklı' : '–')}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Card>
  )
}

/** Öğrenci Performans İncelemesi (GEREKSINIMLER §9.1): seçilen öğrencinin her sorudaki cevabı, doğru cevap ve çıktı başarıları. */
export function OgrenciIncelemesi({ a }: { a: SinavAnalizi }) {
  const [arama, setArama] = useState('')
  const [secili, setSecili] = useState<string>(a.ogrenciler[0]?.ogrenciNo ?? '')
  const kucuk = arama.toLocaleLowerCase('tr-TR')
  const liste = a.ogrenciler
    .filter((o) => kucuk === '' || o.ogrenciNo.includes(kucuk) || o.adSoyad.toLocaleLowerCase('tr-TR').includes(kucuk))
    .sort((x, y) => x.adSoyad.localeCompare(y.adSoyad, 'tr'))
  const o = a.ogrenciler.find((x) => x.ogrenciNo === secili)

  return (
    <Card className="space-y-4 print:hidden">
      <h2 className="text-base font-semibold">Öğrenci Performans İncelemesi</h2>
      <div className="flex flex-col gap-2 sm:flex-row">
        <input
          type="search"
          value={arama}
          onChange={(e) => setArama(e.target.value)}
          placeholder="Numara ya da ad ara"
          aria-label="Öğrenci ara"
          className="rounded-md border border-gray-300 px-3 py-2 text-sm sm:w-56"
        />
        <select
          value={secili}
          onChange={(e) => setSecili(e.target.value)}
          aria-label="Öğrenci seç"
          className="min-w-0 flex-1 rounded-md border border-gray-300 bg-white px-3 py-2 text-sm"
        >
          {liste.length === 0 && <option value="">Eşleşen öğrenci yok</option>}
          {liste.map((x) => (
            <option key={x.ogrenciNo} value={x.ogrenciNo}>
              {x.adSoyad} – {x.ogrenciNo} ({sayiYaz(x.duzeltilmisPuan)} puan)
            </option>
          ))}
        </select>
      </div>

      {o && (
        <>
          <div className="grid grid-cols-2 gap-3 text-sm sm:grid-cols-4">
            <Bilgi etiket="Kitapçık" deger={o.kitapcik ?? '–'} />
            <Bilgi etiket="Ham puan" deger={sayiYaz(o.hamPuan)} />
            <Bilgi etiket="Düzeltilmiş puan" deger={sayiYaz(o.duzeltilmisPuan)} />
            <Bilgi etiket="Harf notu" deger={o.harf} />
            <Bilgi etiket="Doğru sayısı" deger={o.cevaplar ? `${o.cevaplar.filter((c) => c.dogru).length} / ${o.cevaplar.length}` : '–'} />
          </div>
          {o.cevaplar === null ? (
            <Uyari>Bu öğrencinin optik cevabı yok; puanı elle girildi. Soru ve çıktı analizine katılmaz.</Uyari>
          ) : (
            <>
              <div className="flex flex-wrap gap-2 text-sm">
                {a.ciktilar.map((c) => (
                  <span key={c.id} className="rounded-md bg-gray-50 px-2 py-1">
                    <strong>{c.kod}</strong> {yuzde(o.ciktiBasarilari[c.id])}
                  </span>
                ))}
              </div>
              <div className="overflow-x-auto">
                <table className="w-full min-w-[480px] text-sm">
                  <thead>
                    <tr className="border-b border-gray-200 text-left text-xs text-gray-500">
                      <th className="py-2 pr-3 font-medium">Soru (A)</th>
                      {o.kitapcik !== 'A' && <th className="py-2 pr-3 font-medium">Kitapçıktaki no</th>}
                      <th className="py-2 pr-3 font-medium">Verdiği cevap</th>
                      <th className="py-2 pr-3 font-medium">Doğru cevap</th>
                      <th className="py-2 pr-3 font-medium">Sonuç</th>
                      <th className="py-2 text-right font-medium">Puan</th>
                    </tr>
                  </thead>
                  <tbody>
                    {o.cevaplar.map((c) => (
                      <tr key={c.soruNo} className="border-b border-gray-100">
                        <td className="py-1.5 pr-3 font-medium">{c.soruNo}</td>
                        {o.kitapcik !== 'A' && (
                          <td className="py-1.5 pr-3 text-gray-600">
                            {o.kitapcik}
                            {c.kitapcikSoruNo}
                          </td>
                        )}
                        <td className="py-1.5 pr-3">{c.verilen === '-' ? <span className="text-gray-400">Boş</span> : c.verilen}</td>
                        <td className="py-1.5 pr-3">{c.dogruSiklar || '–'}</td>
                        <td className={`py-1.5 pr-3 font-medium ${c.dogru ? 'text-green-700' : 'text-red-600'}`}>{c.dogru ? '✓ Doğru' : c.verilen === '-' ? '– Boş' : '✗ Yanlış'}</td>
                        <td className="py-1.5 text-right tabular-nums">
                          {sayiYaz(c.alinan)} / {sayiYaz(c.puan)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </>
      )}
    </Card>
  )
}

function Bilgi({ etiket, deger }: { etiket: string; deger: string }) {
  return (
    <div className="rounded-md bg-gray-50 px-3 py-2">
      <p className="text-xs text-gray-500">{etiket}</p>
      <p className="font-semibold tabular-nums">{deger}</p>
    </div>
  )
}

/** Sınav analizindeki Harf Notu Dağılımı kartı; şema sınav tamamlanırken kopyalanan snapshot'tır. */
export function HarfDagilimiKarti({ dagilim, sema }: { dagilim: HarfSayisi[]; sema: HarfNotuSemasi }) {
  return (
    <Card className="space-y-2 break-inside-avoid">
      <div className="flex flex-wrap items-baseline gap-2">
        <h2 className="mr-auto text-base font-semibold">Harf Notu Dağılımı</h2>
        <span className="text-xs text-gray-500" title={sema.araliklar.map((a) => `${a.harf} ≥ ${a.altSinir}`).join(', ')}>
          Şema: {sema.ad} (sürüm {sema.surum})
        </span>
      </div>
      <HarfDagilimiGrafigi dagilim={dagilim} />
    </Card>
  )
}
