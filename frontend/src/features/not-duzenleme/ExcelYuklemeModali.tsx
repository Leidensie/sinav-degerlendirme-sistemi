import { useEffect, useState } from 'react'
import { Button } from '@/components/ui/Button'
import { FormAlani } from '@/components/ui/FormAlani'
import { Modal } from '@/components/ui/Modal'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { DosyaSecici } from '@/features/coktan-secmeli/DosyaSecici'
import { MesajListesi } from '@/features/sinav-sihirbazi/MesajListesi'
import { ekNotSablonuIndir, useEkNotYukle, type SinavRef } from './api'
import {
  agirlikToplamiHatasi,
  kalemBasligi,
  kalemTuruAdi,
  SINAV_PUANI_KATILMAZ_UYARISI,
  sinavPuaniKatilmazMi,
  yeniAgirlikToplami,
} from './notYardimcilari'
import { kalemSemasi } from './semalar'
import type { EkNotKalemi, EkNotTuru, EkNotYuklemeSonucu, YuklemeHedefi } from './types'

type Props = { s: SinavRef; acik: boolean; kapat: () => void; kalemler: EkNotKalemi[] }

/**
 * Excel'den ek not yükleme (GEREKSINIMLER §7.4): hoca değerlerin yazılacağı kalemi seçer (mevcut ya da yeni), dosya
 * OGRENCINO / ADSOYAD / SINAVNOTU sütunlarıyla numaraya göre eşleşir; eşleşmeyen ve hatalı satırlar raporlanır.
 */
