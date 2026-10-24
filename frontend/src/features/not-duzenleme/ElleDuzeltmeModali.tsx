import { useEffect, useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { Spinner } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import { useDuzeltmeGecmisi, type SinavRef } from './api'
import { sayiYaz } from './notYardimcilari'
import { GIRMEDI_PUANI, type NotSatiri, type PuanAlani } from './types'

type Props = {
  s: SinavRef
  satir: NotSatiri | null
  maksPuan: number
  kapat: () => void
  kaydet: (alan: PuanAlani, yeniPuan: number | null, aciklama: string | null) => void
  yukleniyor: boolean
  hata: string | null
}

const alanAdi: Record<PuanAlani, string> = { HamPuan: 'Ham puan', DuzeltilmisPuan: 'Düzeltilmiş puan' }

const puanMetni = (p: number | undefined) => (p === undefined || p === GIRMEDI_PUANI ? '' : String(p))
const hesaplananMetni = (p: number) => (p === GIRMEDI_PUANI ? 'yok (optik kaydı yok)' : sayiYaz(p))

/**
 * Elle düzeltme (itiraz vb.): ham puan değiştirilirse kalemler ona uygulanır; düzeltilmiş puan değiştirilirse doğrudan son puan olur.
 * "Girmedi" görünen öğrenciye de puan girilebilir (optik kağıdı okunamadı / kayboldu): açıklama zorunludur, öğrenci girmiş sayılır.
 * Her değişiklik geçmişe yazılır (kim, ne zaman, eski/yeni, açıklama).
 */
export function ElleDuzeltmeModali({ s, satir, maksPuan, kapat, kaydet, yukleniyor, hata }: Props) {
  const gecmis = useDuzeltmeGecmisi(s, satir?.ogrenciNo ?? null)
  const [ham, setHam] = useState('')
  const [son, setSon] = useState('')
  const [aciklama, setAciklama] = useState('')
  const [yerelHata, setYerelHata] = useState<string | null>(null)
  const ogrenciNo = satir?.ogrenciNo
  const hamPuan = satir?.hamPuan
  const duzeltilmisPuan = satir?.duzeltilmisPuan

  // Kaydedince (ya da ham puan değişip düzeltilmiş puan yeniden hesaplanınca) kutular sunucudaki değeri gösterir.
  useEffect(() => {
    setHam(puanMetni(hamPuan))
    setSon(puanMetni(duzeltilmisPuan))
  }, [ogrenciNo, hamPuan, duzeltilmisPuan])

  useEffect(() => {
    setAciklama('')
    setYerelHata(null)
  }, [ogrenciNo])

  if (!satir) return null
  const optikYok = satir.durum !== 'Girdi'

  const gonder = (alan: PuanAlani, metin: string) => {
    const puan = Number(metin.trim().replace(',', '.'))
    if (metin.trim() === '' || !Number.isInteger(puan) || puan < 0 || puan > maksPuan) {
      setYerelHata(`Puan 0 ile ${sayiYaz(maksPuan)} arasında bir tam sayı olmalıdır.`)
      return
    }
    if (optikYok && !aciklama.trim()) {
      setYerelHata('Sınava girmedi görünen öğrenciye puan girerken açıklama zorunludur (örn. "Optik kağıdı okunamadı").')
      return
    }
    setYerelHata(null)
    kaydet(alan, puan, aciklama.trim() || null)
  }

  const alanSatiri = (alan: PuanAlani, metin: string, setMetin: (m: string) => void, elle: boolean, hesaplanan: number, aciklamaMetni: string) => (
    <div className="rounded-md border border-gray-200 p-3">
      <div className="flex flex-wrap items-end gap-2">
        <label className="text-sm">
          <span className="mb-1 block font-medium text-gray-700">{alanAdi[alan]}</span>
          <input
            value={metin}
            onChange={(e) => setMetin(e.target.value)}
            inputMode="numeric"
            className="w-24 rounded-md border border-gray-300 px-2 py-1.5 text-right text-sm"
          />
        </label>
        <Button boyut="kucuk" yukleniyor={yukleniyor} onClick={() => gonder(alan, metin)}>
          Kaydet
        </Button>
        {elle && (
          <Button varyant="ikincil" boyut="kucuk" disabled={yukleniyor} onClick={() => kaydet(alan, null, aciklama.trim() || null)}>
            Düzeltmeyi Kaldır
          </Button>
        )}
      </div>
      <p className="mt-1 text-xs text-gray-500">
        Hesaplanan: {hesaplananMetni(hesaplanan)}
        {elle && ' · şu an elle girilmiş değer kullanılıyor'}. {aciklamaMetni}
      </p>
    </div>
  )

  return (
    <Modal
      acik
      kapat={kapat}
      baslik={`${optikYok ? 'Puan Gir' : 'Puanı Düzelt'}: ${satir.ogrenciNo} ${satir.adSoyad}`}
      altlik={
        <Button varyant="ikincil" onClick={kapat}>
          Kapat
        </Button>
      }
    >
      <div className="space-y-3 text-sm">
        {(hata || yerelHata) && <Uyari tur="hata">{yerelHata ?? hata}</Uyari>}
        {optikYok && (
          <Uyari tur={satir.elleGirdi ? 'bilgi' : 'uyari'}>
            {satir.elleGirdi
              ? 'Bu öğrencinin optik kaydı yok; elle girilen puanla sınava girmiş sayılıyor. Puanı kaldırırsanız yeniden "Girmedi" olur.'
              : 'Bu öğrencinin optik kaydı yok ("Girmedi"). Optik kağıdı okunamadı ya da kaybolduysa puanını girin: öğrenci sınava girmiş sayılır ve istatistiklere katılır. Açıklama zorunludur.'}
          </Uyari>
        )}
        {alanSatiri('HamPuan', ham, setHam, satir.hamElle, satir.hesaplananHam, 'Ek not kalemleri bu puana uygulanır.')}
        {alanSatiri(
          'DuzeltilmisPuan',
          son,
          setSon,
          satir.duzeltilmisElle,
          satir.hesaplananDuzeltilmis,
          'Elle girilirse kalemler yok sayılır, bu puan kullanılır.',
        )}
        <label className="block">
          <span className="mb-1 block font-medium text-gray-700">Açıklama {optikYok ? '(zorunlu)' : '(isteğe bağlı)'}</span>
          <textarea
            value={aciklama}
            onChange={(e) => setAciklama(e.target.value)}
            maxLength={500}
            rows={2}
            placeholder={optikYok ? 'Örn. optik kağıdı okunamadı' : 'Örn. itiraz: 7. sorunun cevabı düzeltildi'}
            className="block w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm"
          />
        </label>
        <div>
          <h3 className="mb-1 font-medium text-gray-700">Değişiklik Geçmişi</h3>
          {gecmis.isPending ? (
            <Spinner boyut="kucuk" />
          ) : gecmis.isError ? (
            <Uyari tur="hata">{gecmis.error.message}</Uyari>
          ) : gecmis.data.length === 0 ? (
            <p className="text-xs text-gray-500">Bu öğrencinin puanı elle değiştirilmedi.</p>
          ) : (
            <ul className="max-h-40 space-y-1 overflow-auto text-xs">
              {gecmis.data.map((g) => (
                <li key={g.sira} className="rounded bg-gray-50 px-2 py-1">
                  <span className="font-medium">{alanAdi[g.alan]}</span>: {g.eskiPuan === null ? 'puan yok' : sayiYaz(g.eskiPuan)} →{' '}
                  {g.yeniPuan === null ? 'düzeltme kaldırıldı' : sayiYaz(g.yeniPuan)}
                  <span className="text-gray-500">
                    {' '}
                    · {g.kullanici} · {new Date(g.tarih).toLocaleString('tr-TR')}
                  </span>
                  {g.girmeyeneGirildi && g.yeniPuan !== null && (
                    <span className="ml-1 rounded bg-blue-100 px-1 text-[10px] text-blue-800">optik kaydı yokken girildi</span>
                  )}
                  {g.aciklama && <p className="text-gray-600">“{g.aciklama}”</p>}
                </li>
              ))}
            </ul>
          )}
        </div>
      </div>
    </Modal>
  )
}
