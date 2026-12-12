import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import type { SinavTuru } from '@/features/dersler/types'
import { useDegerlendirmeKaydet, useDegerlendirmeOner, useYapayZekaDurumu } from './api'
import { YapayZekaSimgesi } from './YapayZekaSimgesi'

const EN_UZUN = 4000

type Props = { s: { dersId: string; tur: SinavTuru }; metin: string | null; duzenlenebilir: boolean }

/**
 * "Sınavın Değerlendirmesi" (GEREKSINIMLER-v2 §8d): öğretim elemanı yazar ya da yapay zekadan taslak ister, düzenleyip kaydeder.
 * Kaydedilen metin TF-BM-SBA-01'in ilgili kutusuna yazılır. Okuyucu (bölüm başkanı, Dekanlık) yalnız kaydedilmiş metni görür.
 */
export function DegerlendirmeKarti({ s, metin, duzenlenebilir }: Props) {
  const durum = useYapayZekaDurumu()
  const oner = useDegerlendirmeOner(s)
  const kaydet = useDegerlendirmeKaydet(s)
  const toast = useToast()
  const [taslak, setTaslak] = useState<string | null>(null)
  const [yzTaslagi, setYzTaslagi] = useState(false)
  const yzHazir = durum.data?.yapilandirildi === true

  if (!duzenlenebilir) {
    if (!metin) return null
    return (
      <Card className="space-y-2">
        <h2 className="text-base font-semibold">Sınavın Değerlendirmesi</h2>
        <p className="whitespace-pre-line text-sm text-gray-700">{metin}</p>
      </Card>
    )
  }

  const duzenleniyor = taslak !== null
  const kaydetBaslat = () => {
    if (taslak === null) return
    kaydet.mutate(taslak, {
      onSuccess: () => {
        toast(taslak.trim() ? 'Değerlendirme kaydedildi' : 'Değerlendirme silindi')
        setTaslak(null)
        setYzTaslagi(false)
      },
    })
  }
  const taslakIste = () =>
    oner.mutate(undefined, {
      onSuccess: (o) => {
        setTaslak(o.metin ?? '')
        setYzTaslagi(true)
      },
    })

  return (
    <Card className="space-y-3">
      <div className="flex flex-wrap items-center gap-2">
        <h2 className="mr-auto text-base font-semibold">Sınavın Değerlendirmesi</h2>
        {!duzenleniyor && (
          <>
            {yzHazir && (
              <Button varyant="ikincil" boyut="kucuk" className="print:hidden" yukleniyor={oner.isPending} onClick={taslakIste}>
                <YapayZekaSimgesi className="h-3.5 w-3.5" />
                {metin ? 'Yeni Taslak Üret' : 'Yapay Zekayla Taslak Üret'}
              </Button>
            )}
            <Button varyant="ikincil" boyut="kucuk" className="print:hidden" onClick={() => setTaslak(metin ?? '')}>
              {metin ? 'Düzenle' : 'Elle Yaz'}
            </Button>
          </>
        )}
      </div>

      {!duzenleniyor &&
        (metin ? (
          <p className="whitespace-pre-line text-sm text-gray-700">{metin}</p>
        ) : (
          <p className="text-sm text-gray-500 print:hidden">
            Sınavın genel değerlendirmesini ve iyileştirme önerilerini yazın; resmi formdaki (TF-BM-SBA-01) "Sınavın Değerlendirmesi"
            alanına aktarılır.
            {yzHazir
              ? ' Yapay zeka, analizdeki toplu sonuçlardan (öğrenci bilgisi olmadan) bir taslak hazırlayabilir.'
              : durum.data
                ? ` ${durum.data.mesaj}`
                : ''}
          </p>
        ))}
      {oner.isError && <Uyari tur="hata">{oner.error.message}</Uyari>}

      {duzenleniyor && (
        <div className="space-y-2 print:hidden">
          {yzTaslagi && (
            <Uyari tur="uyari">Bu metin yapay zekanın taslağıdır; sayıları ve önerileri kontrol edip düzenleyin. Kaydetmeden hiçbir yerde görünmez.</Uyari>
          )}
          <textarea
            value={taslak}
            onChange={(e) => setTaslak(e.target.value)}
            rows={10}
            maxLength={EN_UZUN}
            aria-label="Sınavın değerlendirmesi"
            className="w-full rounded-md border border-gray-300 px-3 py-2 text-sm"
          />
          <div className="flex flex-wrap items-center gap-2">
            <span className="mr-auto text-xs text-gray-500">
              {taslak.length}/{EN_UZUN}
            </span>
            {kaydet.isError && <span className="text-sm text-red-600">{kaydet.error.message}</span>}
            <Button
              varyant="hayalet"
              onClick={() => {
                setTaslak(null)
                setYzTaslagi(false)
              }}
            >
              Vazgeç
            </Button>
            <Button yukleniyor={kaydet.isPending} onClick={kaydetBaslat}>
              Kaydet
            </Button>
          </div>
        </div>
      )}
    </Card>
  )
}
