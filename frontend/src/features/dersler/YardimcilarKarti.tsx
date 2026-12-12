import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { useYardimciAdaylari, useYardimciIslemi } from './api'
import type { DersDetay } from './types'

/**
 * Eğitmenin dersine yardımcı öğretim elemanı ataması (GEREKSINIMLER-v2 §1). Adaylar bölümdeki aktif yardımcılardır.
 * Yardımcı bu kartı görmez, yardımcı atayamaz.
 */
export function YardimcilarKarti({ ders }: { ders: DersDetay }) {
  const saltOkunur = ders.donemDurumu === 'Arsiv'
  const [secili, setSecili] = useState('')
  const adaylar = useYardimciAdaylari(ders.id, !saltOkunur)
  const islem = useYardimciIslemi(ders.id)
  const toast = useToast()

  const secilebilir = (adaylar.data ?? []).filter((a) => !ders.yardimcilar.some((y) => y.id === a.id))

  const ekle = () =>
    secili &&
    islem.mutate(
      { tur: 'ekle', kullaniciId: secili },
      {
        onSuccess: () => {
          toast('Yardımcı derse atandı')
          setSecili('')
        },
      },
    )

  return (
    <Card>
      <h2 className="text-lg font-semibold">Yardımcı Öğretim Elemanları</h2>
      <p className="mt-1 text-sm text-gray-500">
        Yardımcılar bu derste sınav girişi, puanlama, eşleştirme ve rapor işlemlerini yapabilir. Yardımcı atayamaz ve raporu bölüme gönderemez.
      </p>
      <div className="mt-4 space-y-3 text-sm">
        {islem.isError && <Uyari tur="hata">{islem.error.message}</Uyari>}
        {ders.yardimcilar.length === 0 ? (
          <p className="text-gray-500">Bu derse yardımcı atanmadı.</p>
        ) : (
          <ul className="divide-y divide-gray-100 rounded-md border border-gray-200">
            {ders.yardimcilar.map((y) => (
              <li key={y.id} className="flex items-center justify-between px-3 py-2">
                <span>{y.unvan ? `${y.unvan} ${y.adSoyad}` : y.adSoyad}</span>
                {!saltOkunur && (
                  <Button
                    boyut="kucuk"
                    varyant="hayalet"
                    className="text-red-600"
                    disabled={islem.isPending}
                    onClick={() => islem.mutate({ tur: 'cikar', kullaniciId: y.id }, { onSuccess: () => toast('Yardımcının yetkisi kaldırıldı') })}
                  >
                    Yetkiyi Kaldır
                  </Button>
                )}
              </li>
            ))}
          </ul>
        )}
        {!saltOkunur && (
          <div className="flex max-w-xl items-end gap-2">
            <SecimAlani
              etiket="Yardımcı ekle"
              className="flex-1"
              value={secili}
              onChange={(e) => setSecili(e.target.value)}
              disabled={adaylar.isPending}
              secenekler={[
                { deger: '', etiket: secilebilir.length === 0 ? 'Bölümünüzde atanabilecek yardımcı yok' : 'Seçiniz' },
                ...secilebilir.map((a) => ({ deger: a.id, etiket: `${a.unvan ? `${a.unvan} ` : ''}${a.adSoyad} (${a.eposta})` })),
              ]}
            />
            <Button onClick={ekle} disabled={!secili} yukleniyor={islem.isPending}>
              Ata
            </Button>
          </div>
        )}
      </div>
    </Card>
  )
}
