import { useState } from 'react'
import { BilgiliBaslik } from '@/components/bilgi/BilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { GeciciSifreKutusu } from '@/components/ui/GeciciSifreKutusu'
import { Modal } from '@/components/ui/Modal'
import { Spinner } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import type { BilgiAnahtari } from '@/lib/bilgiMetinleri'
import { useSifreTalebiIsle, useSifreTalepleri, type SifreTalebi, type SifreTalebiOnayi, type TalepDurumu } from './api'

const sekmeler: { durum: TalepDurumu; etiket: string }[] = [
  { durum: 'Bekleyen', etiket: 'Bekleyenler' },
  { durum: 'Onaylanan', etiket: 'Onaylananlar' },
  { durum: 'Reddedilen', etiket: 'Reddedilenler' },
]

const durumRozeti: Record<TalepDurumu, string> = {
  Bekleyen: 'bg-vurgu-100 text-gray-800',
  Onaylanan: 'bg-green-100 text-green-800',
  Reddedilen: 'bg-red-100 text-red-700',
}

const tarihBicimi = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })

type Props = {
  /** API tabanı: Dekanlık için "/yonetim", bölüm başkanı için "/bolumler/{bolumId}". */
  taban: string
  bilgiAnahtari: BilgiAnahtari
  /** Bu sayfaya kimlerin talebi düşer (sayfanın altındaki açıklama). */
  kimler: string
}

/**
 * Şifre sıfırlama talepleri (GEREKSINIMLER-v2 §2): öğretim elemanı ve yardımcının talebi bölüm başkanına, bölüm başkanınınki Dekanlığa düşer.
 * Onaylanan talepte rastgele geçici şifre üretilir ve yalnız bir kez gösterilir.
 */
export function SifreTalepleriSayfasi({ taban, bilgiAnahtari, kimler }: Props) {
  const [durum, setDurum] = useState<TalepDurumu>('Bekleyen')
  const talepler = useSifreTalepleri(taban, durum)

  return (
    <div className="space-y-4">
      <BilgiliBaslik anahtar={bilgiAnahtari}>Şifre Sıfırlama Talepleri</BilgiliBaslik>
      <Card dolgusuz>
        <div role="tablist" className="flex gap-1 overflow-x-auto border-b border-gray-200 px-4">
          {sekmeler.map((s) => (
            <button
              key={s.durum}
              role="tab"
              type="button"
              aria-selected={durum === s.durum}
              onClick={() => setDurum(s.durum)}
              className={`-mb-px shrink-0 border-b-2 px-3 py-3 text-sm ${
                durum === s.durum
                  ? 'border-vurgu-500 font-medium text-gray-900'
                  : 'border-transparent text-gray-500 hover:text-gray-700'
              }`}
            >
              {s.etiket}
            </button>
          ))}
        </div>
        <div className="p-4">
          {talepler.isPending ? (
            <div className="flex justify-center py-8 text-vurgu-500">
              <Spinner />
            </div>
          ) : talepler.isError ? (
            <Uyari tur="hata">{talepler.error.message}</Uyari>
          ) : talepler.data.length === 0 ? (
            <p className="py-8 text-center text-sm text-gray-500">Bu sekmede talep yok.</p>
          ) : (
            <TalepTablosu taban={taban} talepler={talepler.data} />
          )}
        </div>
      </Card>
      <Uyari tur="bilgi">
        Bu sayfaya {kimler} talepleri düşer. Onayladığınız talepte rastgele bir geçici şifre üretilir ve yalnız bir kez gösterilir.
        Kullanıcı ilk girişte yeni şifre belirlemek zorundadır.
      </Uyari>
    </div>
  )
}

function TalepTablosu({ taban, talepler }: { taban: string; talepler: SifreTalebi[] }) {
  const isle = useSifreTalebiIsle(taban)
  const toast = useToast()
  const [onay, setOnay] = useState<SifreTalebiOnayi | null>(null)

  const islemYap = (t: SifreTalebi, islem: 'onayla' | 'reddet') =>
    isle.mutate(
      { id: t.id, islem },
      {
        onSuccess: (sonuc) => {
          if ('geciciSifre' in sonuc) setOnay(sonuc)
          else toast(`${t.adSoyad} talebi reddedildi`)
        },
        onError: (e) => toast(e.message, 'hata'),
      },
    )

  return (
    <div className="overflow-x-auto">
      <Modal acik={onay !== null} kapat={() => setOnay(null)} baslik="Şifre Sıfırlandı" altlik={<Button onClick={() => setOnay(null)}>Tamam</Button>}>
        {onay && <GeciciSifreKutusu adSoyad={onay.talep.adSoyad} eposta={onay.talep.eposta} sifre={onay.geciciSifre} />}
      </Modal>
      <table className="w-full text-left text-sm">
        <thead className="text-xs text-gray-500 uppercase">
          <tr>
            <th className="py-2 pr-4 font-medium">Ad Soyad</th>
            <th className="py-2 pr-4 font-medium">E-posta</th>
            <th className="py-2 pr-4 font-medium">Tarih</th>
            <th className="py-2 pr-4 font-medium">Durum</th>
            <th className="py-2 text-right font-medium">İşlem</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-100">
          {talepler.map((t) => {
            const buIslemde = isle.isPending && isle.variables?.id === t.id
            return (
              <tr key={t.id}>
                <td className="py-3 pr-4">{t.adSoyad}</td>
                <td className="py-3 pr-4 text-gray-600">{t.eposta}</td>
                <td className="py-3 pr-4 whitespace-nowrap text-gray-600">{tarihBicimi.format(new Date(t.tarih))}</td>
                <td className="py-3 pr-4">
                  <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${durumRozeti[t.durum]}`}>{t.durum}</span>
                </td>
                <td className="py-3 text-right whitespace-nowrap">
                  {t.durum === 'Bekleyen' ? (
                    <div className="inline-flex gap-2">
                      <Button
                        boyut="kucuk"
                        varyant="basari"
                        disabled={isle.isPending}
                        yukleniyor={buIslemde && isle.variables?.islem === 'onayla'}
                        onClick={() => islemYap(t, 'onayla')}
                      >
                        Onayla
                      </Button>
                      <Button
                        boyut="kucuk"
                        varyant="ikincil"
                        disabled={isle.isPending}
                        yukleniyor={buIslemde && isle.variables?.islem === 'reddet'}
                        onClick={() => islemYap(t, 'reddet')}
                      >
                        Reddet
                      </Button>
                    </div>
                  ) : (
                    <span className="text-xs text-gray-500">
                      {t.islemTarihi ? tarihBicimi.format(new Date(t.islemTarihi)) : '—'}
                    </span>
                  )}
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
