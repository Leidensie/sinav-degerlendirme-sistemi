import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import type { SinavTuru } from '@/features/dersler/types'
import { MesajListesi } from '@/features/sinav-sihirbazi/MesajListesi'
import { SihirbazAltligi } from '@/features/sinav-sihirbazi/SihirbazAltligi'
import { useDosyalar, useDosyalariSifirla, useOptikSil, useOptikYukle, useSinifListesiSil, useSinifListesiYukle } from './api'
import { DosyaSecici } from './DosyaSecici'
import { boyutBicimi, DOSYA_EN_BUYUK } from './dosyaYardimcilari'
import type { Dosyalar, OptikFormatAyari } from './types'

type Props = { s: { dersId: string; tur: SinavTuru }; ileri: () => void }

type Onay = { baslik: string; metin: string; onayMetni: string; islem: () => void }

/** Adım 1 (GEREKSINIMLER §7.1): optik .txt (tek) ve sınıf listesi (1–2). İkisi de yüklenmeden İleri pasiftir. */
export function DosyaYuklemeAdimi({ s, ileri }: Props) {
  const dosyalar = useDosyalar(s)
  const optikYukle = useOptikYukle(s)
  const listeYukle = useSinifListesiYukle(s)
  const optikSil = useOptikSil(s)
  const listeSil = useSinifListesiSil(s)
  const sifirla = useDosyalariSifirla(s)
  const toast = useToast()
  const [hata, setHata] = useState<string | null>(null)
  const [onay, setOnay] = useState<Onay | null>(null)

  if (dosyalar.isPending) return <SayfaYukleniyor metin="Dosyalar yükleniyor..." />
  if (dosyalar.isError) return <Uyari tur="hata">{dosyalar.error.message}</Uyari>
  const d = dosyalar.data
  const sonrakiAdimlarVar = d.sinav.tamamlananAdim >= 2

  /** Sonraki adımlar tamamlandıysa önce sorulur: optik değişirse anahtarın optik satırları ve eşleştirme, liste değişirse eşleştirme sıfırlanır. */
  const onayliYap = (etkiler: string, islem: () => void, onayMetni = 'Devam Et') => {
    if (!sonrakiAdimlarVar) return islem()
    setOnay({ baslik: 'Sonraki adımlar etkilenecek', metin: etkiler, onayMetni, islem })
  }

  const yukle = (mutasyon: typeof optikYukle, dosya: File, etkiler: string) => {
    setHata(null)
    if (dosya.size > DOSYA_EN_BUYUK) {
      setHata(`Dosya en fazla ${DOSYA_EN_BUYUK / 1024 / 1024} MB olabilir.`)
      return
    }
    onayliYap(etkiler, () =>
      mutasyon.mutate(dosya, {
        onSuccess: () => toast('Dosya yüklendi'),
        onError: (e) => setHata(`${dosya.name}: ${e.message}`),
      }),
    )
  }

  const optikEtkisi = 'Optik dosyası değişirse cevap anahtarında "Optikten seç" ile seçilen satırlar ve eşleştirme sıfırlanır (anahtarın kendisi korunur).'
  const listeEtkisi = 'Sınıf listesi değişirse eşleştirme baştan yapılır.'
  const listeDolu = d.sinifListeleri.length >= d.sinifListesiEnFazla

  return (
    <div className="space-y-4">
      <Uyari tur="uyari">
        Sistem yöneticisi tarafından girilmiş güncel optik format kullanılmaktadır.
        <OptikFormatDetayi format={d.guncelOptikFormat} />
      </Uyari>
      {hata && <Uyari tur="hata">{hata}</Uyari>}

      <div className="grid gap-4 lg:grid-cols-2">
        <Card className="space-y-3">
          <h2 className="font-semibold">Optik Dosyası (.txt)</h2>
          {d.optik ? (
            <OptikOzeti d={d} kaldir={() => onayliYap(optikEtkisi, () => optikSil.mutate(), 'Kaldır')} kaldiriliyor={optikSil.isPending} />
          ) : null}
          <DosyaSecici
            kabul=".txt,text/plain"
            etiket={d.optik ? 'Başka Optik Dosyası Yükle' : 'Optik Dosyası Seç'}
            aciklama="Optik okuyucunun ürettiği .txt dosyası (tek dosya). Sürükleyip bırakabilirsiniz."
            yukleniyor={optikYukle.isPending}
            sec={(f) => yukle(optikYukle, f, optikEtkisi)}
          />
        </Card>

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
                  onClick={() => onayliYap(listeEtkisi, () => listeSil.mutate(l.sira), 'Kaldır')}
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
            aciklama={listeDolu ? 'En fazla 2 liste yüklenebilir; yenisi için birini kaldırın.' : 'OBİS sınıf listesi (.xlsx ya da eski .xls). İki şube varsa ikinci listeyi de ekleyin.'}
            pasif={listeDolu}
            yukleniyor={listeYukle.isPending}
            sec={(f) => yukle(listeYukle, f, listeEtkisi)}
          />
          {d.sinifListeleri.length === 2 && <p className="text-sm text-gray-600">Birleşik listede {d.ogrenciSayisi} öğrenci var.</p>}
          <MesajListesi mesajlar={d.birlesimHatalari} tur="hata" />
          <MesajListesi mesajlar={d.birlesimUyarilari} tur="uyari" />
          <SinifListesiYardimi />
        </Card>
      </div>

      <SihirbazAltligi
        sifirla={d.optik || d.sinifListeleri.length > 0 ? () => setOnay({
          baslik: 'Dosyaları Sıfırla',
          metin: 'Yüklenen tüm dosyalar kaldırılacak; eşleştirme de sıfırlanır.',
          onayMetni: 'Sıfırla',
          islem: () => sifirla.mutate(),
        }) : undefined}
        ileri={{ tikla: ileri, pasif: !d.tamam, pasifNedeni: 'Optik dosyası ve en az bir sınıf listesi yüklenmeli.' }}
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
        {d.sinav.tamamlananAdim >= 3 && (
          <p className="text-gray-600">Not düzenlemede girdiğiniz ek notlar ve elle düzeltmeler silinmez; eşleştirmeyi yeniden kaydedince öğrenci numarasına göre yeniden uygulanır.</p>
        )}
      </OnayModali>
    </div>
  )
}

