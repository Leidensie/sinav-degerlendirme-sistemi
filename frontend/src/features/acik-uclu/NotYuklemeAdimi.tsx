import { useMemo, useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Modal } from '@/components/ui/Modal'
import { OnayModali } from '@/components/ui/OnayModali'
import { SecimAlani } from '@/components/ui/SecimAlani'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { DosyaSecici } from '@/features/coktan-secmeli/DosyaSecici'
import { DOSYA_EN_BUYUK } from '@/features/coktan-secmeli/dosyaYardimcilari'
import { aramayaUyar } from '@/features/coktan-secmeli/eslestirmeYardimcilari'
import { MesajListesi } from '@/features/sinav-sihirbazi/MesajListesi'
import { SihirbazAltligi } from '@/features/sinav-sihirbazi/SihirbazAltligi'
import { boyutla, puanOku, sayi, soruToplami } from './acikUclu'
import { puanSablonuIndir, usePuanIslemi, usePuanlar, usePuanYukle, type SinavRef } from './api'
import type { NotYukleme, NotYuklemeSatiri, PuanKaynagi, PuanYuklemeSonucu } from './types'

type Props = { s: SinavRef; geri: () => void; ileri: () => void }

const kaynakAdi: Record<PuanKaynagi, string> = { SinifListesi: 'Sınıf listesi', PuanDosyasi: 'Puan dosyası', Elle: 'Elle' }

/**
 * Açık uçlu adım 3 – Not Yükleme (GEREKSINIMLER §8). Puanlar üç yoldan girilir: doldurulmuş şablon, ayrı bir puan dosyası ya da tabloda
 * elle. Soru bazlı puan (S1..Sn) varsa ham puan onların toplamıdır ve öğrenme çıktısı analizi yapılır; yalnız toplam girilirse
 * çıktı başarısı hesaplanamaz. Puanı olmayan öğrenci "Girmedi" sayılır.
 */
