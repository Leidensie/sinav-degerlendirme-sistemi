import { useState, type ChangeEvent } from 'react'
import { BilgiliBaslik } from '@/components/bilgi/BilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Spinner } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import type { OptikFormatAyari } from '@/features/coktan-secmeli/types'
import type { SinavTuru } from '@/features/dersler/types'
import { sinavTuruAdi } from '@/features/dersler/etiketler'
import { useOptikFormAyarlari, useOptikFormKaydet, type OptikFormAyarlari, type SinavTuruKodlari } from './api'
import { ALAN_ETIKETLERI, ALAN_RENKLERI, dosyaSatirlari, optikAyariHatalari, satiriBol, satiriOku, type AlanAdi } from './optikOnizleme'

const tarihBicimi = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })
const SINAV_TURLERI: SinavTuru[] = ['Vize', 'Final', 'Butunleme']

/** Yönetim paneli › Optik Form Ayarları (GEREKSINIMLER §11): alan konumları, sınav türü kodları, canlı önizleme. */
export function OptikFormSayfasi() {
  const ayarlar = useOptikFormAyarlari()
  return (
    <div className="space-y-4">
      <BilgiliBaslik anahtar="yonetimOptikForm">Optik Form Ayarları</BilgiliBaslik>
      {ayarlar.isPending ? (
        <div className="flex justify-center py-8 text-vurgu-500">
          <Spinner />
        </div>
      ) : ayarlar.isError ? (
        <Uyari tur="hata">{ayarlar.error.message}</Uyari>
      ) : (
        <OptikFormu key={ayarlar.data.guncellemeTarihi ?? ''} ayarlar={ayarlar.data} />
      )}
    </div>
  )
}

/** Form alanları metin olarak tutulur (boş bırakılabilsin); kaydederken sayıya çevrilir. */
type Konumlar = Record<Exclude<AlanAdi, 'cevaplar'>, { baslangic: string; bitis: string }> & {
  cevaplar: { baslangic: string; bitis: string }
}

const metin = (n: number | null | undefined) => (n === null || n === undefined ? '' : String(n))
const sayi = (s: string) => (s.trim() === '' ? Number.NaN : Number(s))

function konumlar(f: OptikFormatAyari): Konumlar {
  return {
    ogrenciNo: { baslangic: metin(f.ogrenciNo.baslangic), bitis: metin(f.ogrenciNo.bitis) },
    sinavTuru: { baslangic: metin(f.sinavTuru?.baslangic), bitis: metin(f.sinavTuru?.bitis) },
    kitapcik: { baslangic: metin(f.kitapcik.baslangic), bitis: metin(f.kitapcik.bitis) },
    adSoyad: { baslangic: metin(f.adSoyad.baslangic), bitis: metin(f.adSoyad.bitis) },
    cevaplar: { baslangic: metin(f.cevapBaslangic), bitis: metin(f.cevapBitis) },
  }
}

function formata(k: Konumlar, turKullan: boolean): OptikFormatAyari {
  const aralik = (a: { baslangic: string; bitis: string }) => ({ baslangic: sayi(a.baslangic), bitis: sayi(a.bitis) })
  return {
    ogrenciNo: aralik(k.ogrenciNo),
    adSoyad: aralik(k.adSoyad),
    kitapcik: aralik(k.kitapcik),
    sinavTuru: turKullan ? aralik(k.sinavTuru) : null,
    cevapBaslangic: sayi(k.cevaplar.baslangic),
    cevapBitis: k.cevaplar.bitis.trim() === '' ? null : sayi(k.cevaplar.bitis),
  }
}

const ALAN_SIRASI: AlanAdi[] = ['ogrenciNo', 'sinavTuru', 'kitapcik', 'adSoyad', 'cevaplar']

