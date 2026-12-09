import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import type { SinavTuru } from '@/features/dersler/types'
import { useSinavTarihiKaydet } from './api'
import { SINAV_TARIHI_EN_ERKEN, SINAV_TARIHI_EN_GEC, sinavTarihiHatasi } from './sinavTarihi'

type Props = { dersId: string; tur: SinavTuru; sinavTarihi: string | null }

/**
 * Sihirbazın 1. adımındaki isteğe bağlı "Sınav Tarihi". Hesaplara girmediği için tamamlanmış sınavda da değiştirilebilir
 * (salt okunur alanın dışında durur). Alan bırakılınca kaydedilir.
 */
export function SinavTarihiAlani({ dersId, tur, sinavTarihi }: Props) {
  const kaydet = useSinavTarihiKaydet(dersId, tur)
  const [taslak, setTaslak] = useState<string | null>(null)
  const deger = taslak ?? sinavTarihi ?? ''
  const yerelHata = sinavTarihiHatasi(deger)

  // Klavyeyle yazarken tarayıcı yarım girişte boş değer verir; bu yüzden alan bırakılınca (ya da Temizle ile) kaydedilir.
  const gonder = (yeni: string) => {
    setTaslak(yeni)
    if (sinavTarihiHatasi(yeni) || yeni === (sinavTarihi ?? '')) return
    kaydet.mutate(yeni === '' ? null : yeni, { onSuccess: () => setTaslak(null) })
  }

  const kaydedilmedi = taslak !== null && taslak !== (sinavTarihi ?? '')
  const durum = kaydet.isPending ? 'Kaydediliyor…' : kaydedilmedi ? 'Kaydedilmedi' : sinavTarihi ? 'Kaydedildi' : 'Girilmedi'

  return (
    <Card className="space-y-2">
      <div className="flex flex-wrap items-end gap-3">
        <label className="flex flex-col gap-1 text-sm font-medium">
          <span>
            Sınav Tarihi <span className="font-normal text-gray-500">(isteğe bağlı)</span>
          </span>
          <input
            type="date"
            min={SINAV_TARIHI_EN_ERKEN}
            max={SINAV_TARIHI_EN_GEC}
            value={deger}
            onChange={(e) => setTaslak(e.target.value)}
            onBlur={(e) => gonder(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === 'Enter') gonder(e.currentTarget.value)
            }}
            aria-invalid={yerelHata ? true : undefined}
            className="rounded-md border border-gray-300 bg-white px-3 py-2 text-sm shadow-xs outline-none focus:border-vurgu-500 focus:ring-2 focus:ring-vurgu-100"
          />
        </label>
        {deger !== '' && (
          <Button varyant="hayalet" onClick={() => gonder('')} disabled={kaydet.isPending}>
            Temizle
          </Button>
        )}
        <span className="pb-2 text-xs text-gray-500" aria-live="polite">
          {durum}
        </span>
      </div>
      {(yerelHata ?? (kaydet.isError ? kaydet.error.message : null)) && (
        <p className="text-sm text-red-600">{yerelHata ?? kaydet.error?.message}</p>
      )}
      <p className="text-xs text-gray-500">Resmi formda (TF-BM-SBA-01), analiz raporunda ve dönem Excel'inde gösterilir. Sınav tamamlandıktan sonra da değiştirilebilir.</p>
    </Card>
  )
}