export function ExcelYuklemeModali({ s, acik, kapat, kalemler }: Props) {
  const yukle = useEkNotYukle(s)
  const toast = useToast()
  const [hedefTuru, setHedefTuru] = useState<'mevcut' | 'yeni'>('yeni')
  const [kalemId, setKalemId] = useState('')
  const [ad, setAd] = useState('')
  const [tur, setTur] = useState<EkNotTuru>('AgirlikliNot')
  const [agirlik, setAgirlik] = useState('')
  const [dosya, setDosya] = useState<File | null>(null)
  const [sutunlar, setSutunlar] = useState<EkNotYuklemeSonucu['sutunlar'] | null>(null)
  const [degerSutunu, setDegerSutunu] = useState('')
  const [sonuc, setSonuc] = useState<EkNotYuklemeSonucu | null>(null)
  const [onayBekliyor, setOnayBekliyor] = useState(false)
  const [formHatasi, setFormHatasi] = useState<string | null>(null)
  const { reset: hatayiTemizle } = yukle

  useEffect(() => {
    if (!acik) return
    setHedefTuru(kalemler.length > 0 ? 'mevcut' : 'yeni')
    setKalemId(kalemler[0]?.id ?? '')
    setAd('')
    setTur('AgirlikliNot')
    setAgirlik('')
    setDosya(null)
    setSutunlar(null)
    setDegerSutunu('')
    setSonuc(null)
    setOnayBekliyor(false)
    setFormHatasi(null)
    hatayiTemizle()
    // Pencere her açılışta temiz başlar; kalemler yükleme sonrası değişince sıfırlanmaz.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [acik])

  const hedef = (): YuklemeHedefi | string => {
    if (hedefTuru === 'mevcut') return kalemId ? { tur: 'mevcut', kalemId } : 'Değerlerin yazılacağı kalemi seçin.'
    const k = kalemSemasi.safeParse({ ad, tur, agirlik })
    if (!k.success) return k.error.issues[0].message
    const toplamHatasi = agirlikToplamiHatasi(yeniAgirlikToplami(kalemler, null, k.data.tur, k.data.agirlik))
    if (toplamHatasi) return toplamHatasi
    return { tur: 'yeni', ad: k.data.ad, kalemTuru: k.data.tur, agirlik: k.data.agirlik }
  }

  const gonder = (onaylandi = false) => {
    const h = hedef()
    if (typeof h === 'string') {
      setFormHatasi(h)
      return
    }
    if (!dosya) {
      setFormHatasi('Excel dosyasını seçin.')
      return
    }
    setFormHatasi(null)
    if (!onaylandi && h.tur === 'yeni' && sinavPuaniKatilmazMi(yeniAgirlikToplami(kalemler, null, h.kalemTuru, h.agirlik))) {
      setOnayBekliyor(true)
      return
    }
    setOnayBekliyor(false)
    yukle.mutate(
      { dosya, hedef: h, degerSutunu: degerSutunu ? Number(degerSutunu) : null },
      {
        onSuccess: (r) => {
          if (r.sutunSecimiGerekli) {
            setSutunlar(r.sutunlar)
            setDegerSutunu(String(r.sutunlar[r.sutunlar.length - 1]?.no ?? ''))
            return
          }
          setSonuc(r)
          toast(`${r.kalemAdi} notları başarıyla yüklendi`)
        },
      },
    )
  }

  const secilenKalem = kalemler.find((k) => k.id === kalemId)

  return (
    <Modal
      acik={acik}
      kapat={kapat}
      baslik="Excel'den Not Yükle"
      altlik={
        sonuc ? (
          <Button onClick={kapat}>Kapat</Button>
        ) : onayBekliyor ? (
          <>
            <Button varyant="ikincil" onClick={() => setOnayBekliyor(false)}>
              Vazgeç
            </Button>
            <Button varyant="tehlike" yukleniyor={yukle.isPending} onClick={() => gonder(true)}>
              Evet, yükle
            </Button>
          </>
        ) : (
          <>
            <Button varyant="ikincil" onClick={kapat}>
              Vazgeç
            </Button>
            <Button yukleniyor={yukle.isPending} disabled={!dosya} onClick={() => gonder()}>
              {sutunlar ? 'Bu Sütunla Yükle' : 'Yükle'}
            </Button>
          </>
        )
      }
    >
      {sonuc ? (
        <YuklemeSonucu sonuc={sonuc} />
      ) : (
        <div className="space-y-4 text-sm">
          {(formHatasi || yukle.isError) && <Uyari tur="hata">{formHatasi ?? yukle.error?.message}</Uyari>}
          {onayBekliyor && (
            <Uyari tur="uyari">
              <p className="font-medium">{SINAV_PUANI_KATILMAZ_UYARISI}</p>
              <p className="mt-1">Yeni kalemle ağırlıklı kalemlerin toplamı %100 olacak.</p>
            </Uyari>
          )}

          <fieldset className="space-y-2">
            <legend className="mb-1 font-medium text-gray-700">Değerler hangi kaleme yazılsın?</legend>
            <label className="flex items-center gap-2">
              <input type="radio" checked={hedefTuru === 'mevcut'} disabled={kalemler.length === 0} onChange={() => setHedefTuru('mevcut')} />
              Mevcut bir kalem {kalemler.length === 0 && <span className="text-xs text-gray-400">(henüz kalem yok)</span>}
            </label>
            {hedefTuru === 'mevcut' && (
              <SecimAlani
                etiket="Kalem"
                value={kalemId}
                onChange={(e) => setKalemId(e.target.value)}
                secenekler={kalemler.map((k) => ({ deger: k.id, etiket: kalemBasligi(k) }))}
                className="pl-6"
              />
            )}
            {hedefTuru === 'mevcut' && secilenKalem && secilenKalem.degerSayisi > 0 && (
              <p className="pl-6 text-xs text-gray-500">
                Dosyadaki öğrencilerin bu kalemdeki değeri dosyadakiyle değişir; dosyada olmayanlar ({secilenKalem.degerSayisi} değerden) korunur.
              </p>
            )}
            <label className="flex items-center gap-2">
              <input type="radio" checked={hedefTuru === 'yeni'} onChange={() => setHedefTuru('yeni')} />
              Yeni kalem
            </label>
            {hedefTuru === 'yeni' && (
              <div className="grid gap-3 pl-6 sm:grid-cols-3">
                <FormAlani etiket="Kalem Adı" value={ad} placeholder="Proje" onChange={(e) => setAd(e.target.value)} />
                <SecimAlani
                  etiket="Tür"
                  value={tur}
                  onChange={(e) => setTur(e.target.value as EkNotTuru)}
                  secenekler={(['AgirlikliNot', 'EkPuan'] as const).map((t) => ({ deger: t, etiket: kalemTuruAdi[t] }))}
                />
                {tur === 'AgirlikliNot' && (
                  <FormAlani etiket="Ağırlık (%)" value={agirlik} inputMode="decimal" placeholder="30" onChange={(e) => setAgirlik(e.target.value)} />
                )}
              </div>
            )}
          </fieldset>

          <div className="rounded-md bg-gray-50 p-3 text-xs text-gray-600">
            <p className="mb-2 font-medium text-gray-700">Dosya biçimi</p>
            <table className="mb-2 border border-gray-300 bg-white font-mono">
              <thead>
                <tr className="bg-vurgu-100">
                  <th className="border border-gray-300 px-2 py-0.5">OGRENCINO</th>
                  <th className="border border-gray-300 px-2 py-0.5">ADSOYAD</th>
                  <th className="border border-gray-300 px-2 py-0.5">SINAVNOTU</th>
                </tr>
              </thead>
              <tbody>
                <tr>
                  <td className="border border-gray-300 px-2 py-0.5">233301014</td>
                  <td className="border border-gray-300 px-2 py-0.5">ALİ YILMAZ</td>
                  <td className="border border-gray-300 px-2 py-0.5 text-right">85</td>
                </tr>
                <tr>
                  <td className="border border-gray-300 px-2 py-0.5">233301015</td>
                  <td className="border border-gray-300 px-2 py-0.5">AYŞE KAYA</td>
                  <td className="border border-gray-300 px-2 py-0.5 text-right">72,5</td>
                </tr>
              </tbody>
            </table>
            <ul className="list-disc space-y-0.5 pl-4">
              <li>Öğrenciler numaraya göre eşleşir; listede olmayan numaralar raporlanır, yazılmaz.</li>
              <li>Ağırlıklı notta değer 0–100, ek puanda −Maks ile +Maks arasında olmalıdır (negatif = ceza).</li>
              <li>Değeri boş satırlar atlanır; mevcut değer silinmez.</li>
              <li>Değer sütunu "SINAVNOTU", "NOT" ya da "PUAN" başlığından bulunur; bulunamazsa sütunu siz seçersiniz.</li>
            </ul>
            <button type="button" className="mt-2 font-medium text-gray-800 underline" onClick={() => void ekNotSablonuIndir(s)}>
              Öğrenci listesiyle dolu şablonu indir
            </button>
          </div>

          <DosyaSecici
            kabul=".xlsx,.xls"
            etiket={dosya ? 'Başka Dosya Seç' : 'Excel Dosyası Seç'}
            aciklama={dosya ? `Seçilen: ${dosya.name}` : '.xlsx ya da .xls, en fazla 5 MB'}
            sec={(d) => {
              setDosya(d)
              setSutunlar(null)
              setDegerSutunu('')
            }}
          />

          {sutunlar && (
            <div className="space-y-2">
              <Uyari tur="uyari">Dosyada değer sütunu bulunamadı. Notların bulunduğu sütunu seçin.</Uyari>
              <SecimAlani
                etiket="Değer sütunu"
                value={degerSutunu}
                onChange={(e) => setDegerSutunu(e.target.value)}
                secenekler={sutunlar.map((c) => ({ deger: String(c.no), etiket: `${c.no}. sütun: ${c.baslik}` }))}
              />
            </div>
          )}
        </div>
      )}
    </Modal>
  )
}

function YuklemeSonucu({ sonuc }: { sonuc: EkNotYuklemeSonucu }) {
  return (
    <div className="space-y-3 text-sm">
      <Uyari tur="basari">
        <strong>{sonuc.kalemAdi}</strong> kalemine {sonuc.yazilan} öğrencinin değeri yazıldı.
        {sonuc.girmeyen > 0 && ` Bunlardan ${sonuc.girmeyen} öğrenci sınava girmedi: değerleri saklandı ama nota uygulanmaz.`}
      </Uyari>
      {sonuc.listedeOlmayanlar.length > 0 && (
        <Uyari tur="uyari">
          <p className="font-medium">Sınavın listesinde olmayan {sonuc.listedeOlmayanlar.length} satır yazılmadı:</p>
          <ul className="mt-1 max-h-32 space-y-0.5 overflow-auto">
            {sonuc.listedeOlmayanlar.map((r) => (
              <li key={r.satirNo}>
                <span className="font-mono text-xs">Satır {r.satirNo}:</span> {r.ogrenciNo} {r.adSoyad}
              </li>
            ))}
          </ul>
        </Uyari>
      )}
      {sonuc.bosDeger > 0 && <Uyari tur="bilgi">Değeri boş {sonuc.bosDeger} satır atlandı.</Uyari>}
      <MesajListesi mesajlar={sonuc.hatalar} tur="hata" />
      <MesajListesi mesajlar={sonuc.uyarilar} tur="uyari" />
    </div>
  )
}
