import { useState } from 'react'
import { Card } from '@/components/ui/Card'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import { SihirbazAltligi } from '@/features/sinav-sihirbazi/SihirbazAltligi'
import { boyutla, esitTamPuanlar, MAKS_PUAN_EN_FAZLA, puanOku, sayi, SORU_EN_FAZLA, yapiHatasi, yapiOzeti } from './acikUclu'
import { useSoruYapisi, useSoruYapisiKaydet, type SinavRef } from './api'
import type { SoruYapisi } from './types'

type Props = { s: SinavRef; geri: () => void; ileri: () => void }

/**
 * Açık uçlu adım 2 (GEREKSINIMLER §8): soru sayısı ve maksimum puan. Soru tam puanları varsayılan olarak eşit dağıtılır; istenirse
 * elle girilir (toplamı maksimum puana eşit). Tam puanlar öğrenme çıktısı başarısında ve soru puanlarının denetiminde kullanılır.
 */
export function SoruSayisiAdimi({ s, geri, ileri }: Props) {
  const yapi = useSoruYapisi(s)
  if (yapi.isPending) return <SayfaYukleniyor metin="Soru yapısı yükleniyor..." />
  if (yapi.isError) return <Uyari tur="hata">{yapi.error.message}</Uyari>
  return <YapiFormu key={yapi.dataUpdatedAt} s={s} v={yapi.data} geri={geri} ileri={ileri} />
}

function YapiFormu({ s, v, geri, ileri }: Props & { v: SoruYapisi }) {
  const kaydet = useSoruYapisiKaydet(s)
  const [soru, setSoru] = useState(String(v.soruSayisi))
  const [maks, setMaks] = useState(String(v.maksPuan))
  const [dinamik, setDinamik] = useState(v.dinamikPuan)
  const [puanlar, setPuanlar] = useState<string[]>(v.soruPuanlari.map((p) => String(Math.round(p * 100) / 100)))
  const [hata, setHata] = useState<string | null>(null)

  const soruSayisi = Number(soru)
  const maksPuan = puanOku(maks) ?? NaN
  const tamPuanlar = dinamik
    ? Number.isInteger(soruSayisi) && soruSayisi > 0 && soruSayisi <= SORU_EN_FAZLA ? esitTamPuanlar(maksPuan, soruSayisi) : []
    : boyutla(puanlar, Math.max(0, Math.min(soruSayisi || 0, SORU_EN_FAZLA)), '').map((p) => puanOku(p) ?? NaN)
  const istemciHatasi = yapiHatasi(soruSayisi, maksPuan, dinamik, tamPuanlar)
  const toplam = tamPuanlar.reduce((t, p) => t + (Number.isFinite(p) ? p : 0), 0)

  const ileriGit = () => {
    setHata(null)
    kaydet.mutate(
      { soruSayisi, maksPuan, dinamikPuan: dinamik, soruPuanlari: dinamik ? null : tamPuanlar },
      { onSuccess: ileri, onError: (e) => setHata(e.message) },
    )
  }

  return (
    <div className="space-y-4">
      <Card className="space-y-4">
        <div className="flex flex-wrap items-end gap-4">
          <label className="text-sm">
            <span className="mb-1 block font-medium text-gray-700">Soru Sayısı</span>
            <input
              type="number"
              min={1}
              max={SORU_EN_FAZLA}
              value={soru}
              onChange={(e) => setSoru(e.target.value)}
              className="w-28 rounded-md border border-gray-300 px-3 py-2 text-sm"
            />
          </label>
          <label className="text-sm">
            <span className="mb-1 block font-medium text-gray-700">Maksimum Puan</span>
            <input
              type="number"
              min={1}
              max={MAKS_PUAN_EN_FAZLA}
              step={0.5}
              value={maks}
              onChange={(e) => setMaks(e.target.value)}
              className="w-28 rounded-md border border-gray-300 px-3 py-2 text-sm"
            />
          </label>
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={dinamik} onChange={(e) => setDinamik(e.target.checked)} />
            Puanları eşit dağıt
          </label>
        </div>
        {v.onerilenSoruSayisi !== null && (
          <p className="text-xs text-gray-500">Yüklenen listede {v.onerilenSoruSayisi} soru sütunu (S1..S{v.onerilenSoruSayisi}) var.</p>
        )}
        {!istemciHatasi && <Uyari tur="basari">{yapiOzeti(soruSayisi, maksPuan)}.</Uyari>}
        {istemciHatasi && <Uyari tur="hata">{istemciHatasi}</Uyari>}
        {hata && <Uyari tur="hata">{hata}</Uyari>}

        <div>
          <h2 className="mb-2 text-sm font-semibold">Soru tam puanları</h2>
          <div className="grid grid-cols-3 gap-2 sm:grid-cols-6 lg:grid-cols-10">
            {tamPuanlar.map((p, i) => (
              <label key={i} className="text-xs text-gray-600">
                S{i + 1}
                {dinamik ? (
                  <span className="mt-0.5 block rounded-md bg-gray-50 px-2 py-1.5 text-sm tabular-nums text-gray-800">{sayi(p)}</span>
                ) : (
                  <input
                    inputMode="decimal"
                    aria-label={`S${i + 1} tam puanı`}
                    value={puanlar[i] ?? ''}
                    onChange={(e) => setPuanlar(boyutla(puanlar, tamPuanlar.length, '').map((x, j) => (j === i ? e.target.value : x)))}
                    className="mt-0.5 block w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm tabular-nums"
                  />
                )}
              </label>
            ))}
          </div>
          {!dinamik && (
            <p className="mt-2 text-xs text-gray-500">
              Toplam {sayi(toplam)} / {sayi(maksPuan)}
            </p>
          )}
        </div>
      </Card>
      <SihirbazAltligi
        geri={geri}
        ileri={{ etiket: 'Kaydet ve İlerle', tikla: ileriGit, pasif: istemciHatasi !== null, yukleniyor: kaydet.isPending }}
      />
    </div>
  )
}