export function NotYuklemeAdimi({ s, geri, ileri }: Props) {
  const puanlar = usePuanlar(s)
  const islem = usePuanIslemi(s)
  const yukle = usePuanYukle(s)
  const toast = useToast()
  const [hata, setHata] = useState<string | null>(null)
  const [sonuc, setSonuc] = useState<PuanYuklemeSonucu | null>(null)
  const [bekleyenDosya, setBekleyenDosya] = useState<File | null>(null)
  const [sutun, setSutun] = useState('')
  const [duzenlenen, setDuzenlenen] = useState<NotYuklemeSatiri | null>(null)
  const [sifirlaAcik, setSifirlaAcik] = useState(false)
  const [arama, setArama] = useState('')
  const [yalnizSorunlu, setYalnizSorunlu] = useState(false)
  const [indiriliyor, setIndiriliyor] = useState(false)

  const t = puanlar.data
  const gorunen = useMemo(
    () => (t?.ogrenciler ?? []).filter((o) => aramayaUyar(o, arama) && (!yalnizSorunlu || o.hatalar.length > 0 || o.uyarilar.length > 0)),
    [t, arama, yalnizSorunlu],
  )

  if (puanlar.isPending) return <SayfaYukleniyor metin="Puanlar yükleniyor..." />
  if (puanlar.isError) return <Uyari tur="hata">{puanlar.error.message}</Uyari>
  const n = puanlar.data

  if (!n.hazir) {
    return (
      <div className="space-y-4">
        <Uyari>Puanları girmek için önce soru sayısı adımını kaydedin.</Uyari>
        <SihirbazAltligi geri={geri} />
      </div>
    )
  }

  const dosyaGonder = (dosya: File, degerSutunu?: number) => {
    setHata(null)
    if (dosya.size > DOSYA_EN_BUYUK) {
      setHata(`Dosya en fazla ${DOSYA_EN_BUYUK / 1024 / 1024} MB olabilir.`)
      return
    }
    yukle.mutate(
      { dosya, degerSutunu },
      {
        onSuccess: (r) => {
          setSonuc(r)
          if (r.sutunSecimiGerekli) {
            setBekleyenDosya(dosya)
            return
          }
          setBekleyenDosya(null)
          setSutun('')
          toast(`${r.yazilan} öğrencinin puanı alındı`)
        },
        onError: (e) => setHata(`${dosya.name}: ${e.message}`),
      },
    )
  }

  const sablonIndir = async () => {
    setIndiriliyor(true)
    try {
      await puanSablonuIndir(s)
    } catch (h) {
      toast(h instanceof Error ? h.message : 'Şablon indirilemedi.', 'hata')
    } finally {
      setIndiriliyor(false)
    }
  }

  const sorunlu = n.ogrenciler.filter((o) => o.hatalar.length > 0).length
  const engeller = n.tamamlanmaHatalari

  return (
    <div className="space-y-4">
      <Card className="space-y-4">
        <div className="grid gap-4 lg:grid-cols-3">
          <div className="space-y-2">
            <h2 className="text-sm font-semibold">1. Şablonu indirip doldurun</h2>
            <p className="text-xs text-gray-600">
              Sınıf listesindeki öğrencilerle dolu: <code>OGRENCINO</code>, <code>ADSOYAD</code>, <code>S1</code>…<code>S{n.soruSayisi}</code>,{' '}
              <code>SINAVNOTU</code>. Soru puanlarını doldurursanız öğrenme çıktısı analizi yapılır; yalnız SINAVNOTU doldurulursa yapılamaz.
            </p>
            <Button varyant="ikincil" yukleniyor={indiriliyor} onClick={() => void sablonIndir()}>
              Şablon İndir
            </Button>
          </div>
          <div className="space-y-2 lg:col-span-2">
            <h2 className="text-sm font-semibold">2. Doldurulmuş şablonu ya da ayrı bir puan dosyasını yükleyin</h2>
            <DosyaSecici
              kabul=".xlsx,.xls"
              etiket="Puan Dosyası Seç"
              aciklama="Numaraya göre eşleşir. Sınıf listesinde olmayan numaralar alınmaz ve listelenir. Boş, G, GR, GİRMEDİ, - = girmedi; 0 = girdi."
              yukleniyor={yukle.isPending}
              sec={(f) => dosyaGonder(f)}
            />
          </div>
        </div>
        <p className="text-xs text-gray-600">3. Ya da aşağıdaki tabloda öğrencinin satırındaki "Düzenle" ile puanı elle girin.</p>
        {hata && <Uyari tur="hata">{hata}</Uyari>}
        {sonuc && <YuklemeSonucu r={sonuc} />}
        {sonuc?.sutunSecimiGerekli && bekleyenDosya && (
          <div className="flex flex-wrap items-end gap-2 rounded-md border border-vurgu-400 bg-vurgu-50 p-3">
            <SecimAlani
              etiket="Puan sütununu seçin"
              value={sutun}
              onChange={(e) => setSutun(e.target.value)}
              secenekler={[{ deger: '', etiket: 'Seçin…' }, ...sonuc.sutunlar.map((c) => ({ deger: String(c.no), etiket: c.baslik }))]}
            />
            <Button disabled={!sutun} yukleniyor={yukle.isPending} onClick={() => dosyaGonder(bekleyenDosya, Number(sutun))}>
              Bu Sütunla Yükle
            </Button>
          </div>
        )}
      </Card>

      <Card className="space-y-3">
        <div className="flex flex-wrap items-center gap-3">
          <h2 className="mr-auto font-semibold">Puanlar</h2>
          <span className="text-sm text-gray-600">
            {n.giren}/{n.ogrenciler.length} giren · {n.soruBazli} soru bazlı
          </span>
          <input
            type="search"
            placeholder="Numara ya da ad ara"
            value={arama}
            onChange={(e) => setArama(e.target.value)}
            className="w-48 rounded-md border border-gray-300 px-3 py-1.5 text-sm"
          />
          <label className="flex items-center gap-1.5 text-sm">
            <input type="checkbox" checked={yalnizSorunlu} onChange={(e) => setYalnizSorunlu(e.target.checked)} />
            Yalnız hatalı/uyarılı
          </label>
        </div>
        {n.giren > 0 && n.soruBazli === 0 && (
          <Uyari>Soru bazlı puan girilmedi: öğrenme çıktısı başarısı hesaplanamayacak. Çıktı analizi için S1..S{n.soruSayisi} sütunlarını doldurun.</Uyari>
        )}
        <PuanTablosu n={n} satirlar={gorunen} duzenle={setDuzenlenen} />
      </Card>

      {engeller.length > 0 && (
        <Uyari tur="hata">
          <p className="font-medium">{sorunlu > 0 ? `${sorunlu} öğrencinin puanında hata var; düzeltmeden ilerlenemez.` : 'İlerlemek için:'}</p>
          <ul className="mt-1 list-disc pl-5">
            {engeller.slice(0, 5).map((h) => (
              <li key={h}>{h}</li>
            ))}
            {engeller.length > 5 && <li>… toplam {engeller.length} hata</li>}
          </ul>
        </Uyari>
      )}

      <SihirbazAltligi
        geri={geri}
        sifirla={n.ogrenciler.some((o) => o.girdi) ? () => setSifirlaAcik(true) : undefined}
        ileri={{
          etiket: 'Puanları Kaydet',
          tikla: () => islem.mutate({ tur: 'tamamla' }, { onSuccess: ileri, onError: (e) => setHata(e.message) }),
          pasif: engeller.length > 0,
          yukleniyor: islem.isPending && islem.variables?.tur === 'tamamla',
        }}
      />

      {duzenlenen && (
        <ElleGirisModali
          key={duzenlenen.ogrenciNo}
          n={n}
          satir={duzenlenen}
          kapat={() => setDuzenlenen(null)}
          kaydet={(sinavNotu, soruPuanlari, bitti, hataVer) =>
            islem.mutate(
              { tur: 'elle', ogrenciNo: duzenlenen.ogrenciNo, sinavNotu, soruPuanlari },
              { onSuccess: () => { toast('Puan kaydedildi'); bitti() }, onError: (e) => hataVer(e.message) },
            )
          }
          kaydediliyor={islem.isPending}
        />
      )}

      <OnayModali
        acik={sifirlaAcik}
        baslik="Puanları Sıfırla"
        onayMetni="Sıfırla"
        kapat={() => setSifirlaAcik(false)}
        yukleniyor={islem.isPending}
        onayla={() => islem.mutate({ tur: 'sifirla' }, { onSuccess: () => setSifirlaAcik(false) })}
      >
        <p>Girilmiş tüm puanlar silinecek; öğrenciler "Girmedi" görünür.</p>
      </OnayModali>
    </div>
  )
}

