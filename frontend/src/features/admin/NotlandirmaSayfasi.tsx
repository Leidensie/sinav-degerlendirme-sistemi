import { useState } from 'react'
import { BilgiliBaslik } from '@/components/bilgi/BilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { Spinner } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import type { HarfAraligi } from '@/features/not-duzenleme/types'
import { useNotlandirmaAyarlari, useNotlandirmaIslemi, type NotlandirmaAyarlari } from './api'
import { harfAraliklari, kuralHatalari, semaHatalari } from './notlandirmaYardimcilari'

const tarihBicimi = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })

/** Yönetim paneli › Notlandırma Yönetmeliği (GEREKSINIMLER §11). */
export function NotlandirmaSayfasi() {
  const ayarlar = useNotlandirmaAyarlari()
  return (
    <div className="space-y-4">
      <BilgiliBaslik anahtar="yonetimNotlandirma">Notlandırma Yönetmeliği</BilgiliBaslik>
      {ayarlar.isPending ? (
        <div className="flex justify-center py-8 text-vurgu-500">
          <Spinner />
        </div>
      ) : ayarlar.isError ? (
        <Uyari tur="hata">{ayarlar.error.message}</Uyari>
      ) : (
        // Kayıttan sonra form sunucudaki son hâliyle yeniden başlar.
        <NotlandirmaFormu key={ayarlar.data.guncellemeTarihi ?? ''} ayarlar={ayarlar.data} />
      )}
    </div>
  )
}

type Satir = { harf: string; altSinir: string }

const satirlar = (a: HarfAraligi[]): Satir[] => a.map((x) => ({ harf: x.harf, altSinir: String(x.altSinir) }))
const sayi = (s: string) => (s.trim() === '' ? Number.NaN : Number(s.replace(',', '.')))

