import { Bar, BarChart, CartesianGrid, LabelList, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { sayiYaz } from '@/features/analiz/analizYardimcilari'
import { CUBUK_RENGI, EKSEN, IZGARA } from '@/features/analiz/Grafikler'

export type OrtalamaSatiri = { ad: string; ortalama: number | null; ogrenci: number }

/** Sınav Ortalamaları Karşılaştırması (GEREKSINIMLER §9.4): yatay çubuklar, parantezde öğrenci sayısı, değer çubuğun ucunda. */
export function SinavOrtalamalariGrafigi({ satirlar }: { satirlar: OrtalamaSatiri[] }) {
  const veri = satirlar.map((s) => ({ etiket: `${s.ad} (${s.ogrenci})`, ortalama: s.ortalama ?? 0, metin: sayiYaz(s.ortalama) }))
  return (
    <div
      className="w-full"
      style={{ height: 48 * veri.length + 32 }}
      role="img"
      aria-label={`Sınav ortalamaları: ${satirlar.map((s) => `${s.ad} ${sayiYaz(s.ortalama)} (${s.ogrenci} öğrenci)`).join(', ')}`}
    >
      <ResponsiveContainer width="100%" height="100%">
        <BarChart data={veri} layout="vertical" margin={{ top: 4, right: 40, bottom: 4, left: 8 }} barCategoryGap={10}>
          <CartesianGrid horizontal={false} stroke={IZGARA} />
          <XAxis type="number" domain={[0, 100]} tick={{ fontSize: 11, fill: EKSEN }} tickLine={false} axisLine={{ stroke: IZGARA }} />
          <YAxis type="category" dataKey="etiket" width={150} tick={{ fontSize: 12, fill: '#374151' }} tickLine={false} axisLine={false} />
          <Tooltip
            cursor={{ fill: '#f3f4f6' }}
            formatter={(_d, _a, p) => [(p.payload as { metin: string }).metin, 'Ortalama']}
            contentStyle={{ fontSize: 12, borderRadius: 6, borderColor: IZGARA }}
          />
          <Bar dataKey="ortalama" fill={CUBUK_RENGI} radius={[0, 4, 4, 0]} isAnimationActive={false}>
            <LabelList dataKey="metin" position="right" style={{ fontSize: 12, fill: '#111827' }} />
          </Bar>
        </BarChart>
      </ResponsiveContainer>
    </div>
  )
}

export type HalkaDilimi = { ad: string; sayi: number; renk: string }

/**
 * Dönem Başarı Özeti halkası: Geçti / Şartlı / Kaldı (durum renkleri). Renk tek başına bırakılmaz: lejantta ad ve sayı,
 * ortada toplam yazar; dilimler arasında 2px boşluk.
 */
export function BasariHalkasi({ dilimler, ortaMetin, ortaAlt }: { dilimler: HalkaDilimi[]; ortaMetin: string; ortaAlt: string }) {
  const r = 52
  const cevre = 2 * Math.PI * r
  const toplam = dilimler.reduce((t, d) => t + d.sayi, 0)
  const bosluk = dilimler.filter((d) => d.sayi > 0).length > 1 ? 2 : 0
  let bas = 0
  return (
    <div className="flex flex-wrap items-center gap-6">
      <svg width="140" height="140" viewBox="0 0 140 140" role="img" aria-label={dilimler.map((d) => `${d.ad}: ${d.sayi}`).join(', ')}>
        <circle cx="70" cy="70" r={r} fill="none" stroke="#e5e7eb" strokeWidth="16" />
        {toplam > 0 &&
          dilimler.map((d) => {
            const uzunluk = (cevre * d.sayi) / toplam
            const daire = (
              <circle
                key={d.ad}
                cx="70"
                cy="70"
                r={r}
                fill="none"
                stroke={d.renk}
                strokeWidth="16"
                strokeDasharray={`${Math.max(uzunluk - bosluk, 0)} ${cevre}`}
                strokeDashoffset={-bas}
                transform="rotate(-90 70 70)"
              >
                <title>{`${d.ad}: ${d.sayi}`}</title>
              </circle>
            )
            bas += uzunluk
            return d.sayi > 0 ? daire : null
          })}
        <text x="70" y="70" textAnchor="middle" fontSize="20" fontWeight="600" fill="#111827">
          {ortaMetin}
        </text>
        <text x="70" y="88" textAnchor="middle" fontSize="11" fill="#6b7280">
          {ortaAlt}
        </text>
      </svg>
      <ul className="space-y-1.5 text-sm">
        {dilimler.map((d) => (
          <li key={d.ad} className="flex items-center gap-2">
            <span className="h-3 w-3 rounded-sm" style={{ backgroundColor: d.renk }} aria-hidden />
            <span className="text-gray-700">{d.ad}</span>
            <span className="font-semibold tabular-nums">{d.sayi}</span>
          </li>
        ))}
      </ul>
    </div>
  )
}