function YuklemeSonucu({ r }: { r: PuanYuklemeSonucu }) {
  return (
    <div className="space-y-2">
      {!r.sutunSecimiGerekli && (
        <Uyari tur="basari">
          {r.yazilan} öğrencinin puanı alındı{r.girmedi > 0 ? `, ${r.girmedi} öğrenci girmedi olarak işaretlendi` : ''}
          {r.soruSayisi > 0 ? ` (soru bazlı, ${r.soruSayisi} soru)` : ' (yalnız toplam puan)'}.
        </Uyari>
      )}
      <MesajListesi mesajlar={r.hatalar} tur="hata" />
      <MesajListesi mesajlar={r.uyarilar} tur="uyari" />
      {r.listedeOlmayanlar.length > 0 && (
        <details className="text-sm">
          <summary className="cursor-pointer text-gray-700">Sınıf listesinde olmayan {r.listedeOlmayanlar.length} satır (alınmadı)</summary>
          <ul className="mt-1 space-y-0.5 pl-4 text-gray-600">
            {r.listedeOlmayanlar.map((o) => (
              <li key={`${o.satirNo}-${o.ogrenciNo}`}>
                Satır {o.satirNo}: <span className="font-mono">{o.ogrenciNo}</span> {o.adSoyad}
              </li>
            ))}
          </ul>
        </details>
      )}
    </div>
  )
}