function OptikOzeti({ d, kaldir, kaldiriliyor }: { d: Dosyalar; kaldir: () => void; kaldiriliyor: boolean }) {
  const o = d.optik!
  return (
    <div className="space-y-2 rounded-md border border-gray-200 p-3">
      <div className="flex items-start gap-2">
        <div className="min-w-0 flex-1">
          <p className="truncate text-sm font-medium">{o.dosyaAdi}</p>
          <p className="text-xs text-gray-500">
            {o.kayitSayisi - o.anahtarSatiriSayisi} öğrenci
            {o.anahtarSatiriSayisi > 0 && ` + ${o.anahtarSatiriSayisi} cevap anahtarı satırı`} · {o.soruSayisi} soruluk cevap alanı ·{' '}
            {o.kodlama} · {boyutBicimi(o.boyut)}
          </p>
        </div>
        <Button varyant="hayalet" boyut="kucuk" className="text-red-600" yukleniyor={kaldiriliyor} onClick={kaldir}>
          Kaldır
        </Button>
      </div>
      {o.bosNumaraSayisi > 0 && (
        <p className="text-xs text-gray-600">Numarası boş kayıtlar eşleştirme adımında elle eşleştirilecek.</p>
      )}
      <MesajListesi mesajlar={o.hatalar} tur="hata" />
      <MesajListesi mesajlar={o.uyarilar} tur="uyari" />
    </div>
  )
}

function OptikFormatDetayi({ format }: { format: OptikFormatAyari }) {
  const alan = (a: { baslangic: number; bitis: number }) => `${a.baslangic}–${a.bitis}`
  const satirlar: [string, string][] = [
    ['Öğrenci No', alan(format.ogrenciNo)],
    ...(format.sinavTuru ? [['Sınav Türü', alan(format.sinavTuru)] as [string, string]] : []),
    ['Ad Soyad', alan(format.adSoyad)],
    ['Kitapçık', alan(format.kitapcik)],
    ['Cevaplar', format.cevapBitis === null ? `${format.cevapBaslangic}'dan satır sonuna` : `${format.cevapBaslangic}–${format.cevapBitis}`],
  ]
  return (
    <details className="mt-1">
      <summary className="cursor-pointer text-xs font-medium underline">Alan konumlarını göster</summary>
      <p className="mt-1 text-xs text-gray-600">Karakter konumları 0 tabanlı, bitiş dahil.</p>
      <dl className="mt-1 grid grid-cols-[auto_1fr] gap-x-4 text-xs">
        {satirlar.map(([ad, deger]) => (
          <div key={ad} className="contents">
            <dt className="text-gray-600">{ad}</dt>
            <dd className="font-mono">{deger}</dd>
          </div>
        ))}
      </dl>
    </details>
  )
}

function SinifListesiYardimi() {
  return (
    <details className="rounded-md bg-gray-50 px-3 py-2 text-sm">
      <summary className="cursor-pointer font-medium text-gray-700">Sınıf Listesi Formatı Nasıl Olmalı?</summary>
      <ul className="mt-2 list-disc space-y-1 pl-5 text-gray-600">
        <li>OBİS'ten alınan sınıf listesi (.xlsx ya da eski .xls) doğrudan yüklenebilir.</li>
        <li>
          İlk 15 satır içinde bir başlık satırı olmalı: öğrenci numarası (<em>Öğrenci No</em>, <em>Numara</em>) ve ad (
          <em>Adı Soyadı</em> ya da ayrı <em>Adı</em> + <em>Soyadı</em>) sütunları.
        </li>
        <li>Numaralar metin olarak okunur; baştaki sıfırlar korunur. Boş satırlar atlanır.</li>
        <li>İki şube varsa iki listeyi ayrı ayrı yükleyin. Aynı numara iki listede farklı adla geçiyorsa o öğrenci alınmaz.</li>
      </ul>
    </details>
  )
}
