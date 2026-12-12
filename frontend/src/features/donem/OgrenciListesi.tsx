import { useState } from 'react'
import { Card } from '@/components/ui/Card'
import { sayiYaz } from '@/features/analiz/analizYardimcilari'
import { sinavTuruAdi } from '@/features/dersler/etiketler'
import {
  donemListesi,
  durumAdi,
  suzgeceUyar,
  type DonemSiralama,
  type DonemSiralamaAnahtari,
  type DurumSuzgeci,
} from './donemYardimcilari'
import type { DonemDegerlendirmesi, DonemOgrencisi } from './types'

const DURUM_SUZGECLERI: { deger: DurumSuzgeci; etiket: string }[] = [
  { deger: 'tumu', etiket: 'Tümü' },
  { deger: 'Gecti', etiket: 'Geçti' },
  { deger: 'Sartli', etiket: 'Şartlı' },
  { deger: 'Kaldi', etiket: 'Kaldı' },
  { deger: 'girmedi', etiket: 'Sınavlara girmedi' },
  { deger: 'eksik', etiket: 'Eksik liste' },
]

const DURUM_ROZETI = {
  Gecti: 'bg-green-100 text-green-800',
  Sartli: 'bg-vurgu-100 text-gray-900',
  Kaldi: 'bg-red-100 text-red-800',
} as const

type Props = {
  r: DonemDegerlendirmesi
  seciliHarf: string | null
  setSeciliHarf: (h: string | null) => void
}

/**
 * Tüm Öğrenci Listesi (GEREKSINIMLER §9.4): Öğrenci No, Ad Soyad, Vize, Final, Büt, Etkin Sınav, Ağırlıklı Ort., Harf, Durum.
 * Harf ve durum süzgeçleri, arama, sıralama.
 */
export function OgrenciListesi({ r, seciliHarf, setSeciliHarf }: Props) {
  const [arama, setArama] = useState('')
  const [durum, setDurum] = useState<DurumSuzgeci>('tumu')
  const [siralama, setSiralama] = useState<DonemSiralama>({ anahtar: 'no', artan: true })
  const harfler = r.kurallar.yonetmelik.harfSemasi.araliklar.map((a) => a.harf)
  const suzgec = { arama, harf: seciliHarf, durum }
  const gorunen = donemListesi(r.ogrenciler, suzgec, siralama, harfler)
  const sayi = (d: DurumSuzgeci) => r.ogrenciler.filter((o) => suzgeceUyar(o, { arama: '', harf: null, durum: d })).length
  const butVar = r.sinavlar.some((s) => s.tur === 'Butunleme')
  const finalVar = r.sinavlar.some((s) => s.tur === 'Final')

  const baslik = (anahtar: DonemSiralamaAnahtari, etiket: string, sinif = 'text-right') => (
    <th className={`px-2 py-2 font-medium ${sinif}`} aria-sort={siralama.anahtar === anahtar ? (siralama.artan ? 'ascending' : 'descending') : undefined}>
      <button
        type="button"
        className="inline-flex items-center gap-1 hover:text-gray-900"
        onClick={() => setSiralama((s) => ({ anahtar, artan: s.anahtar === anahtar ? !s.artan : anahtar === 'no' || anahtar === 'ad' || anahtar === 'harf' }))}
      >
        {etiket}
        <span className="text-[10px] text-gray-400 print:hidden">{siralama.anahtar === anahtar ? (siralama.artan ? '▲' : '▼') : '↕'}</span>
      </button>
    </th>
  )

  const suzgecDugmesi = (secili: boolean, etiket: string, tikla: () => void, adet?: number) => (
    <button
      key={etiket}
      type="button"
      aria-pressed={secili}
      onClick={tikla}
      className={`rounded-full border px-3 py-1 text-xs ${secili ? 'border-gray-900 bg-gray-900 text-white' : 'border-gray-300 bg-white text-gray-700 hover:bg-gray-50'}`}
    >
      {etiket}
      {adet !== undefined && <span className="ml-1 opacity-70">{adet}</span>}
    </button>
  )

  return (
    <Card className="space-y-3">
      <div className="flex flex-wrap items-center gap-2">
        <h2 className="mr-auto text-base font-semibold">Tüm Öğrenci Listesi</h2>
        <input
          type="search"
          value={arama}
          onChange={(e) => setArama(e.target.value)}
          placeholder="Numara ya da ad ara"
          aria-label="Öğrenci ara"
          className="w-56 rounded-md border border-gray-300 px-3 py-1.5 text-sm print:hidden"
        />
      </div>

      <div className="space-y-2 print:hidden">
        <div className="flex flex-wrap items-center gap-1.5" role="group" aria-label="Harf süzgeci">
          <span className="mr-1 text-xs text-gray-500">Harf:</span>
          {suzgecDugmesi(seciliHarf === null, 'Tümü', () => setSeciliHarf(null))}
          {r.harfDagilimi.map((h) => suzgecDugmesi(seciliHarf === h.harf, h.harf, () => setSeciliHarf(seciliHarf === h.harf ? null : h.harf), h.sayi))}
        </div>
        <div className="flex flex-wrap items-center gap-1.5" role="group" aria-label="Durum süzgeci">
          <span className="mr-1 text-xs text-gray-500">Durum:</span>
          {DURUM_SUZGECLERI.filter((d) => d.deger === 'tumu' || d.deger === durum || sayi(d.deger) > 0).map((d) =>
            suzgecDugmesi(durum === d.deger, d.etiket, () => setDurum(d.deger), d.deger === 'tumu' ? undefined : sayi(d.deger)),
          )}
        </div>
      </div>

      <p className="text-xs text-gray-500">
        {gorunen.length} / {r.ogrenciler.length} öğrenci · Puanlar 100 üzerinden; "–" sınava girmedi ya da listede yok (ağırlıklıda 0 sayılır).
      </p>

      <div className="max-h-[70vh] overflow-auto rounded-md border border-gray-200 print:max-h-none print:overflow-visible">
        <table className="w-full text-sm">
          <thead className="sticky top-0 z-10 bg-gray-50 text-left text-xs text-gray-600 shadow-sm">
            <tr>
              {baslik('no', 'Öğrenci No', 'text-left')}
              {baslik('ad', 'Ad Soyad', 'text-left')}
              {baslik('vize', 'Vize')}
              {finalVar && baslik('final', 'Final')}
              {butVar && baslik('butunleme', 'Büt')}
              {baslik('etkin', 'Etkin Sınav')}
              {baslik('agirlikli', 'Ağırlıklı Ort.')}
              {baslik('harf', 'Harf', 'text-center')}
              <th className="px-2 py-2 font-medium">Durum</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-100">
            {gorunen.length === 0 && (
              <tr>
                <td colSpan={9} className="px-3 py-6 text-center text-gray-500">
                  Süzgece uyan öğrenci yok.
                </td>
              </tr>
            )}
            {gorunen.map((o) => (
              <Satir key={o.ogrenciNo} o={o} finalVar={finalVar} butVar={butVar} />
            ))}
          </tbody>
        </table>
      </div>
    </Card>
  )
}