function PuanTablosu({ n, satirlar, duzenle }: { n: NotYukleme; satirlar: NotYuklemeSatiri[]; duzenle: (s: NotYuklemeSatiri) => void }) {
  const soruVar = n.ogrenciler.some((o) => o.soruPuanlari !== null)
  return (
    <div className="max-h-[32rem] overflow-auto rounded-md border border-gray-200">
      <table className="w-full text-sm">
        <thead className="sticky top-0 bg-gray-50 text-left text-xs text-gray-500">
          <tr>
            <th className="px-2 py-1.5">Öğrenci No</th>
            <th className="px-2 py-1.5">Ad Soyad</th>
            {soruVar && Array.from({ length: n.soruSayisi }, (_, i) => (
              <th key={i} className="px-1.5 py-1.5 text-right" title={`Tam puan ${sayi(n.soruPuanlari[i])}`}>
                S{i + 1}
              </th>
            ))}
            <th className="px-2 py-1.5 text-right">Toplam</th>
            <th className="px-2 py-1.5 text-right">Ham Puan</th>
            <th className="px-2 py-1.5">Kaynak</th>
            <th className="px-2 py-1.5" />
          </tr>
        </thead>
        <tbody>
          {satirlar.map((o) => (
            <tr key={o.ogrenciNo} className={`border-t border-gray-100 align-top ${o.hatalar.length > 0 ? 'bg-red-50' : ''}`}>
              <td className="px-2 py-1 font-mono">{o.ogrenciNo}</td>
              <td className="px-2 py-1">
                {o.adSoyad}
                {[...o.hatalar, ...o.uyarilar].map((m) => (
                  <p key={m} className={`text-xs ${o.hatalar.includes(m) ? 'text-red-700' : 'text-gray-600'}`}>
                    {m}
                  </p>
                ))}
              </td>
              {soruVar && Array.from({ length: n.soruSayisi }, (_, i) => (
                <td key={i} className="px-1.5 py-1 text-right tabular-nums text-gray-700">
                  {o.soruPuanlari ? sayi(o.soruPuanlari[i]) : ''}
                </td>
              ))}
              <td className="px-2 py-1 text-right tabular-nums">{o.girdi ? sayi(o.toplam) : ''}</td>
              <td className="px-2 py-1 text-right font-semibold tabular-nums">
                {o.girdi ? sayi(o.hamPuan) : <span className="font-normal text-gray-500">Girmedi</span>}
              </td>
              <td className="px-2 py-1 text-xs text-gray-500">{o.kaynak ? kaynakAdi[o.kaynak] : ''}</td>
              <td className="px-2 py-1 text-right">
                <Button varyant="hayalet" boyut="kucuk" onClick={() => duzenle(o)}>
                  Düzenle
                </Button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

type ElleProps = {
  n: NotYukleme
  satir: NotYuklemeSatiri
  kapat: () => void
  kaydet: (sinavNotu: number | null, soruPuanlari: (number | null)[] | null, bitti: () => void, hata: (m: string) => void) => void
  kaydediliyor: boolean
}

/** Tek öğrencinin puanı: soru bazlı (S1..Sn) ya da yalnız toplam. Hepsi boş bırakılırsa öğrenci "Girmedi" olur. */
function ElleGirisModali({ n, satir, kapat, kaydet, kaydediliyor }: ElleProps) {
  const [soruBazli, setSoruBazli] = useState(satir.soruPuanlari !== null || !satir.girdi)
  const [sorular, setSorular] = useState<string[]>(boyutla(satir.soruPuanlari ?? [], n.soruSayisi, null).map((p) => (p === null ? '' : String(p))))
  const [toplam, setToplam] = useState(satir.girdi && satir.soruPuanlari === null && satir.toplam !== null ? String(satir.toplam) : '')
  const [hata, setHata] = useState<string | null>(null)

  const okunan = sorular.map(puanOku)
  const toplamOkunan = puanOku(toplam)
  const gecersiz = soruBazli ? okunan.some((p) => p === undefined) : toplamOkunan === undefined
  const hesap = soruBazli ? soruToplami(okunan.map((p) => p ?? null)) : (toplamOkunan ?? null)

  const gonder = () => {
    setHata(null)
    kaydet(
      soruBazli ? null : (toplamOkunan ?? null),
      soruBazli ? okunan.map((p) => p ?? null) : null,
      kapat,
      setHata,
    )
  }

  return (
    <Modal
      acik
      baslik={`${satir.ogrenciNo} · ${satir.adSoyad}`}
      kapat={kapat}
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapat}>
            Vazgeç
          </Button>
          <Button disabled={gecersiz} yukleniyor={kaydediliyor} onClick={gonder}>
            Kaydet
          </Button>
        </>
      }
    >
      <div className="space-y-3 text-sm">
        <div className="flex gap-4">
          <label className="flex items-center gap-1.5">
            <input type="radio" checked={soruBazli} onChange={() => setSoruBazli(true)} /> Soru bazlı
          </label>
          <label className="flex items-center gap-1.5">
            <input type="radio" checked={!soruBazli} onChange={() => setSoruBazli(false)} /> Yalnız toplam
          </label>
        </div>
        {soruBazli ? (
          <div className="grid grid-cols-4 gap-2 sm:grid-cols-5">
            {sorular.map((p, i) => (
              <label key={i} className="text-xs text-gray-600">
                S{i + 1} <span className="text-gray-400">/ {sayi(n.soruPuanlari[i])}</span>
                <input
                  inputMode="decimal"
                  value={p}
                  onChange={(e) => setSorular(sorular.map((x, j) => (j === i ? e.target.value : x)))}
                  className={`mt-0.5 block w-full rounded-md border px-2 py-1 text-sm tabular-nums ${okunan[i] === undefined ? 'border-red-400' : 'border-gray-300'}`}
                />
              </label>
            ))}
          </div>
        ) : (
          <label className="block text-xs text-gray-600">
            Sınav notu (0 – {sayi(n.maksPuan)})
            <input
              inputMode="decimal"
              value={toplam}
              onChange={(e) => setToplam(e.target.value)}
              className={`mt-0.5 block w-32 rounded-md border px-2 py-1 text-sm tabular-nums ${toplamOkunan === undefined ? 'border-red-400' : 'border-gray-300'}`}
            />
          </label>
        )}
        <p className="text-gray-700">
          {hesap === null ? 'Puan girilmedi: öğrenci "Girmedi" sayılır.' : `Toplam ${sayi(hesap)} → ham puan tam sayıya yuvarlanır.`}
        </p>
        <p className="text-xs text-gray-500">Ondalıklı puan (7,5) girilebilir. 0 yazmak "girdi, 0 aldı" demektir; boş bırakmak "girmedi".</p>
        {hata && <Uyari tur="hata">{hata}</Uyari>}
      </div>
    </Modal>
  )
}
