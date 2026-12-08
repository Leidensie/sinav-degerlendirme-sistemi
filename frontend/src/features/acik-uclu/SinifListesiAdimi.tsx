import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { useDosyalar, useDosyalariSifirla, useSinifListesiSil, useSinifListesiYukle } from '@/features/coktan-secmeli/api'
import { DosyaSecici } from '@/features/coktan-secmeli/DosyaSecici'
import { boyutBicimi, DOSYA_EN_BUYUK } from '@/features/coktan-secmeli/dosyaYardimcilari'
import { MesajListesi } from '@/features/sinav-sihirbazi/MesajListesi'
import { SihirbazAltligi } from '@/features/sinav-sihirbazi/SihirbazAltligi'
import type { SinavRef } from './api'

type Props = { s: SinavRef; ileri: () => void }

type Onay = { baslik: string; metin: string; onayMetni: string; islem: () => void }

/**
 * Açık uçlu adım 1 (GEREKSINIMLER §8): hocanın sınıf listesi (1–2 şube). Listede puan sütunları (SINAVNOTU, S1..Sn) doluysa puanlar
 * 3. adıma otomatik alınır; boşsa (OBİS'ten gelen orijinal liste gibi) puanlar 3. adımda yüklenir.
 */
export function SinifListesiAdimi({ s, ileri }: Props) {
  const dosyalar = useDosyalar(s)
  const listeYukle = useSinifListesiYukle(s)
  const listeSil = useSinifListesiSil(s)
  const sifirla = useDosyalariSifirla(s)
  const toast = useToast()
  const [hata, setHata] = useState<string | null>(null)
  const [onay, setOnay] = useState<Onay | null>(null)

  if (dosyalar.isPending) return <SayfaYukleniyor metin="Dosyalar yükleniyor..." />
  if (dosyalar.isError) return <Uyari tur="hata">{dosyalar.error.message}</Uyari>
  const d = dosyalar.data
  const sonrakiAdimlarVar = d.sinav.tamamlananAdim >= 3
  const etki = 'Sınıf listesi değişirse not yükleme adımının onayı düşer; girilmiş puanlar öğrenci numarasına göre korunur.'

  const onayliYap = (islem: () => void, onayMetni = 'Devam Et') => {
    if (!sonrakiAdimlarVar) return islem()
    setOnay({ baslik: 'Sonraki adımlar etkilenecek', metin: etki, onayMetni, islem })
  }

  const yukle = (dosya: File) => {
    setHata(null)
    if (dosya.size > DOSYA_EN_BUYUK) {
      setHata(`Dosya en fazla ${DOSYA_EN_BUYUK / 1024 / 1024} MB olabilir.`)
      return
    }
    onayliYap(() =>
      listeYukle.mutate(dosya, {
        onSuccess: () => toast('Sınıf listesi yüklendi'),
        onError: (e) => setHata(`${dosya.name}: ${e.message}`),
      }),
    )
  }

  const listeDolu = d.sinifListeleri.length >= d.sinifListesiEnFazla

  return (
    <div className="space-y-4">
      <Uyari tur="uyari">
        Lütfen OBİS sisteminden temin ettiğiniz orijinal sınıf listesi dosyasını yükleyin. Dosyada öğrenci bilgileri eksiksiz bulunmalıdır.
      </Uyari>
      {hata && <Uyari tur="hata">{hata}</Uyari>}

      <Card className="space-y-3">
        <div className="flex items-baseline justify-between">
          <h2 className="font-semibold">Sınıf Listesi (.xlsx)</h2>
          <span className="text-sm text-gray-500">
            {d.sinifListeleri.length}/{d.sinifListesiEnFazla}
          </span>
        </div>
        {d.sinifListeleri.map((l) => (
          <div key={l.sira} className="space-y-2 rounded-md border border-gray-200 p-3">
            <div className="flex items-start gap-2">
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-medium">
                  {l.sira}. liste · {l.dosyaAdi}
                </p>
                <p className="text-xs text-gray-500">
                  {l.ogrenciSayisi} öğrenci · {boyutBicimi(l.boyut)}
                </p>
              </div>
              <Button
                varyant="hayalet"
                boyut="kucuk"
                className="text-red-600"
                yukleniyor={listeSil.isPending && listeSil.variables === l.sira}
                onClick={() => onayliYap(() => listeSil.mutate(l.sira), 'Kaldır')}
              >
                Kaldır
              </Button>
            </div>
            <MesajListesi mesajlar={l.hatalar} tur="hata" />
            <MesajListesi mesajlar={l.uyarilar} tur="uyari" />
          </div>
        ))}
        <DosyaSecici
          kabul=".xlsx,.xls"
          etiket={d.sinifListeleri.length === 0 ? 'Sınıf Listesi Seç' : 'İkinci Şubenin Listesini Ekle'}
          aciklama={
            listeDolu
              ? 'En fazla 2 liste yüklenebilir; yenisi için birini kaldırın.'
              : 'OBİS sınıf listesi (.xlsx ya da eski .xls). Puanlar listedeyse otomatik alınır.'
          }
          pasif={listeDolu}
          yukleniyor={listeYukle.isPending}
          sec={yukle}
        />
        {d.sinifListeleri.length === 2 && <p className="text-sm text-gray-600">Birleşik listede {d.ogrenciSayisi} öğrenci var.</p>}
        <MesajListesi mesajlar={d.birlesimHatalari} tur="hata" />
        <MesajListesi mesajlar={d.birlesimUyarilari} tur="uyari" />
        <ListeBicimiYardimi />
      </Card>

      <SihirbazAltligi
        sifirla={
          d.sinifListeleri.length > 0
            ? () =>
                setOnay({
                  baslik: 'Listeleri Sıfırla',
                  metin: 'Yüklenen sınıf listeleri kaldırılacak. Girilmiş puanlar öğrenci numarasına göre saklanır.',
                  onayMetni: 'Sıfırla',
                  islem: () => sifirla.mutate(),
                })
            : undefined
        }
        ileri={{ tikla: ileri, pasif: !d.tamam, pasifNedeni: 'En az bir sınıf listesi yüklenmeli.' }}
      />

      <OnayModali
        acik={onay !== null}
        baslik={onay?.baslik ?? ''}
        onayMetni={onay?.onayMetni ?? ''}
        kapat={() => setOnay(null)}
        onayla={() => {
          onay?.islem()
          setOnay(null)
        }}
      >
        <p>{onay?.metin}</p>
      </OnayModali>
    </div>
  )
}

