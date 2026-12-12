import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { useCiktiIslemi, type SinavRef } from '@/features/ogrenme-ciktilari/api'
import { eslemeMetniAyristir, tekrarEdenler } from '@/features/ogrenme-ciktilari/ciktiYardimcilari'
import type { OgrenmeCiktilari } from '@/features/ogrenme-ciktilari/types'
import { useEslemeOner, useYapayZekaDurumu } from '@/features/yapay-zeka/api'
import { YapayZekaSimgesi } from '@/features/yapay-zeka/YapayZekaSimgesi'
import { onerileriUygula, sikEslemesiHatasi } from '@/features/yapay-zeka/yapayZekaYardimcilari'

type Degerler = Record<string, (number | null)[]>
type Sikler = Record<string, string[]>

const baslangic = (v: OgrenmeCiktilari): Degerler =>
  Object.fromEntries(
    v.kitapciklar.filter((k) => k.kitapcik !== 'A').map((k) => [k.kitapcik, k.aSorulari ?? Array<number | null>(v.soruSayisi).fill(null)]),
  )

const siklarBaslangic = (v: OgrenmeCiktilari): Sikler =>
  Object.fromEntries(
    v.kitapciklar
      .filter((k) => k.kitapcik !== 'A')
      .map((k) => [k.kitapcik, Array.from({ length: v.soruSayisi }, (_, i) => k.sikEslemeleri?.[i] ?? '')]),
  )

/**
 * Kitapçık Soru Eşleştirme (GEREKSINIMLER §7.5): B (C, D) kitapçığındaki her sorunun A kitapçığındaki karşılığı. Seçilen numara aynı
 * kitapçıkta tekrar seçilemez. Kaydedilmeden çıktı girişi açılmaz; analizler A numarasına göre yapılır.
 * İsteğe bağlı şık eşlemesi (GEREKSINIMLER-v2 §8b) girilirse şık analizi A kitapçığının şık adlarıyla birleşir. "Yapay Zekayla Öner"
 * iki kitapçığın onaylı soru metinlerinden öneri getirir; öneri yalnız alanları doldurur, kaydetmek öğretim elemanındadır.
 */