const puan = (p: number | null) => (p === null ? '–' : sayiYaz(p))

function Satir({ o, finalVar, butVar }: { o: DonemOgrencisi; finalVar: boolean; butVar: boolean }) {
  return (
    <tr className={o.sinavlaraGirmedi ? 'text-gray-500' : ''}>
      <td className="px-2 py-1 font-mono">{o.ogrenciNo}</td>
      <td className="px-2 py-1">
        {o.adSoyad}
        {o.eksikListeler.length > 0 && (
          <span
            className="ml-2 rounded bg-vurgu-100 px-1.5 py-0.5 text-[11px] text-gray-800"
            title={`${o.eksikListeler.map((t) => sinavTuruAdi[t]).join(', ')} listesinde yok; o sınav 0 sayıldı.`}
          >
            ⚠ {o.eksikListeler.map((t) => sinavTuruAdi[t]).join(', ')} listesinde yok
          </span>
        )}
      </td>
      <td className="px-2 py-1 text-right tabular-nums">{puan(o.vize)}</td>
      {finalVar && <td className="px-2 py-1 text-right tabular-nums">{puan(o.final)}</td>}
      {butVar && <td className="px-2 py-1 text-right tabular-nums">{puan(o.butunleme)}</td>}
      <td className="px-2 py-1 text-right tabular-nums">
        {o.etkin === null ? (
          '–'
        ) : (
          <>
            {sayiYaz(o.etkin)}
            <span className="ml-1 text-xs text-gray-500">({o.etkinSinav === 'Butunleme' ? 'Büt' : 'Final'})</span>
          </>
        )}
      </td>
      <td className="px-2 py-1 text-right font-semibold tabular-nums">{sayiYaz(o.agirlikli)}</td>
      <td className="px-2 py-1 text-center font-semibold">{o.harf}</td>
      <td className="px-2 py-1">
        {o.sinavlaraGirmedi ? (
          <span className="rounded bg-gray-100 px-1.5 py-0.5 text-xs text-gray-700" title="Hiçbir sınava girmedi; harf notu FF, durumu Kaldı.">
            Sınavlara girmedi
          </span>
        ) : (
          <span
            className={`rounded px-1.5 py-0.5 text-xs font-medium ${DURUM_ROZETI[o.durum]}`}
            title={o.durum === 'Sartli' ? 'Şartlı harf (DC) aldı.' : undefined}
          >
            {durumAdi[o.durum]}
          </span>
        )}
      </td>
    </tr>
  )
}