function ListeBicimiYardimi() {
  return (
    <details className="rounded-md bg-gray-50 px-3 py-2 text-sm">
      <summary className="cursor-pointer font-medium text-gray-700">Liste ve puan sütunları nasıl olmalı?</summary>
      <ul className="mt-2 list-disc space-y-1 pl-5 text-gray-600">
        <li>
          Başlık satırında <code>OGRENCINO</code>, <code>ADSOYAD</code> ve puan için <code>SINAVNOTU</code> (ya da PUAN, NOT) sütunları. Soru bazlı puan
          varsa <code>S1</code>, <code>S2</code> … <code>Sn</code> sütunları da okunur.
        </li>
        <li>Soru puanları varsa ham puan onların toplamıdır; SINAVNOTU toplamla uyuşmazsa uyarı verilir.</li>
        <li>
          Puan hücresi boşsa ya da <em>G</em>, <em>GR</em>, <em>GİRMEDİ</em>, <em>-</em> yazıyorsa öğrenci sınava girmemiş sayılır; <em>0</em> yazıyorsa girmiş
          ve 0 almıştır.
        </li>
        <li>Puan sütunu boşsa sorun değil: puanları 3. adımda doldurulacak şablonla, ayrı bir dosyayla ya da tabloya elle girebilirsiniz.</li>
      </ul>
    </details>
  )
}