export function KitapcikEslestirmePaneli({ s, v }: { s: SinavRef; v: OgrenmeCiktilari }) {
  const islem = useCiktiIslemi(s)
  const toast = useToast()
  const [degerler, setDegerler] = useState<Degerler>(() => baslangic(v))
  const [acik, setAcik] = useState(!v.kitapcikEslemesiTamam)
  const [metin, setMetin] = useState<Record<string, string>>({})
  const [metinHatasi, setMetinHatasi] = useState<Record<string, string | null>>({})
  const [sifirlaAcik, setSifirlaAcik] = useState(false)
  const [hata, setHata] = useState<string | null>(null)
  const [sikler, setSikler] = useState<Sikler>(() => siklarBaslangic(v))
  const [gerekceler, setGerekceler] = useState<Record<string, Record<number, string>>>({})
  const [oneriBilgisi, setOneriBilgisi] = useState<Record<string, string | null>>({})
  const durum = useYapayZekaDurumu()
  const oner = useEslemeOner(s)
  const yzHazir = durum.data?.yapilandirildi === true

  const a = v.kitapciklar.find((k) => k.kitapcik === 'A')
  const eksik = Object.values(degerler).some((d) => d.some((x) => x === null))
  const tekrarVar = Object.values(degerler).some((d) => tekrarEdenler(d).size > 0)
  const sikHatasiVar = Object.values(sikler).some((d) => d.some((x) => sikEslemesiHatasi(x) !== null))

  const yapayZekaylaOner = (kitapcik: string) => {
    setOneriBilgisi((b) => ({ ...b, [kitapcik]: null }))
    oner.mutate(kitapcik, {
      onSuccess: (oneriler) => {
        const sonuc = onerileriUygula(
          degerler[kitapcik].map((x) => x ?? 0),
          sikler[kitapcik],
          oneriler,
        )
        setDegerler((d) => ({ ...d, [kitapcik]: sonuc.asorulari.map((x) => (x === 0 ? null : x)) }))
        setSikler((d) => ({ ...d, [kitapcik]: sonuc.sikler }))
        setGerekceler((g) => ({ ...g, [kitapcik]: Object.fromEntries(oneriler.filter((o) => o.gerekce).map((o) => [o.kitapcikSoruNo, o.gerekce ?? ''])) }))
        const bulunan = oneriler.filter((o) => o.aSoruNo !== null).length
        setOneriBilgisi((b) => ({
          ...b,
          [kitapcik]: `Yapay zeka ${bulunan}/${v.soruSayisi} soru için karşılık önerdi. Kontrol edip "Eşleştirmeyi Kaydet" ile onaylayın.`,
        }))
      },
      onError: (h) => setOneriBilgisi((b) => ({ ...b, [kitapcik]: h.message })),
    })
  }

  const sec = (kitapcik: string, j: number, deger: number | null) =>
    setDegerler((d) => ({ ...d, [kitapcik]: d[kitapcik].map((x, i) => (i === j ? deger : x)) }))

  const metniUygula = (kitapcik: string) => {
    const sonuc = eslemeMetniAyristir(metin[kitapcik] ?? '', v.soruSayisi)
    if ('hata' in sonuc) {
      setMetinHatasi((h) => ({ ...h, [kitapcik]: sonuc.hata }))
      return
    }
    setMetinHatasi((h) => ({ ...h, [kitapcik]: null }))
    setDegerler((d) => ({ ...d, [kitapcik]: sonuc.degerler }))
  }

  const kaydet = () => {
    setHata(null)
    islem.mutate(
      {
        tur: 'esleme-kaydet',
        eslemeler: Object.fromEntries(Object.entries(degerler).map(([k, d]) => [k, d.map((x) => x ?? 0)])),
        sikEslemeleri: Object.fromEntries(Object.entries(sikler).map(([k, d]) => [k, d.map((x) => x.trim().toUpperCase() || null)])),
      },
      {
        onSuccess: () => {
          toast('Kitapçık soru eşleştirmesi kaydedildi')
          setAcik(false)
        },
        onError: (h) => setHata(h.message),
      },
    )
  }

  if (!acik) {
    return (
      <Card className="flex flex-wrap items-center gap-3">
        <span className="flex h-6 w-6 items-center justify-center rounded-full bg-green-600 text-xs text-white">✓</span>
        <div className="flex-1 text-sm">
          <div className="font-medium">Kitapçık soru eşleştirmesi kaydedildi</div>
          <div className="text-gray-500">Analizler A kitapçığı soru numarasına göre yapılır.</div>
        </div>
        {v.eslemeUyarilari.length > 0 && <span className="text-xs text-gray-600">⚠ {v.eslemeUyarilari.length} puan uyarısı</span>}
        <Button varyant="ikincil" boyut="kucuk" onClick={() => setAcik(true)}>
          Düzenle
        </Button>
      </Card>
    )
  }

  return (
    <Card className="space-y-4">
      <div>
        <h2 className="text-base font-semibold">Kitapçık Soru Eşleştirme</h2>
        <p className="mt-1 text-sm text-gray-500">
          Her kitapçıktaki sorunun A kitapçığındaki karşılığını seçin. Bir A sorusu aynı kitapçıkta bir kez seçilebilir. Parantez içinde sorunun
          doğru cevabı ve puanı görünür.
        </p>
        <p className="mt-1 text-sm text-gray-500">
          Şıklar da karıştırıldıysa isteğe bağlı <strong>şık eşlemesi</strong> girin: "CABD", bu kitapçığın A şıkkının A kitapçığında C, B şıkkının
          A, C şıkkının B, D şıkkının D olduğunu söyler. Tüm sorularda girilirse şık analizi A kitapçığının şıklarıyla birleşik gösterilir.
        </p>
      </div>
      {hata && <Uyari tur="hata">{hata}</Uyari>}
      {v.eslemeUyarilari.map((u) => (
        <Uyari key={u} tur="uyari">
          {u}
        </Uyari>
      ))}

      {v.kitapciklar
        .filter((k) => k.kitapcik !== 'A')
        .map((k) => {
          const d = degerler[k.kitapcik]
          const secilen = new Set(d.filter((x): x is number => x !== null))
          const tekrar = tekrarEdenler(d)
          return (
            <section key={k.kitapcik} className="space-y-3">
              <div className="flex flex-wrap items-end gap-2">
                <h3 className="mr-auto text-sm font-semibold">
                  {k.kitapcik} kitapçığı → A kitapçığı{' '}
                  <span className="font-normal text-gray-500">
                    ({d.filter((x) => x !== null).length}/{v.soruSayisi} dolu)
                  </span>
                </h3>
                <label className="flex items-center gap-2 text-xs text-gray-600">
                  Toplu gir
                  <input
                    value={metin[k.kitapcik] ?? ''}
                    onChange={(e) => setMetin((m) => ({ ...m, [k.kitapcik]: e.target.value }))}
                    placeholder="örn. 6, 25, 22, 8 ..."
                    className="w-56 rounded-md border border-gray-300 px-2 py-1 text-sm"
                  />
                </label>
                <Button varyant="ikincil" boyut="kucuk" onClick={() => metniUygula(k.kitapcik)}>
                  Uygula
                </Button>
                {yzHazir && (
                  <Button
                    varyant="ikincil"
                    boyut="kucuk"
                    yukleniyor={oner.isPending && oner.variables === k.kitapcik}
                    disabled={oner.isPending}
                    onClick={() => yapayZekaylaOner(k.kitapcik)}
                  >
                    <YapayZekaSimgesi className="h-3.5 w-3.5" />
                    Yapay Zekayla Öner
                  </Button>
                )}
              </div>
              {metinHatasi[k.kitapcik] && <p className="text-xs text-red-600">{metinHatasi[k.kitapcik]}</p>}
              {oneriBilgisi[k.kitapcik] && <Uyari tur={oner.isError && oner.variables === k.kitapcik ? 'hata' : 'bilgi'}>{oneriBilgisi[k.kitapcik]}</Uyari>}
              <div className="grid gap-2 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4">
                {d.map((deger, j) => {
                  const hatali = deger !== null && tekrar.has(deger)
                  const sik = sikler[k.kitapcik]?.[j] ?? ''
                  const sikHatasi = sikEslemesiHatasi(sik)
                  return (
                    <label
                      key={j}
                      title={gerekceler[k.kitapcik]?.[j + 1]}
                      className={`flex items-center gap-2 rounded-md border px-2 py-1.5 text-sm ${
                        deger === null ? 'border-vurgu-400 bg-vurgu-50' : hatali ? 'border-red-300 bg-red-50' : 'border-gray-200'
                      }`}
                    >
                      <span className="w-20 shrink-0 text-xs">
                        <span className="font-semibold">
                          {k.kitapcik}
                          {j + 1}
                        </span>{' '}
                        <span className="text-gray-500">
                          ({k.cevaplar[j] || '-'}, {k.puanlar[j]?.toLocaleString('tr-TR', { maximumFractionDigits: 2 })})
                        </span>
                      </span>
                      <select
                        aria-label={`${k.kitapcik} kitapçığının ${j + 1}. sorusunun A karşılığı`}
                        value={deger ?? ''}
                        onChange={(e) => sec(k.kitapcik, j, e.target.value === '' ? null : Number(e.target.value))}
                        className="min-w-0 flex-1 rounded border border-gray-300 bg-white px-1 py-0.5 text-sm"
                      >
                        <option value="">Seçin</option>
                        {Array.from({ length: v.soruSayisi }, (_, i) => i + 1).map((n) => (
                          <option key={n} value={n} disabled={secilen.has(n) && n !== deger}>
                            A{n} ({a?.cevaplar[n - 1] || '-'})
                          </option>
                        ))}
                      </select>
                      <input
                        value={sik}
                        onChange={(e) =>
                          setSikler((d) => ({ ...d, [k.kitapcik]: d[k.kitapcik].map((x, i) => (i === j ? e.target.value.toUpperCase().replace(/[^A-E]/g, '') : x)) }))
                        }
                        placeholder="Şık"
                        maxLength={5}
                        title={sikHatasi ?? 'Şık eşlemesi (isteğe bağlı), örn. CABD'}
                        aria-label={`${k.kitapcik} kitapçığının ${j + 1}. sorusunun şık eşlemesi`}
                        aria-invalid={sikHatasi !== null || undefined}
                        className={`w-14 rounded border px-1 py-0.5 font-mono text-xs ${sikHatasi ? 'border-red-400' : 'border-gray-300'}`}
                      />
                    </label>
                  )
                })}
              </div>
            </section>
          )
        })}

      {eksik && <Uyari tur="uyari">Tüm hücreleri doldurun. Eşleştirme kaydedilmeden öğrenme çıktısı girişi açılmaz.</Uyari>}
      {sikHatasiVar && <Uyari tur="hata">Kırmızı şık eşlemelerini düzeltin ya da silin (örn. ABCD harflerinin her biri bir kez: CABD).</Uyari>}
      <div className="flex flex-wrap items-center gap-2">
        <Button varyant="hayalet" className="text-red-600" onClick={() => setSifirlaAcik(true)}>
          Sıfırla
        </Button>
        {v.kitapcikEslemesiTamam && (
          <Button
            varyant="ikincil"
            onClick={() => {
              setDegerler(baslangic(v))
              setSikler(siklarBaslangic(v))
              setAcik(false)
            }}
          >
            Vazgeç
          </Button>
        )}
        <Button className="ml-auto" disabled={eksik || tekrarVar || sikHatasiVar} yukleniyor={islem.isPending && islem.variables?.tur === 'esleme-kaydet'} onClick={kaydet}>
          Eşleştirmeyi Kaydet
        </Button>
      </div>

      <OnayModali
        acik={sifirlaAcik}
        baslik="Eşleştirme sıfırlansın mı?"
        onayMetni="Sıfırla"
        kapat={() => setSifirlaAcik(false)}
        yukleniyor={islem.isPending && islem.variables?.tur === 'esleme-sifirla'}
        hata={islem.isError && islem.variables?.tur === 'esleme-sifirla' ? islem.error.message : null}
        onayla={() =>
          islem.mutate(
            { tur: 'esleme-sifirla' },
            {
              onSuccess: (yeni) => {
                setDegerler(baslangic(yeni))
                setSikler(siklarBaslangic(yeni))
                setSifirlaAcik(false)
                setAcik(true)
              },
            },
          )
        }
      >
        <p>Tüm kitapçıkların eşleştirmesi silinir. Girdiğiniz öğrenme çıktıları ve matris korunur.</p>
      </OnayModali>
    </Card>
  )
}
