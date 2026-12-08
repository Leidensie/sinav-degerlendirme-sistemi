import { Bar, BarChart, CartesianGrid, Cell, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import type { HarfSayisi } from '@/features/not-duzenleme/types'
import { aralikEtiketi, basariSeviyesi, type BasariSeviyesi } from './analizYardimcilari'

/** Tek seri: sıcak, yüzeyle yeterli kontrastı olan tek ton (vurgu sarısı beyaz üstünde çubuk için çok açık). */
export const CUBUK_RENGI = '#b45309'
export const IZGARA = '#e5e7eb'
export const EKSEN = '#6b7280'

/**
 * Puan Dağılımı Grafiği (GEREKSINIMLER §9.1): 0–10 ... 90–100 aralıklarında öğrenci sayısı. `vurgu` verilirse o aralık
 * (dönem raporunda ortalamanın aralığı) tam renkte, diğerleri soluk çizilir.
 */
export function PuanDagilimiGrafigi({ dagilim, vurgu = null }: { dagilim: number[]; vurgu?: number | null }) {
  const veri = dagilim.map((sayi, i) => ({ aralik: aralikEtiketi(i), sayi }))
  return (
    <div className="h-64 w-full" role="img" aria-label={`Puan dağılımı: ${veri.map((v) => `${v.aralik}: ${v.sayi}`).join(', ')}`}>
      <ResponsiveContainer width="100%" height="100%">
        <BarChart data={veri} margin={{ top: 8, right: 8, bottom: 8, left: -16 }} barCategoryGap={2}>
          <CartesianGrid vertical={false} stroke={IZGARA} />
          {/* Dar ekranda etiketler çakışmasın diye eksende aralığın alt sınırı; tam aralık ipucunda. */}
          <XAxis
            dataKey="aralik"
            tick={{ fontSize: 11, fill: EKSEN }}
            tickFormatter={(v: string) => v.split('–')[0]}
            tickLine={false}
            axisLine={{ stroke: IZGARA }}
            interval={0}
            label={{ value: 'Puan (%)', position: 'insideBottomRight', offset: -2, fontSize: 11, fill: EKSEN }}
          />
          <YAxis allowDecimals={false} tick={{ fontSize: 11, fill: EKSEN }} tickLine={false} axisLine={false} />
          <Tooltip
            cursor={{ fill: '#f3f4f6' }}
            formatter={(deger) => [`${String(deger)} öğrenci`, 'Sayı']}
            labelFormatter={(etiket) => `%${String(etiket)} aralığı`}
            contentStyle={{ fontSize: 12, borderRadius: 6, borderColor: IZGARA }}
          />
          <Bar dataKey="sayi" fill={CUBUK_RENGI} radius={[4, 4, 0, 0]} isAnimationActive={false}>
            {veri.map((v, i) => (
              <Cell key={v.aralik} fill={CUBUK_RENGI} fillOpacity={vurgu !== null && vurgu !== i ? 0.45 : 1} />
            ))}
          </Bar>
        </BarChart>
      </ResponsiveContainer>
    </div>
  )
}

const SEVIYE: Record<BasariSeviyesi, { renk: string; ad: string }> = {
  dusuk: { renk: '#dc2626', ad: 'Düşük' },
  orta: { renk: '#d49b00', ad: 'Orta' },
  yuksek: { renk: '#16a34a', ad: 'Yüksek' },
}

export const SEVIYE_ACIKLAMASI = 'Kırmızı < %50 ≤ Sarı < %70 ≤ Yeşil'

/**
 * Soru bazlı başarı halkası (GEREKSINIMLER §9.1). Renk durum bildirir ama tek başına bırakılmaz: oran halkanın ortasında yazar,
 * seviye adı ekran okuyucu ve ipucunda verilir.
 */
export function SoruHalkasi({ soruNo, oran, alt }: { soruNo: number; oran: number | null; alt?: string }) {
  const r = 22
  const cevre = 2 * Math.PI * r
  const seviye = oran === null ? null : SEVIYE[basariSeviyesi(oran)]
  const etiket = oran === null ? `Soru ${soruNo}: öğrenci yok` : `Soru ${soruNo}: doğru %${Math.round(oran)} (${seviye!.ad})`
  return (
    <figure className="flex flex-col items-center gap-1 break-inside-avoid" title={alt ? `${etiket} · ${alt}` : etiket}>
      <svg width="60" height="60" viewBox="0 0 60 60" role="img" aria-label={etiket}>
        <circle cx="30" cy="30" r={r} fill="none" stroke="#e5e7eb" strokeWidth="7" />
        {oran !== null && oran > 0 && (
          <circle
            cx="30"
            cy="30"
            r={r}
            fill="none"
            stroke={seviye!.renk}
            strokeWidth="7"
            strokeLinecap={oran >= 100 ? 'butt' : 'round'}
            strokeDasharray={`${(cevre * Math.min(oran, 100)) / 100} ${cevre}`}
            transform="rotate(-90 30 30)"
          />
        )}
        <text x="30" y="34" textAnchor="middle" fontSize="12" fontWeight="600" fill="#111827">
          {oran === null ? '–' : `%${Math.round(oran)}`}
        </text>
      </svg>
      <figcaption className="text-xs text-gray-600">Soru {soruNo}</figcaption>
    </figure>
  )
}

/** Halkaların renk açıklaması (lejant). */
export function SeviyeLejanti() {
  return (
    <div className="flex flex-wrap gap-3 text-xs text-gray-600">
      {(Object.keys(SEVIYE) as BasariSeviyesi[]).map((k) => (
        <span key={k} className="flex items-center gap-1">
          <span className="h-2.5 w-2.5 rounded-full" style={{ backgroundColor: SEVIYE[k].renk }} />
          {SEVIYE[k].ad} {k === 'dusuk' ? '(< %50)' : k === 'orta' ? '(%50–70)' : '(≥ %70)'}
        </span>
      ))}
    </div>
  )
}

/**
 * Harf Notu Dağılımı (GEREKSINIMLER §9.2, §9.4): şema sırasıyla harf başına öğrenci sayısı, tek seri. `onSec` verilirse çubuğa
 * tıklamak o harfi seçer (dönem raporunda liste süzgeci); seçili harf dışındaki çubuklar soluklaşır. Altta sayılı lejant.
 */
export function HarfDagilimiGrafigi({
  dagilim,
  secili = null,
  onSec,
}: {
  dagilim: HarfSayisi[]
  secili?: string | null
  onSec?: (harf: string) => void
}) {
  const ozet = dagilim.map((d) => `${d.harf}: ${d.sayi}`).join(', ')
  return (
    <div className="space-y-2">
      <div className="h-56 w-full" role="img" aria-label={`Harf notu dağılımı: ${ozet}`}>
        <ResponsiveContainer width="100%" height="100%">
          <BarChart data={dagilim} margin={{ top: 8, right: 8, bottom: 4, left: -16 }} barCategoryGap={6}>
            <CartesianGrid vertical={false} stroke={IZGARA} />
            <XAxis dataKey="harf" tick={{ fontSize: 12, fill: EKSEN }} tickLine={false} axisLine={{ stroke: IZGARA }} interval={0} />
            <YAxis allowDecimals={false} tick={{ fontSize: 11, fill: EKSEN }} tickLine={false} axisLine={false} />
            <Tooltip
              cursor={{ fill: '#f3f4f6' }}
              formatter={(deger) => [`${String(deger)} öğrenci`, 'Sayı']}
              labelFormatter={(etiket) => `${String(etiket)}${onSec ? ' · tıklayınca liste süzülür' : ''}`}
              contentStyle={{ fontSize: 12, borderRadius: 6, borderColor: IZGARA }}
            />
            <Bar
              dataKey="sayi"
              radius={[4, 4, 0, 0]}
              isAnimationActive={false}
              cursor={onSec ? 'pointer' : undefined}
              onClick={onSec ? (d: { payload?: HarfSayisi }) => d.payload && onSec(d.payload.harf) : undefined}
            >
              {dagilim.map((d) => (
                <Cell key={d.harf} fill={CUBUK_RENGI} fillOpacity={secili && secili !== d.harf ? 0.3 : 1} />
              ))}
            </Bar>
          </BarChart>
        </ResponsiveContainer>
      </div>
      <p className="text-xs text-gray-600">{ozet}</p>
    </div>
  )
}
