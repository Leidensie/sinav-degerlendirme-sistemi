import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Uyari } from '@/components/ui/Uyari'
import type { SinavRef } from '@/features/ogrenme-ciktilari/api'
import type { TaslakCikti } from '@/features/ogrenme-ciktilari/types'
import { type SoruCiktiOnerisi, useCiktiOner, useYapayZekaDurumu } from './api'
import { ciktiOnerileriniUygula } from './yapayZekaYardimcilari'
import { YapayZekaSimgesi } from './YapayZekaSimgesi'

type Satir = SoruCiktiOnerisi & { kabul: boolean }

/**
 * Soru–öğrenme çıktısı önerisi (GEREKSINIMLER-v2 §8c). Ekrandaki çıktılar (kaydedilmemiş olsalar da) ve onaylı A kitapçığı metinleriyle
 * istenir. Öneriler tabloda düzenlenir ya da çıkarılır; "Matrise Ekle" yalnız işaretleri ekler, kaydetmek adımın kendi düğmesindedir.
 */
export function CiktiOneriPaneli({ s, taslak, uygula }: { s: SinavRef; taslak: TaslakCikti[]; uygula: (t: TaslakCikti[]) => void }) {
  const durum = useYapayZekaDurumu()
  const oner = useCiktiOner(s)
  const [satirlar, setSatirlar] = useState<Satir[] | null>(null)
  const [ikincilDahil, setIkincilDahil] = useState(true)

  if (durum.data?.yapilandirildi !== true || taslak.length === 0) return null

  const iste = () =>
    oner.mutate(
      taslak.map((c, i) => ({ sira: i + 1, aciklama: c.aciklama })),
      { onSuccess: (o) => setSatirlar(o.map((x) => ({ ...x, kabul: x.birincil !== null }))) },
    )

  const degistir = (soruNo: number, d: Partial<Satir>) => setSatirlar((l) => l && l.map((x) => (x.soruNo === soruNo ? { ...x, ...d } : x)))
  const secenek = (n: number | null) => (n === null ? '' : String(n))
  const sayi = (v: string) => (v === '' ? null : Number(v))

  if (!satirlar) {
    return (
      <div className="space-y-2">
        <div className="flex flex-wrap items-center gap-2">
          <Button varyant="ikincil" yukleniyor={oner.isPending} onClick={iste}>
            <YapayZekaSimgesi />
            Soruları Yapay Zekayla Eşleştir
          </Button>
          <span className="text-xs text-gray-500">Onaylı soru metinleri ve yukarıdaki çıktılar kullanılır; öneriler siz onaylayınca matrise eklenir.</span>
        </div>
        {oner.isError && <Uyari tur="hata">{oner.error.message}</Uyari>}
      </div>
    )
  }

  const kabul = satirlar.filter((x) => x.kabul && x.birincil !== null)
  return (
    <div className="space-y-3 rounded-md border border-violet-200 bg-violet-50/40 p-3">
      <div className="flex flex-wrap items-center gap-2">
        <YapayZekaSimgesi />
        <h3 className="mr-auto text-sm font-semibold">Yapay zeka önerisi ({satirlar.length} soru)</h3>
        <label className="flex items-center gap-1.5 text-xs">
          <input type="checkbox" checked={ikincilDahil} onChange={(e) => setIkincilDahil(e.target.checked)} />
          İkincil çıktıları da ekle
        </label>
      </div>
      {satirlar.length === 0 ? (
        <p className="text-sm text-gray-600">Yapay zeka hiçbir soru için uygun çıktı bulamadı.</p>
      ) : (
        <div className="max-h-80 overflow-auto rounded border border-gray-200 bg-white">
          <table className="w-full text-sm">
            <thead className="sticky top-0 bg-gray-50 text-left text-xs text-gray-500">
              <tr>
                <th className="px-2 py-1.5">Ekle</th>
                <th className="px-2 py-1.5">Soru</th>
                <th className="px-2 py-1.5">Birincil</th>
                <th className="px-2 py-1.5">İkincil</th>
                <th className="px-2 py-1.5">Gerekçe</th>
              </tr>
            </thead>
            <tbody>
              {satirlar.map((x) => (
                <tr key={x.soruNo} className={`border-t border-gray-100 ${x.kabul ? '' : 'text-gray-400'}`}>
                  <td className="px-2 py-1">
                    <input
                      type="checkbox"
                      checked={x.kabul}
                      onChange={(e) => degistir(x.soruNo, { kabul: e.target.checked })}
                      aria-label={`${x.soruNo}. soru önerisini ekle`}
                    />
                  </td>
                  <td className="px-2 py-1 tabular-nums">{x.soruNo}</td>
                  {(['birincil', 'ikincil'] as const).map((alan) => (
                    <td key={alan} className="px-2 py-1">
                      <select
                        value={secenek(x[alan])}
                        onChange={(e) => degistir(x.soruNo, { [alan]: sayi(e.target.value) })}
                        aria-label={`${x.soruNo}. soru ${alan} çıktı`}
                        className="rounded border border-gray-300 bg-white px-1 py-0.5 text-xs"
                      >
                        <option value="">–</option>
                        {taslak.map((c, i) => (
                          <option key={c.anahtar} value={i + 1}>
                            ÖÇ{i + 1}
                          </option>
                        ))}
                      </select>
                    </td>
                  ))}
                  <td className="px-2 py-1 text-xs text-gray-600">{x.gerekce}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <div className="flex flex-wrap justify-end gap-2">
        <Button varyant="hayalet" onClick={() => setSatirlar(null)}>
          Vazgeç
        </Button>
        <Button
          disabled={kabul.length === 0}
          onClick={() => {
            uygula(ciktiOnerileriniUygula(taslak, kabul.map((x) => (ikincilDahil ? x : { ...x, ikincil: null }))))
            setSatirlar(null)
          }}
        >
          Matrise Ekle ({kabul.length})
        </Button>
      </div>
    </div>
  )
}
