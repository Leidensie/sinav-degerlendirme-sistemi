import { useEffect, useRef, useState } from 'react'
import { Button } from '@/components/ui/Button'
import { araligiUygula } from './ciktiYardimcilari'
import type { TaslakCikti } from './types'

type Props = {
  ciktilar: TaslakCikti[]
  soruSayisi: number
  /** A kitapçığına göre soru puanları. */
  soruPuanlari: number[]
  sorulariDegistir: (i: number, sorular: number[]) => void
  aciklamaDegistir: (i: number, aciklama: string) => void
  tasi: (i: number, yon: -1 | 1) => void
  sil: (i: number) => void
}

type Surukleme = { satir: number; bas: number; ekle: boolean; onceki: number[] }

const sayi = (n: number) => n.toLocaleString('tr-TR', { maximumFractionDigits: 2 })

/**
 * Öğrenme Çıktıları – Soru İlişkilendirmesi matrisi (GEREKSINIMLER §7.6): satırlar çıktılar, sütunlar A kitapçığına göre sorular.
 * Çıktı sütunu ve başlık satırı sabit; satırda sürükleyerek aralık seçilir (başladığı hücre boşsa ekler, doluysa çıkarır).
 */
export function CiktiMatrisi({ ciktilar, soruSayisi, soruPuanlari, sorulariDegistir, aciklamaDegistir, tasi, sil }: Props) {
  const surukleme = useRef<Surukleme | null>(null)
  const [duzenlenen, setDuzenlenen] = useState<{ i: number; metin: string } | null>(null)
  const sorular = Array.from({ length: soruSayisi }, (_, i) => i + 1)
  const bagli = new Set(ciktilar.flatMap((c) => c.sorular))

  useEffect(() => {
    const bitir = () => (surukleme.current = null)
    window.addEventListener('mouseup', bitir)
    return () => window.removeEventListener('mouseup', bitir)
  }, [])

  const basla = (i: number, s: number) => {
    const onceki = ciktilar[i].sorular
    const ekle = !onceki.includes(s)
    surukleme.current = { satir: i, bas: s, ekle, onceki }
    sorulariDegistir(i, araligiUygula(onceki, s, s, ekle))
  }

  const uzerinde = (i: number, s: number) => {
    const d = surukleme.current
    if (d && d.satir === i) sorulariDegistir(i, araligiUygula(d.onceki, d.bas, s, d.ekle))
  }

  const tekDegistir = (i: number, s: number) => sorulariDegistir(i, araligiUygula(ciktilar[i].sorular, s, s, !ciktilar[i].sorular.includes(s)))

  const metniKaydet = () => {
    if (duzenlenen && duzenlenen.metin.trim() !== '') aciklamaDegistir(duzenlenen.i, duzenlenen.metin)
    setDuzenlenen(null)
  }

  return (
    <div className="max-h-[70vh] overflow-auto rounded-md border border-gray-200 select-none">
      <table className="border-separate border-spacing-0 text-sm">
        <thead>
          <tr>
            <th className="sticky top-0 left-0 z-30 min-w-36 border-r sm:min-w-64 border-b border-gray-200 bg-gray-50 px-3 py-2 text-left font-medium">
              Öğrenme çıktısı
            </th>
            {sorular.map((s) => (
              <th
                key={s}
                scope="col"
                title={`A${s} · ${sayi(soruPuanlari[s - 1] ?? 0)} puan`}
                className="sticky top-0 z-20 min-w-9 border-b border-gray-200 bg-gray-50 px-1 py-2 text-center font-medium"
              >
                {s}
              </th>
            ))}
            <th className="sticky top-0 z-20 border-b border-l border-gray-200 bg-gray-50 px-3 py-2 text-right font-medium whitespace-nowrap">
              Soru · Puan
            </th>
          </tr>
        </thead>
        <tbody>
          {ciktilar.map((c, i) => {
            const puan = c.sorular.reduce((t, s) => t + (soruPuanlari[s - 1] ?? 0), 0)
            return (
              <tr key={c.anahtar} className="group">
                <th scope="row" className="sticky left-0 z-10 border-r border-b border-gray-200 bg-white px-3 py-2 text-left align-top font-normal">
                  {duzenlenen?.i === i ? (
                    <div className="space-y-1">
                      <textarea
                        autoFocus
                        value={duzenlenen.metin}
                        onChange={(e) => setDuzenlenen({ i, metin: e.target.value })}
                        onKeyDown={(e) => {
                          if (e.key === 'Enter' && !e.shiftKey) {
                            e.preventDefault()
                            metniKaydet()
                          }
                          if (e.key === 'Escape') setDuzenlenen(null)
                        }}
                        rows={3}
                        className="w-full rounded border border-gray-300 px-2 py-1 text-sm select-text"
                      />
                      <div className="flex gap-1">
                        <Button boyut="kucuk" onClick={metniKaydet}>
                          Tamam
                        </Button>
                        <Button boyut="kucuk" varyant="hayalet" onClick={() => setDuzenlenen(null)}>
                          Vazgeç
                        </Button>
                      </div>
                    </div>
                  ) : (
                    <>
                      <div className="flex items-start gap-2">
                        <span className="shrink-0 font-semibold">ÖÇ{i + 1}</span>
                        <span className="line-clamp-3 max-w-28 text-gray-700 sm:line-clamp-2 sm:max-w-72" title={c.aciklama}>
                          {c.aciklama}
                        </span>
                      </div>
                      <div className="mt-1 flex flex-wrap gap-x-2 text-xs text-gray-500">
                        <button type="button" className="hover:text-gray-900 hover:underline" onClick={() => sorulariDegistir(i, sorular)}>
                          Tüm sorular
                        </button>
                        <button type="button" className="hover:text-gray-900 hover:underline" onClick={() => sorulariDegistir(i, [])}>
                          Satırı temizle
                        </button>
                        <button type="button" className="hover:text-gray-900 hover:underline" onClick={() => setDuzenlenen({ i, metin: c.aciklama })}>
                          Düzenle
                        </button>
                        <button type="button" aria-label={`ÖÇ${i + 1} yukarı`} disabled={i === 0} className="hover:text-gray-900 disabled:opacity-30" onClick={() => tasi(i, -1)}>
                          ↑
                        </button>
                        <button
                          type="button"
                          aria-label={`ÖÇ${i + 1} aşağı`}
                          disabled={i === ciktilar.length - 1}
                          className="hover:text-gray-900 disabled:opacity-30"
                          onClick={() => tasi(i, 1)}
                        >
                          ↓
                        </button>
                        <button type="button" className="text-red-600 hover:underline" onClick={() => sil(i)}>
                          Sil
                        </button>
                      </div>
                    </>
                  )}
                </th>
                {sorular.map((s) => {
                  const secili = c.sorular.includes(s)
                  return (
                    <td key={s} className="border-b border-gray-100 p-0 text-center group-hover:bg-gray-50">
                      <button
                        type="button"
                        role="checkbox"
                        aria-checked={secili}
                        aria-label={`ÖÇ${i + 1} – soru ${s}`}
                        onMouseDown={(e) => {
                          if (e.button !== 0) return
                          e.preventDefault()
                          basla(i, s)
                        }}
                        onMouseEnter={() => uzerinde(i, s)}
                        // Klavyeyle (Boşluk / Enter) oluşan tıklamada detail 0'dır; fare tıklaması mousedown'da işlendi.
                        onClick={(e) => e.detail === 0 && tekDegistir(i, s)}
                        className="flex h-9 w-full items-center justify-center focus-visible:outline-2 focus-visible:outline-vurgu-600"
                      >
                        <span
                          className={`flex h-5 w-5 items-center justify-center rounded border text-xs ${
                            secili ? 'border-vurgu-600 bg-vurgu-500 font-bold text-gray-900' : 'border-gray-300 bg-white'
                          }`}
                        >
                          {secili ? '✓' : ''}
                        </span>
                      </button>
                    </td>
                  )
                })}
                <td className="border-b border-l border-gray-200 px-3 py-2 text-right whitespace-nowrap tabular-nums">
                  {c.sorular.length} · {sayi(puan)}
                </td>
              </tr>
            )
          })}
        </tbody>
        <tfoot>
          <tr>
            <td className="sticky left-0 z-10 border-r border-gray-200 bg-gray-50 px-3 py-1.5 text-xs text-gray-500">Bağlı çıktı sayısı</td>
            {sorular.map((s) => {
              const sayisi = ciktilar.filter((c) => c.sorular.includes(s)).length
              return (
                <td key={s} className="bg-gray-50 px-1 py-1.5 text-center text-xs">
                  {bagli.has(s) ? (
                    <span className="text-gray-500">{sayisi}</span>
                  ) : (
                    <span title={`Soru ${s} hiçbir çıktıya bağlı değil`} aria-label={`Soru ${s} hiçbir çıktıya bağlı değil`} className="text-vurgu-600">
                      ⚠
                    </span>
                  )}
                </td>
              )
            })}
            <td className="border-l border-gray-200 bg-gray-50" />
          </tr>
        </tfoot>
      </table>
    </div>
  )
}