function NotlandirmaFormu({ ayarlar }: { ayarlar: NotlandirmaAyarlari }) {
  const y = ayarlar.yonetmelik
  const islem = useNotlandirmaIslemi()
  const toast = useToast()
  const [semaAdi, setSemaAdi] = useState(y.harfSemasi.ad)
  const [yeniSema, setYeniSema] = useState(false)
  const [araliklar, setAraliklar] = useState<Satir[]>(satirlar(y.harfSemasi.araliklar))
  const [vize, setVize] = useState(String(y.vizeAgirligi))
  const [gecme, setGecme] = useState(String(y.gecmeEsigi))
  const [gano, setGano] = useState(String(y.ganoEsigi))
  const [cikti, setCikti] = useState(String(ayarlar.ciktiEsigi))
  const [sartli, setSartli] = useState<string[]>(y.sartliHarfler)
  const [silinecek, setSilinecek] = useState<string | null>(null)

  const vizeSayi = sayi(vize)
  const finalSayi = 100 - vizeSayi
  const sayisal: HarfAraligi[] = araliklar.map((a) => ({ harf: a.harf.trim().toLocaleUpperCase('tr-TR'), altSinir: sayi(a.altSinir) }))
  const harfler = sayisal.map((a) => a.harf)
  const hatalar = [
    ...semaHatalari(semaAdi, sayisal),
    ...kuralHatalari({ vize: vizeSayi, final: finalSayi, gecme: sayi(gecme), gano: sayi(gano), cikti: sayi(cikti), sartli, harfler }),
  ]
  const kayitli = ayarlar.semalar.find((s) => s.ad.toLocaleLowerCase('tr-TR') === semaAdi.trim().toLocaleLowerCase('tr-TR'))
  const surumArtar = kayitli !== undefined && JSON.stringify(kayitli.araliklar) !== JSON.stringify(sayisal)

  const semaSec = (ad: string) => {
    if (ad === '__yeni__') {
      setYeniSema(true)
      setSemaAdi('')
      return
    }
    const s = ayarlar.semalar.find((x) => x.ad === ad)
    if (!s) return
    setYeniSema(false)
    setSemaAdi(s.ad)
    setAraliklar(satirlar(s.araliklar))
    setSartli((onceki) => onceki.filter((h) => s.araliklar.some((a) => a.harf === h)))
  }

  const satirDegistir = (i: number, alan: keyof Satir, deger: string) =>
    setAraliklar((l) => l.map((a, j) => (j === i ? { ...a, [alan]: deger } : a)))

  const kaydet = () =>
    islem.mutate(
      {
        tur: 'kaydet',
        istek: {
          semaAdi: semaAdi.trim(),
          araliklar: sayisal,
          vizeAgirligi: vizeSayi,
          finalAgirligi: finalSayi,
          gecmeEsigi: sayi(gecme),
          sartliHarfler: sartli,
          ganoEsigi: sayi(gano),
          ciktiEsigi: sayi(cikti),
        },
      },
      { onSuccess: () => toast('Notlandırma yönetmeliği kaydedildi') },
    )

  const sil = () =>
    silinecek &&
    islem.mutate(
      { tur: 'sema-sil', ad: silinecek },
      {
        onSuccess: () => {
          toast(`${silinecek} şeması silindi`)
          setSilinecek(null)
        },
      },
    )

  const sayiKutusu = 'w-24 rounded-md border border-gray-300 px-2 py-1.5 text-right text-sm tabular-nums'

  return (
    <div className="space-y-4">
      <Uyari tur="uyari">
        Değişiklikler yalnızca <strong>bundan sonraki</strong> hesaplamalara uygulanır. Tamamlanmış sınavlar ve açılmış dönem
        değerlendirmeleri o anki kuralları saklar; eğitmen dönem sayfasından isterse yeni kurallarla yeniden hesaplar.
        {ayarlar.guncellemeTarihi && <> Son güncelleme: {tarihBicimi.format(new Date(ayarlar.guncellemeTarihi))}.</>}
      </Uyari>

      <div className="grid gap-4 lg:grid-cols-2">
        <Card className="space-y-4">
          <div>
            <h2 className="text-base font-semibold">Harf Notu Şeması</h2>
            <p className="text-sm text-gray-500">Her harf için alt sınırı girin; en yüksek harf başta, en düşük harfin alt sınırı 0.</p>
          </div>
          <div className="flex flex-wrap items-end gap-2">
            <label className="text-sm">
              <span className="mb-1 block font-medium text-gray-700">Şema</span>
              <select
                value={yeniSema ? '__yeni__' : (kayitli?.ad ?? '')}
                onChange={(e) => semaSec(e.target.value)}
                className="rounded-md border border-gray-300 bg-white px-3 py-2 text-sm"
              >
                {ayarlar.semalar.map((s) => (
                  <option key={s.ad} value={s.ad}>
                    {s.ad} (sürüm {s.surum}){s.ad === y.harfSemasi.ad ? ' – kullanılan' : ''}
                  </option>
                ))}
                <option value="__yeni__">+ Yeni şema…</option>
              </select>
            </label>
            {yeniSema && (
              <label className="text-sm">
                <span className="mb-1 block font-medium text-gray-700">Yeni şema adı</span>
                <input
                  value={semaAdi}
                  onChange={(e) => setSemaAdi(e.target.value)}
                  className="rounded-md border border-gray-300 px-3 py-2 text-sm"
                  placeholder="örn. 2027 Yönetmeliği"
                />
              </label>
            )}
            {!yeniSema && kayitli && kayitli.ad !== y.harfSemasi.ad && (
              <Button varyant="hayalet" boyut="kucuk" onClick={() => setSilinecek(kayitli.ad)}>
                Şemayı Sil
              </Button>
            )}
          </div>

          <table className="text-sm">
            <thead className="text-left text-xs text-gray-500 uppercase">
              <tr>
                <th className="py-1 pr-3">Harf</th>
                <th className="py-1 pr-3 text-right">Alt sınır</th>
                <th className="py-1 pr-3">Aralık</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {araliklar.map((a, i) => {
                const ust = i === 0 ? 100 : sayi(araliklar[i - 1].altSinir) - 1
                const alt = sayi(a.altSinir)
                return (
                  <tr key={i}>
                    <td className="py-1 pr-3">
                      <input
                        aria-label={`${i + 1}. harf`}
                        value={a.harf}
                        maxLength={4}
                        onChange={(e) => satirDegistir(i, 'harf', e.target.value)}
                        className="w-16 rounded-md border border-gray-300 px-2 py-1.5 text-sm uppercase"
                      />
                    </td>
                    <td className="py-1 pr-3">
                      <input
                        aria-label={`${a.harf || i + 1} alt sınırı`}
                        inputMode="decimal"
                        value={a.altSinir}
                        onChange={(e) => satirDegistir(i, 'altSinir', e.target.value)}
                        className={sayiKutusu}
                      />
                    </td>
                    <td className="py-1 pr-3 text-gray-500 tabular-nums">
                      {Number.isFinite(alt) && Number.isFinite(ust) && ust >= alt ? `${alt}–${ust}` : '—'}
                    </td>
                    <td className="py-1">
                      <button
                        type="button"
                        aria-label={`${a.harf || i + 1}. satırı sil`}
                        disabled={araliklar.length <= 2}
                        onClick={() => setAraliklar((l) => l.filter((_, j) => j !== i))}
                        className="rounded px-2 text-gray-400 hover:bg-gray-100 hover:text-red-600 disabled:opacity-30"
                      >
                        ×
                      </button>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
          <Button
            varyant="ikincil"
            boyut="kucuk"
            onClick={() => setAraliklar((l) => [...l.slice(0, -1), { harf: '', altSinir: '' }, ...l.slice(-1)])}
          >
            Harf Ekle
          </Button>

          <NotOlcegi araliklar={sayisal} gecme={sayi(gecme)} sartli={sartli} />
          {surumArtar && (
            <p className="text-xs text-gray-500">
              Alt sınırlar değiştiği için kaydedince bu şema <strong>sürüm {(kayitli?.surum ?? 0) + 1}</strong> olur; eski sürümle
              hesaplanmış kayıtlar kendi sürümünü saklar.
            </p>
          )}
        </Card>

        <Card className="space-y-5">
          <div>
            <h2 className="text-base font-semibold">Dönem Sonu Notu</h2>
            <p className="text-sm text-gray-500">Ağırlıklar ve geçme kuralları.</p>
          </div>
          <div className="grid grid-cols-3 gap-3 text-sm">
            <label>
              <span className="mb-1 block font-medium text-gray-700">Vize (%)</span>
              <input inputMode="decimal" value={vize} onChange={(e) => setVize(e.target.value)} className={sayiKutusu} />
            </label>
            <label>
              <span className="mb-1 block font-medium text-gray-700">Final (%)</span>
              <input
                inputMode="decimal"
                value={Number.isFinite(finalSayi) ? String(finalSayi) : ''}
                onChange={(e) => setVize(String(100 - sayi(e.target.value)))}
                className={sayiKutusu}
              />
            </label>
            <label>
              <span className="mb-1 block font-medium text-gray-700">Bütünleme (%)</span>
              <input readOnly value={Number.isFinite(finalSayi) ? String(finalSayi) : ''} className={`${sayiKutusu} bg-gray-50 text-gray-500`} />
            </label>
          </div>
          <p className="-mt-2 text-xs text-gray-500">
            Toplam %{Number.isFinite(vizeSayi + finalSayi) ? vizeSayi + finalSayi : '—'}. Bütünleme, final sınavının yerini alır ve aynı
            ağırlığa sahiptir.
          </p>

          <div className="grid gap-3 text-sm sm:grid-cols-3">
            <label>
              <span className="mb-1 block font-medium text-gray-700">Geçme eşiği</span>
              <input inputMode="decimal" value={gecme} onChange={(e) => setGecme(e.target.value)} className={sayiKutusu} />
              <span className="mt-1 block text-xs text-gray-500">Dönem notu (100'lük). Sınav analizindeki başarı oranı da bu eşiği kullanır.</span>
            </label>
            <label>
              <span className="mb-1 block font-medium text-gray-700">GANO eşiği</span>
              <input inputMode="decimal" value={gano} onChange={(e) => setGano(e.target.value)} className={sayiKutusu} />
              <span className="mt-1 block text-xs text-gray-500">Şartlı harfle geçmek için gereken en düşük GANO (4'lük).</span>
            </label>
            <label>
              <span className="mb-1 block font-medium text-gray-700">Çıktı eşiği (%)</span>
              <input inputMode="decimal" value={cikti} onChange={(e) => setCikti(e.target.value)} className={sayiKutusu} />
              <span className="mt-1 block text-xs text-gray-500">Öğrenme çıktısına ulaşıldı sayılan başarı yüzdesi.</span>
            </label>
          </div>

          <fieldset>
            <legend className="mb-1 text-sm font-medium text-gray-700">Şartlı geçilen harfler</legend>
            <div className="flex flex-wrap gap-2">
              {harfler.filter(Boolean).map((h) => (
                <label key={h} className="flex items-center gap-1 rounded-md border border-gray-200 px-2 py-1 text-sm">
                  <input
                    type="checkbox"
                    checked={sartli.includes(h)}
                    onChange={(e) => setSartli((l) => (e.target.checked ? [...l, h] : l.filter((x) => x !== h)))}
                  />
                  {h}
                </label>
              ))}
            </div>
            <p className="mt-1 text-xs text-gray-500">
              Bu harfleri alan öğrenci GANO'su eşiğe ulaşırsa <em>Şartlı Geçti</em>, ulaşmazsa <em>Kaldı</em> olur.
            </p>
          </fieldset>
        </Card>
      </div>

      {hatalar.length > 0 && (
        <Uyari tur="hata">
          <ul className="list-inside list-disc">
            {[...new Set(hatalar)].map((h) => (
              <li key={h}>{h}</li>
            ))}
          </ul>
        </Uyari>
      )}
      {islem.isError && <Uyari tur="hata">{islem.error.message}</Uyari>}
      <div className="flex justify-end">
        <Button onClick={kaydet} disabled={hatalar.length > 0} yukleniyor={islem.isPending && !silinecek}>
          Kaydet
        </Button>
      </div>

      <OnayModali
        acik={silinecek !== null}
        baslik="Şemayı Sil"
        onayMetni="Sil"
        kapat={() => setSilinecek(null)}
        onayla={sil}
        yukleniyor={islem.isPending}
        hata={islem.isError ? islem.error.message : null}
      >
        <p>
          <strong>{silinecek}</strong> şeması listeden silinsin mi? Bu şemayla hesaplanmış eski kayıtlar etkilenmez.
        </p>
      </OnayModali>
    </div>
  )
}

/** 0–100 çubuğu: her harfin aralığı orantılı; geçme eşiği işaretli. */
function NotOlcegi({ araliklar, gecme, sartli }: { araliklar: HarfAraligi[]; gecme: number; sartli: string[] }) {
  if (semaHatalari('x', araliklar).length > 0) return null
  const parcalar = harfAraliklari(araliklar).reverse()
  return (
    <div>
      <div className="mb-1 text-xs font-medium text-gray-700">Not ölçeği önizlemesi</div>
      <div className="relative flex h-9 overflow-hidden rounded-md border border-gray-200 text-xs">
        {parcalar.map((p, i) => (
          <div
            key={p.harf}
            title={`${p.harf}: ${p.alt}–${p.ust}`}
            style={{ width: `${p.ust - p.alt + 1}%` }}
            className={`flex items-center justify-center border-r border-white font-medium ${
              i === 0 ? 'bg-red-100 text-red-800' : sartli.includes(p.harf) ? 'bg-amber-100 text-amber-900' : 'bg-green-100 text-green-900'
            }`}
          >
            {p.harf}
          </div>
        ))}
        {Number.isFinite(gecme) && gecme >= 0 && gecme <= 100 && (
          <div className="absolute inset-y-0 w-0.5 bg-gray-900" style={{ left: `${gecme}%` }} title={`Geçme eşiği ${gecme}`} />
        )}
      </div>
      <div className="mt-1 flex justify-between text-[10px] text-gray-400">
        <span>0</span>
        <span>50</span>
        <span>100</span>
      </div>
      <div className="mt-1 flex flex-wrap gap-3 text-xs text-gray-500">
        <span>
          <span className="mr-1 inline-block h-2 w-2 rounded-sm bg-green-200" />
          Geçer
        </span>
        <span>
          <span className="mr-1 inline-block h-2 w-2 rounded-sm bg-amber-200" />
          Şartlı
        </span>
        <span>
          <span className="mr-1 inline-block h-2 w-2 rounded-sm bg-red-200" />
          En düşük harf
        </span>
        <span>
          <span className="mr-1 inline-block h-2 w-0.5 bg-gray-900" />
          Geçme eşiği
        </span>
      </div>
    </div>
  )
}
