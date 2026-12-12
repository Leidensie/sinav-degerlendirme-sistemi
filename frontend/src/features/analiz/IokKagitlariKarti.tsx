import { Card } from '@/components/ui/Card'
import { IndirDugmesi } from '@/components/ui/IndirDugmesi'
import { Spinner } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import type { SinavTuru } from '@/features/dersler/types'
import { iokKagitlariIndir, useIokKagitlari, useKagitSayisi } from './api'
import { sayiYaz } from './analizYardimcilari'
import type { CevapDurumu, IokKagidi, IokKagitlari } from './types'

const DURUM_RENGI: Record<CevapDurumu, string> = {
  Dogru: 'text-green-700',
  Yanlis: 'text-red-600',
  Bos: 'text-gray-400',
}

const DURUM_ADI: Record<CevapDurumu, string> = { Dogru: 'doğru', Yanlis: 'yanlış', Bos: 'boş' }

/**
 * İyi / Orta / Kötü kağıtlar (GEREKSINIMLER-v2 §6). Her gruptan kaç kağıt alınacağı seçilir (1–10); seçim adres çubuğunda durur ve
 * TF-BM-SBA-01'in İOK Kağıt sayfası ile ayrı İOK Excel'i de bu sayıyla üretilir.
 */
export function IokKagitlariKarti({ dersId, tur }: { dersId: string; tur: SinavTuru }) {
  const [kagit, setKagit] = useKagitSayisi()
  const sorgu = useIokKagitlari(dersId, tur, kagit)

  return (
    <Card className="space-y-4 break-inside-avoid">
      <div className="flex flex-wrap items-center gap-3">
        <h2 className="mr-auto text-base font-semibold">İyi / Orta / Kötü Kağıtlar</h2>
        <label className="flex items-center gap-2 text-sm print:hidden">
          <span className="text-gray-600">Her gruptan</span>
          <select
            value={kagit}
            onChange={(e) => setKagit(Number(e.target.value))}
            className="rounded-md border border-gray-300 bg-white px-2 py-1 text-sm shadow-xs outline-none focus:border-vurgu-500 focus:ring-2 focus:ring-vurgu-100"
          >
            {Array.from({ length: sorgu.data?.enFazlaKagit ?? 10 }, (_, i) => i + 1).map((n) => (
              <option key={n} value={n}>
                {n}
              </option>
            ))}
          </select>
          <span className="text-gray-600">kağıt</span>
        </label>
        <div className="print:hidden">
          <IndirDugmesi varyant="ikincil" indir={() => iokKagitlariIndir(dersId, tur, kagit)} title="Yalnız İyi / Orta / Kötü kağıtları içeren Excel">
            İOK Excel
          </IndirDugmesi>
        </div>
      </div>
      {sorgu.isPending ? (
        <div className="flex justify-center py-6 text-vurgu-500">
          <Spinner />
        </div>
      ) : sorgu.isError ? (
        <Uyari tur="hata">{sorgu.error.message}</Uyari>
      ) : (
        <Icerik k={sorgu.data} />
      )}
    </Card>
  )
}

function Icerik({ k }: { k: IokKagitlari }) {
  if (k.iyi.length === 0) return <p className="text-sm text-gray-500">Soru bazlı puan olmadığı için İyi / Orta / Kötü kağıt seçilemedi.</p>
  const n = k.kagitSayisi === 1 ? '' : `${k.kagitSayisi} `
  return (
    <>
      <p className="text-xs text-gray-500">
        İyi: en yüksek {n}puan · Orta: sınıf ortalamasına ({sayiYaz(k.ortalama)}) en yakın {n}puan · Kötü: en düşük {n}puan. Eşitlikte küçük öğrenci
        numarası önce gelir.
        {k.cevapli && ' Hücrede öğrencinin cevabı ve aldığı puan; yanlış ve boş cevapta doğru şık parantez içinde.'}
      </p>
      <Tablo k={k} />
    </>
  )
}

function Tablo({ k }: { k: IokKagitlari }) {
  const gruplar = [
    ['İyi', k.iyi],
    ['Orta', k.orta],
    ['Kötü', k.kotu],
  ] as const
  const kagitlar = gruplar.flatMap(([ad, grup]) => grup.map((g, i) => ({ ad, g, ilk: i === 0 })))
  const ayrac = 'border-l-2 border-gray-200'
  return (
    <div className="overflow-x-auto">
      <table className="min-w-full text-sm">
        <thead className="bg-gray-50 text-xs font-medium text-gray-500">
          <tr>
            <th rowSpan={2} className="px-2 py-1.5 text-left align-bottom">
              Soru
            </th>
            <th rowSpan={2} className="px-2 py-1.5 text-right align-bottom whitespace-nowrap">
              Soru puanı
            </th>
            <th rowSpan={2} className="px-2 py-1.5 text-right align-bottom whitespace-nowrap">
              Sınıf ort.
            </th>
            {gruplar.map(([ad, grup]) => (
              <th key={ad} colSpan={grup.length} className={`px-2 pt-1.5 text-center text-sm font-semibold text-gray-800 ${ayrac}`}>
                {ad}
              </th>
            ))}
          </tr>
          <tr>
            {kagitlar.map(({ ad, g, ilk }) => (
              <th key={`${ad}-${g.ogrenciNo}`} className={`px-2 py-1.5 text-right font-normal ${ilk ? ayrac : ''}`}>
                <div className="font-semibold text-gray-800">{sayiYaz(g.puan, 0)} puan</div>
                <div className="whitespace-nowrap">{g.ogrenciNo}</div>
                <div className="max-w-36 truncate" title={g.adSoyad}>
                  {g.adSoyad}
                </div>
              </th>
            ))}
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-100">
          {k.sorular.map((s, i) => (
            <tr key={s.soruNo}>
              <td className="px-2 py-1">S{s.soruNo}</td>
              <td className="px-2 py-1 text-right tabular-nums">{sayiYaz(s.puan)}</td>
              <td className="px-2 py-1 text-right tabular-nums text-gray-600">{sayiYaz(s.sinifOrtalamasi)}</td>
              {kagitlar.map(({ ad, g, ilk }) => (
                <Hucre key={`${ad}-${g.ogrenciNo}`} g={g} i={i} sinif={ilk ? ayrac : ''} />
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function Hucre({ g, i, sinif }: { g: IokKagidi; i: number; sinif: string }) {
  const c = g.cevaplar?.[i]
  return (
    <td className={`px-2 py-1 text-right whitespace-nowrap tabular-nums ${sinif}`}>
      {c && (
        <span className={`mr-2 font-medium ${DURUM_RENGI[c.durum]}`} title={`Cevap ${DURUM_ADI[c.durum]}, doğru şık: ${c.dogru}`}>
          {c.durum === 'Bos' ? '–' : c.verilen}
          {c.durum !== 'Dogru' && <span className="font-normal text-gray-500"> ({c.dogru})</span>}
        </span>
      )}
      {sayiYaz(g.soruPuanlari[i])}
    </td>
  )
}
