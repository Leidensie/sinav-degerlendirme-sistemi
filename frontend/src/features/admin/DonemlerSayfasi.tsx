import { useState } from 'react'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { Spinner } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { donemAdi, donemDurumuAdi } from '@/features/dersler/etiketler'
import type { AkademikDonemDurumu, Donem } from '@/features/dersler/types'
import { useAkademikDonemler, useDonemIslemi, type AkademikDonem } from './api'

const durumRozeti: Record<AkademikDonemDurumu, string> = {
  Acik: 'bg-green-100 text-green-800',
  Kapali: 'bg-vurgu-100 text-gray-800',
  Arsiv: 'bg-gray-200 text-gray-700',
}

/** Bu yıldan başlayarak önerilen akademik yıllar ("2026-2027"). */
function yilSecenekleri(): string[] {
  const simdi = new Date()
  const baslangic = simdi.getMonth() >= 8 ? simdi.getFullYear() : simdi.getFullYear() - 1
  return [baslangic - 1, baslangic, baslangic + 1].map((y) => `${y}-${y + 1}`)
}

type Gecis = { donem: AkademikDonem; durum: AkademikDonemDurumu }

/** Dekanlık › Akademik Dönemler (GEREKSINIMLER-v2 §1): dönem açma, kapatma, arşivleme (arşivlenen dönem salt okunur). */
export function DonemlerSayfasi() {
  const donemler = useAkademikDonemler()
  const islem = useDonemIslemi()
  const toast = useToast()
  const bilgi = useBilgiKutusu('dekanlikDonemler')
  const yillar = yilSecenekleri()
  const [yil, setYil] = useState(yillar[1])
  const [donem, setDonem] = useState<Donem>('Guz')
  const [gecis, setGecis] = useState<Gecis | null>(null)

  const ac = () =>
    islem.mutate(
      { tur: 'ac', yil, donem },
      { onSuccess: (d) => toast(`${d.yil} ${donemAdi[d.donem]} dönemi açıldı`), onError: (h) => toast(h.message, 'hata') },
    )

  const gecisYap = () =>
    gecis &&
    islem.mutate(
      { tur: 'durum', id: gecis.donem.id, durum: gecis.durum },
      {
        onSuccess: (d) => {
          toast(`${d.yil} ${donemAdi[d.donem]} dönemi: ${donemDurumuAdi[d.durum]}`)
          setGecis(null)
        },
      },
    )

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3">
        <h1 className="text-xl font-semibold">Akademik Dönemler</h1>
        <BilgiDugmesi bilgi={bilgi} />
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <Card className="flex flex-wrap items-end gap-3">
        <label className="text-sm">
          <span className="mb-1 block text-gray-600">Akademik Yıl</span>
          <select value={yil} onChange={(e) => setYil(e.target.value)} className="rounded-md border border-gray-300 bg-white px-3 py-2">
            {yillar.map((y) => (
              <option key={y}>{y}</option>
            ))}
          </select>
        </label>
        <label className="text-sm">
          <span className="mb-1 block text-gray-600">Dönem</span>
          <select value={donem} onChange={(e) => setDonem(e.target.value as Donem)} className="rounded-md border border-gray-300 bg-white px-3 py-2">
            <option value="Guz">Güz</option>
            <option value="Bahar">Bahar</option>
          </select>
        </label>
        <Button yukleniyor={islem.isPending && islem.variables?.tur === 'ac'} onClick={ac}>
          Dönemi Aç
        </Button>
      </Card>

      <Card dolgusuz>
        {donemler.isPending ? (
          <div className="flex justify-center py-8 text-vurgu-500">
            <Spinner />
          </div>
        ) : donemler.isError ? (
          <div className="p-4">
            <Uyari tur="hata">{donemler.error.message}</Uyari>
          </div>
        ) : donemler.data.length === 0 ? (
          <p className="py-8 text-center text-sm text-gray-500">Henüz açılmış dönem yok.</p>
        ) : (
          <table className="min-w-full text-sm">
            <thead className="bg-gray-50 text-left text-xs font-medium text-gray-500 uppercase">
              <tr>
                <th className="px-4 py-3">Dönem</th>
                <th className="px-4 py-3">Durum</th>
                <th className="px-4 py-3 text-right">Ders</th>
                <th className="px-4 py-3 text-right">İşlem</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {donemler.data.map((d) => (
                <tr key={d.id}>
                  <td className="px-4 py-3 font-medium">
                    {d.yil} {donemAdi[d.donem]}
                  </td>
                  <td className="px-4 py-3">
                    <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${durumRozeti[d.durum]}`}>{donemDurumuAdi[d.durum]}</span>
                  </td>
                  <td className="px-4 py-3 text-right tabular-nums">{d.dersSayisi}</td>
                  <td className="px-4 py-3">
                    <div className="flex justify-end gap-2">
                      {d.durum === 'Acik' && (
                        <Button boyut="kucuk" varyant="ikincil" onClick={() => setGecis({ donem: d, durum: 'Kapali' })}>
                          Kapat
                        </Button>
                      )}
                      {d.durum === 'Kapali' && (
                        <>
                          <Button boyut="kucuk" varyant="ikincil" onClick={() => setGecis({ donem: d, durum: 'Acik' })}>
                            Yeniden Aç
                          </Button>
                          <Button boyut="kucuk" varyant="ikincil" onClick={() => setGecis({ donem: d, durum: 'Arsiv' })}>
                            Arşivle
                          </Button>
                        </>
                      )}
                      {d.durum === 'Arsiv' && <span className="text-xs text-gray-500">Salt okunur</span>}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>

      <OnayModali
        acik={gecis !== null}
        baslik={gecis ? `${gecis.donem.yil} ${donemAdi[gecis.donem.donem]} · ${donemDurumuAdi[gecis.durum]}` : ''}
        onayMetni={gecis?.durum === 'Arsiv' ? 'Arşivle' : gecis?.durum === 'Kapali' ? 'Kapat' : 'Yeniden Aç'}
        kapat={() => setGecis(null)}
        onayla={gecisYap}
        yukleniyor={islem.isPending}
        hata={islem.isError && islem.variables?.tur === 'durum' ? islem.error.message : null}
        tehlikeli={gecis?.durum === 'Arsiv'}
      >
        <p>
          {gecis?.durum === 'Kapali' && 'Kapalı döneme yeni ders eklenemez. Mevcut sınavlarda not girişi ve raporlar sürer.'}
          {gecis?.durum === 'Acik' && 'Dönem yeniden açılır, bölüm başkanları ders ekleyebilir.'}
          {gecis?.durum === 'Arsiv' &&
            'Arşivlenen dönemin hiçbir kaydı değiştirilemez, raporlar yalnız görüntülenir ve indirilir. Bu işlem geri alınamaz.'}
        </p>
      </OnayModali>
    </div>
  )
}