function OptikFormu({ ayarlar }: { ayarlar: OptikFormAyarlari }) {
  const kaydet = useOptikFormKaydet()
  const toast = useToast()
  const [k, setK] = useState<Konumlar>(konumlar(ayarlar.format))
  const [turKullan, setTurKullan] = useState(ayarlar.format.sinavTuru !== null)
  const [kodlar, setKodlar] = useState<SinavTuruKodlari>(ayarlar.sinavTuruKodlari)
  const [satirlar, setSatirlar] = useState<string[]>(ayarlar.ornekSatirlar)
  const [kaynak, setKaynak] = useState<string | null>(null)

  const format = formata(k, turKullan)
  const hatalar = [...optikAyariHatalari(format)]
  const kodDegerleri = SINAV_TURLERI.map((t) => kodlar[t].trim())
  if (turKullan) {
    if (kodDegerleri.some((x) => x === '')) hatalar.push('Her sınav türü için bir kod giriniz.')
    const genislik = format.sinavTuru ? format.sinavTuru.bitis - format.sinavTuru.baslangic + 1 : 0
    if (Number.isFinite(genislik) && kodDegerleri.some((x) => x.length > genislik)) {
      hatalar.push(`Sınav türü kodu alan genişliğinden (${genislik} karakter) uzun olamaz.`)
    }
    if (new Set(kodDegerleri.filter(Boolean)).size !== kodDegerleri.filter(Boolean).length) hatalar.push('Aynı kod birden fazla sınav türüne verilemez.')
  }
  const gecerli = hatalar.length === 0
  const enUzun = Math.max(...satirlar.map((s) => s.length), 0)

  const degistir = (alan: AlanAdi, uc: 'baslangic' | 'bitis', deger: string) =>
    setK((o) => ({ ...o, [alan]: { ...o[alan], [uc]: deger.replace(/[^\d]/g, '') } }))

  const dosyaSec = async (e: ChangeEvent<HTMLInputElement>) => {
    const dosya = e.target.files?.[0]
    e.target.value = ''
    if (!dosya) return
    const s = dosyaSatirlari(await dosya.arrayBuffer())
    if (s.length === 0) {
      toast('Dosyada satır bulunamadı', 'hata')
      return
    }
    setSatirlar(s)
    setKaynak(dosya.name)
  }

  const gonder = () =>
    kaydet.mutate(
      { format, sinavTuruKodlari: Object.fromEntries(SINAV_TURLERI.map((t) => [t, kodlar[t].trim()])) as SinavTuruKodlari },
      { onSuccess: () => toast('Optik form ayarları kaydedildi') },
    )

  return (
    <div className="space-y-4">
      <Uyari tur="bilgi">
        Konumlar satırdaki karakter sırasıdır ve <strong>0'dan başlar</strong>; bitiş dahildir. Örneğin bir alan 0'da başlayıp 8'de
        bitiyorsa Başlangıç: 0, Bitiş: 8 giriniz. Değişiklik yalnızca bundan sonra yüklenen optik dosyalarına uygulanır.
        {ayarlar.guncellemeTarihi && <> Son güncelleme: {tarihBicimi.format(new Date(ayarlar.guncellemeTarihi))}.</>}
      </Uyari>

      <div className="grid gap-4 lg:grid-cols-[minmax(0,22rem)_minmax(0,1fr)]">
        <Card className="space-y-4">
          <h2 className="text-base font-semibold">Alan Konumları</h2>
          <table className="w-full text-sm">
            <thead className="text-left text-xs text-gray-500 uppercase">
              <tr>
                <th className="py-1">Alan</th>
                <th className="py-1">Başlangıç</th>
                <th className="py-1">Bitiş</th>
              </tr>
            </thead>
            <tbody>
              {ALAN_SIRASI.map((alan) => {
                const kapali = alan === 'sinavTuru' && !turKullan
                return (
                  <tr key={alan} className={kapali ? 'opacity-50' : ''}>
                    <td className="py-1 pr-2">
                      <span className={`rounded px-1.5 py-0.5 text-xs font-medium ${ALAN_RENKLERI[alan]}`}>{ALAN_ETIKETLERI[alan]}</span>
                    </td>
                    {(['baslangic', 'bitis'] as const).map((uc) => (
                      <td key={uc} className="py-1 pr-2">
                        <input
                          aria-label={`${ALAN_ETIKETLERI[alan]} ${uc === 'baslangic' ? 'başlangıç' : 'bitiş'}`}
                          inputMode="numeric"
                          disabled={kapali}
                          value={k[alan][uc]}
                          placeholder={alan === 'cevaplar' && uc === 'bitis' ? 'satır sonu' : ''}
                          onChange={(e) => degistir(alan, uc, e.target.value)}
                          className="w-24 rounded-md border border-gray-300 px-2 py-1.5 text-right text-sm tabular-nums disabled:bg-gray-50"
                        />
                      </td>
                    ))}
                  </tr>
                )
              })}
            </tbody>
          </table>
          <p className="text-xs text-gray-500">Cevaplar bitişi boş bırakılırsa satırın sonuna kadar okunur.</p>

          <div className="space-y-2 border-t border-gray-100 pt-4">
            <label className="flex items-center gap-2 text-sm font-medium">
              <input type="checkbox" checked={turKullan} onChange={(e) => setTurKullan(e.target.checked)} />
              Sınav türü alanını kullan
            </label>
            <p className="text-xs text-gray-500">
              Optikteki sınav türü kodu seçilen sınavla uyuşmazsa yükleme sırasında uyarı verilir.
            </p>
            {turKullan && (
              <div className="grid grid-cols-3 gap-2">
                <span className="col-span-3 text-sm font-medium text-gray-700">Sınav türü kodları</span>
                {SINAV_TURLERI.map((t) => (
                  <label key={t} className="text-sm">
                    <span className="mb-1 block text-xs text-gray-600">{sinavTuruAdi[t]}</span>
                    <input
                      value={kodlar[t]}
                      onChange={(e) => setKodlar((o) => ({ ...o, [t]: e.target.value }))}
                      className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm"
                    />
                  </label>
                ))}
              </div>
            )}
          </div>
        </Card>

        <Card className="min-w-0 space-y-3">
          <div className="flex flex-wrap items-center gap-2">
            <div className="mr-auto">
              <h2 className="text-base font-semibold">Canlı Önizleme</h2>
              <p className="text-xs text-gray-500">
                {kaynak
                  ? `${kaynak} dosyasının ilk ${satirlar.length} satırı (dosya sunucuya gönderilmez).`
                  : 'Gerçek optik çıktı düzeninde örnek satırlar: anahtar satırı, iki öğrenci (biri okunamayan haneli) ve numarası boş bir satır.'}
              </p>
            </div>
            <label className="cursor-pointer rounded-md border border-gray-300 bg-white px-2.5 py-1 text-xs font-medium text-gray-700 hover:bg-gray-50">
              Kendi .txt dosyanla dene
              <input type="file" accept=".txt,text/plain" className="sr-only" onChange={dosyaSec} />
            </label>
            {kaynak && (
              <Button
                varyant="hayalet"
                boyut="kucuk"
                onClick={() => {
                  setSatirlar(ayarlar.ornekSatirlar)
                  setKaynak(null)
                }}
              >
                Örneğe dön
              </Button>
            )}
          </div>

          <div className="overflow-x-auto rounded-md border border-gray-200 bg-gray-50 p-3">
            <pre className="font-mono text-xs leading-6">
              <span className="text-gray-400 select-none">
                {Array.from({ length: Math.ceil(enUzun / 10) }, (_, i) => String(i * 10).padEnd(10)).join('')}
                {'\n'}
              </span>
              {satirlar.map((s, i) => (
                <span key={i}>
                  {gecerli
                    ? satiriBol(s, format).map((p) => (
                        <span
                          key={p.baslangic}
                          title={p.alan ? `${ALAN_ETIKETLERI[p.alan]} (${p.baslangic}–${p.baslangic + p.metin.length - 1})` : undefined}
                          className={p.alan ? ALAN_RENKLERI[p.alan] : 'text-gray-400'}
                        >
                          {p.metin.replace(/ /g, '·')}
                        </span>
                      ))
                    : s.replace(/ /g, '·')}
                  {'\n'}
                </span>
              ))}
            </pre>
          </div>
          <div className="flex flex-wrap gap-3 text-xs">
            {ALAN_SIRASI.filter((a) => a !== 'sinavTuru' || turKullan).map((a) => (
              <span key={a} className={`rounded px-1.5 py-0.5 ${ALAN_RENKLERI[a]}`}>
                {ALAN_ETIKETLERI[a]}
              </span>
            ))}
            <span className="text-gray-500">· = boşluk</span>
          </div>

          {gecerli && (
            <div className="overflow-x-auto">
              <table className="min-w-full text-sm">
                <thead className="bg-gray-50 text-left text-xs font-medium text-gray-500 uppercase">
                  <tr>
                    <th className="px-3 py-2">Öğrenci No</th>
                    {turKullan && <th className="px-3 py-2">Sınav Türü</th>}
                    <th className="px-3 py-2">Kitapçık</th>
                    <th className="px-3 py-2">Ad Soyad</th>
                    <th className="px-3 py-2">Cevaplar</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-100 font-mono text-xs">
                  {satirlar.map((s, i) => {
                    const o = satiriOku(s, format)
                    const tur = SINAV_TURLERI.find((t) => kodlar[t].trim() === o.sinavTuru)
                    return (
                      <tr key={i}>
                        <td className="px-3 py-1.5 whitespace-pre">{o.ogrenciNo.trim() === '' ? <em className="font-sans text-gray-400">boş</em> : o.ogrenciNo}</td>
                        {turKullan && (
                          <td className="px-3 py-1.5">
                            {o.sinavTuru || '—'} {tur && <span className="font-sans text-gray-500">({sinavTuruAdi[tur]})</span>}
                          </td>
                        )}
                        <td className="px-3 py-1.5">{o.kitapcik || '—'}</td>
                        <td className="px-3 py-1.5 font-sans">{o.adSoyad}</td>
                        <td className="px-3 py-1.5">
                          {o.cevaplar.length > 24 ? `${o.cevaplar.slice(0, 24)}…` : o.cevaplar}{' '}
                          <span className="font-sans text-gray-500">({o.soruSayisi} soru)</span>
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          )}
        </Card>
      </div>

      {hatalar.length > 0 && (
        <Uyari tur="hata">
          <ul className="list-inside list-disc">
            {hatalar.map((h) => (
              <li key={h}>{h}</li>
            ))}
          </ul>
        </Uyari>
      )}
      {kaydet.isError && <Uyari tur="hata">{kaydet.error.message}</Uyari>}
      <div className="flex justify-end gap-2">
        <Button
          varyant="ikincil"
          onClick={() => {
            setK(konumlar(ayarlar.format))
            setTurKullan(ayarlar.format.sinavTuru !== null)
            setKodlar(ayarlar.sinavTuruKodlari)
          }}
        >
          Değişiklikleri Geri Al
        </Button>
        <Button onClick={gonder} disabled={!gecerli} yukleniyor={kaydet.isPending}>
          Kaydet
        </Button>
      </div>
    </div>
  )
}
