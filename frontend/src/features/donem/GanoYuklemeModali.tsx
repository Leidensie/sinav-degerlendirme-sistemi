import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { DosyaSecici } from '@/features/coktan-secmeli/DosyaSecici'
import { MesajListesi } from '@/features/sinav-sihirbazi/MesajListesi'
import { useGanoYukle } from './api'
import type { GanoYuklemeSonucu } from './types'

/**
 * "GANO Yükle" (GEREKSINIMLER §10): OGRENCINO + GANO sütunlu Excel. GANO bu sistemde bulunmaz; DC alanlar varsayılan olarak
 * "Şartlı" görünür, GANO girilince eşiğe göre Geçti ya da Kaldı olur.
 */
export function GanoYuklemeModali({ acik, kapat, dersId, ganoEsigi }: { acik: boolean; kapat: () => void; dersId: string; ganoEsigi: number }) {
  const yukle = useGanoYukle(dersId)
  const toast = useToast()
  const [dosya, setDosya] = useState<File | null>(null)
  const [sutunlar, setSutunlar] = useState<GanoYuklemeSonucu['sutunlar'] | null>(null)
  const [degerSutunu, setDegerSutunu] = useState('')
  const [sonuc, setSonuc] = useState<GanoYuklemeSonucu | null>(null)

  const kapatVeSifirla = () => {
    setDosya(null)
    setSutunlar(null)
    setDegerSutunu('')
    setSonuc(null)
    yukle.reset()
    kapat()
  }

  const gonder = () => {
    if (!dosya) return
    yukle.mutate(
      { dosya, degerSutunu: degerSutunu ? Number(degerSutunu) : null },
      {
        onSuccess: (r) => {
          if (r.sutunSecimiGerekli) {
            setSutunlar(r.sutunlar)
            setDegerSutunu(String(r.sutunlar[r.sutunlar.length - 1]?.no ?? ''))
            return
          }
          setSonuc(r)
          toast('GANO bilgileri yüklendi')
        },
      },
    )
  }

  return (
    <Modal
      acik={acik}
      kapat={kapatVeSifirla}
      baslik="GANO Yükle"
      altlik={
        sonuc ? (
          <Button onClick={kapatVeSifirla}>Kapat</Button>
        ) : (
          <>
            <Button varyant="ikincil" onClick={kapatVeSifirla}>
              Vazgeç
            </Button>
            <Button yukleniyor={yukle.isPending} disabled={!dosya} onClick={gonder}>
              {sutunlar ? 'Bu Sütunla Yükle' : 'Yükle'}
            </Button>
          </>
        )
      }
    >
      {sonuc ? (
        <div className="space-y-3 text-sm">
          <Uyari tur="basari">{sonuc.yazilan} öğrencinin GANO'su yazıldı.</Uyari>
          {sonuc.listedeOlmayanlar.length > 0 && (
            <Uyari tur="uyari">
              <p className="font-medium">Dönem listesinde olmayan {sonuc.listedeOlmayanlar.length} satır alınmadı:</p>
              <ul className="mt-1 max-h-32 space-y-0.5 overflow-auto">
                {sonuc.listedeOlmayanlar.map((r) => (
                  <li key={r.satirNo}>
                    <span className="font-mono text-xs">Satır {r.satirNo}:</span> {r.ogrenciNo} {r.adSoyad}
                  </li>
                ))}
              </ul>
            </Uyari>
          )}
          {sonuc.bosDeger > 0 && <Uyari>GANO'su boş {sonuc.bosDeger} satır atlandı (mevcut değer silinmedi).</Uyari>}
          <MesajListesi mesajlar={sonuc.hatalar} tur="hata" />
          <MesajListesi mesajlar={sonuc.uyarilar} tur="uyari" />
        </div>
      ) : (
        <div className="space-y-4 text-sm">
          {yukle.isError && <Uyari tur="hata">{yukle.error.message}</Uyari>}
          <div className="rounded-md bg-gray-50 p-3 text-xs text-gray-600">
            <p className="mb-2 font-medium text-gray-700">Dosya biçimi</p>
            <table className="mb-2 border-collapse">
              <thead>
                <tr>
                  <th className="border border-gray-300 bg-white px-2 py-0.5 text-left">OGRENCINO</th>
                  <th className="border border-gray-300 bg-white px-2 py-0.5 text-left">GANO</th>
                </tr>
              </thead>
              <tbody>
                <tr>
                  <td className="border border-gray-300 px-2 py-0.5">233301014</td>
                  <td className="border border-gray-300 px-2 py-0.5 text-right">2,60</td>
                </tr>
                <tr>
                  <td className="border border-gray-300 px-2 py-0.5">233301015</td>
                  <td className="border border-gray-300 px-2 py-0.5 text-right">2,41</td>
                </tr>
              </tbody>
            </table>
            <ul className="list-disc space-y-0.5 pl-4">
              <li>Öğrenciler numaraya göre eşleşir; dönem listesinde olmayan numaralar raporlanır, alınmaz.</li>
              <li>GANO 0–4 arasında olmalıdır. Boş satırlar atlanır.</li>
              <li>
                Şartlı harf alan öğrenci GANO {ganoEsigi.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} ve üzerindeyse Geçti, altındaysa Kaldı olur.
                Diğer öğrencilerin durumu GANO'dan etkilenmez.
              </li>
            </ul>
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
              <Uyari tur="uyari">Dosyada GANO sütunu bulunamadı. GANO'ların bulunduğu sütunu seçin.</Uyari>
              <SecimAlani
                etiket="GANO sütunu"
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
