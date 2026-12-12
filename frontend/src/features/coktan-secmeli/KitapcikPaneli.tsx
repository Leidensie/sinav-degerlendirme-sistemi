import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import type { SinavTuru } from '@/features/dersler/types'
import { KitapciktanOku } from '@/features/yapay-zeka/KitapciktanOku'
import { kitapciguGuncelle, puanBicimi, puanToplami, sikDegistir } from './anahtarFormu'
import { ayristir, optiktenAl, uzunlukUyarisi, yaz } from './anahtarMetni'
import { aramayaUyar } from './eslestirmeYardimcilari'
import type { AnahtarFormu, KitapcikAnahtari, OptikSatiri } from './types'

type Props = {
  s: { dersId: string; tur: SinavTuru }
  form: AnahtarFormu
  kitapcik: KitapcikAnahtari
  satirlar: OptikSatiri[]
  degistir: (f: AnahtarFormu) => void
}

type Sekme = 'optik' | 'sik' | 'metin' | 'kitapcik'

const SEKMELER: { id: Sekme; ad: string }[] = [
  { id: 'optik', ad: 'Optikten Seç' },
  { id: 'sik', ad: 'Şık Şık İşaretle' },
  { id: 'metin', ad: 'Metin Olarak Yapıştır' },
  { id: 'kitapcik', ad: 'Soru Kitapçığından (Yapay Zeka)' },
]

/**
 * Bir kitapçığın anahtarı. Dört giriş yolu (biri yapay zekayla soru kitapçığından) aynı veriyi düzenler; biri değişince diğerleri güncellenir.
 * Anahtar tamamsa panel kapalı (özet) açılır, "Düzenle" ile yeniden açılır.
 */
export function KitapcikPaneli({ s, form, kitapcik, satirlar, degistir }: Props) {
  const girilen = kitapcik.cevaplar.filter((c) => c.length > 0).length
  const tamam = girilen === form.soruSayisi
  const [acik, setAcik] = useState(!tamam)
  const [sekme, setSekme] = useState<Sekme>(kitapcik.kaynakSatirNo !== null || !tamam ? 'optik' : 'metin')
  const guncelle = (d: Partial<KitapcikAnahtari>) => degistir(kitapciguGuncelle(form, kitapcik.kitapcik, d))
  const kaynak = satirlar.find((s) => s.satirNo === kitapcik.kaynakSatirNo)
  const toplam = puanToplami(kitapcik.puanlar)
  const toplamTutmuyor = !form.dinamikPuan && Math.abs(toplam - form.maksPuan) > 1e-9

  return (
    <Card className="space-y-3">
      <div className="flex flex-wrap items-center gap-3">
        <h2 className="font-semibold">{kitapcik.kitapcik} Kitapçığı</h2>
        <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${tamam ? 'bg-green-100 text-green-800' : 'bg-gray-100 text-gray-600'}`}>
          {girilen}/{form.soruSayisi} soru
        </span>
        {kaynak && (
          <span className="text-xs text-gray-500">
            Optikten: {kaynak.satirNo}. satır (
            {kaynak.anahtarSatiri ? 'cevap anahtarı satırı' : `${kaynak.ogrenciNo} ${kaynak.adSoyad}`}) — bu satır öğrenci sayılmaz
          </span>
        )}
        {toplamTutmuyor && (
          <span className="text-xs font-medium text-red-600">
            Puan toplamı {puanBicimi(toplam)} / {puanBicimi(form.maksPuan)}
          </span>
        )}
        {!acik && (
          <Button varyant="ikincil" boyut="kucuk" className="ml-auto" onClick={() => setAcik(true)}>
            Düzenle
          </Button>
        )}
      </div>

      {!acik ? (
        <p className="break-all font-mono text-sm tracking-wider text-gray-700">{yaz(kitapcik.cevaplar)}</p>
      ) : (
        <>
          <div role="tablist" className="flex gap-1 border-b border-gray-200">
            {SEKMELER.map((t) => (
              <button
                key={t.id}
                type="button"
                role="tab"
                aria-selected={sekme === t.id}
                onClick={() => setSekme(t.id)}
                className={`-mb-px border-b-2 px-3 py-2 text-sm ${
                  sekme === t.id ? 'border-vurgu-500 font-medium text-gray-900' : 'border-transparent text-gray-500 hover:text-gray-700'
                }`}
              >
                {t.ad}
              </button>
            ))}
          </div>
          {sekme === 'optik' && <OptiktenSec form={form} kitapcik={kitapcik} satirlar={satirlar} guncelle={guncelle} />}
          {sekme === 'sik' && <SikIsaretleme form={form} kitapcik={kitapcik} guncelle={guncelle} />}
          {sekme === 'metin' && <MetinGirisi form={form} kitapcik={kitapcik} guncelle={guncelle} />}
          {sekme === 'kitapcik' && <KitapciktanOku s={s} form={form} kitapcik={kitapcik} degistir={degistir} />}
          <div className="flex justify-end">
            <Button varyant="ikincil" boyut="kucuk" onClick={() => setAcik(false)}>
              Paneli Kapat
            </Button>
          </div>
        </>
      )}
    </Card>
  )
}

type AltProps = { form: AnahtarFormu; kitapcik: KitapcikAnahtari; guncelle: (d: Partial<KitapcikAnahtari>) => void }

const boyutla = (cevaplar: string[], n: number) => Array.from({ length: n }, (_, i) => cevaplar[i] ?? '')

/** Optik dosyasının satırlarından biri anahtar olur ve öğrenci listesinden çıkarılır (otomatik tanıma yok, hoca seçer). */
function OptiktenSec({ form, kitapcik, satirlar, guncelle }: AltProps & { satirlar: OptikSatiri[] }) {
  const [arama, setArama] = useState('')
  const baskaKitapcigin = new Map(
    form.kitapciklar.filter((k) => k.kitapcik !== kitapcik.kitapcik && k.kaynakSatirNo !== null).map((k) => [k.kaynakSatirNo, k.kitapcik]),
  )
  const gorunen = satirlar.filter((s) => aramayaUyar(s, arama))

  return (
    <div className="space-y-2">
      <div className="flex flex-wrap items-center gap-2">
        <input
          type="search"
          value={arama}
          onChange={(e) => setArama(e.target.value)}
          placeholder="Numara ya da ad ile ara"
          className="w-64 rounded-md border border-gray-300 px-3 py-1.5 text-sm"
        />
        <span className="text-xs text-gray-500">Cevap anahtarının bulunduğu satırı seçin.</span>
        {kitapcik.kaynakSatirNo !== null && (
          <Button varyant="hayalet" boyut="kucuk" className="ml-auto" onClick={() => guncelle({ kaynakSatirNo: null })}>
            Satır seçimini kaldır
          </Button>
        )}
      </div>
      <div className="max-h-72 overflow-auto rounded-md border border-gray-200">
        <table className="w-full text-sm">
          <thead className="sticky top-0 bg-gray-50 text-left text-xs text-gray-500">
            <tr>
              <th className="px-2 py-1.5">Satır</th>
              <th className="px-2 py-1.5">Numara</th>
              <th className="px-2 py-1.5">Ad Soyad</th>
              <th className="px-2 py-1.5">Kitapçık</th>
              <th className="px-2 py-1.5">Cevaplar</th>
              <th className="px-2 py-1.5" />
            </tr>
          </thead>
          <tbody>
            {gorunen.map((s) => {
              const secili = s.satirNo === kitapcik.kaynakSatirNo
              const diger = baskaKitapcigin.get(s.satirNo)
              return (
                <tr key={s.satirNo} className={`border-t border-gray-100 ${secili ? 'bg-vurgu-50' : ''}`}>
                  <td className="px-2 py-1 text-gray-500">{s.satirNo}</td>
                  <td className="px-2 py-1 font-mono">{s.ogrenciNo}</td>
                  <td className="px-2 py-1">
                    {s.anahtarSatiri ? (
                      <span className="rounded bg-vurgu-100 px-1.5 py-0.5 text-xs text-gray-700">Cevap anahtarı</span>
                    ) : (
                      s.adSoyad
                    )}
                  </td>
                  <td className="px-2 py-1">{s.kitapcik ?? '–'}</td>
                  <td className="max-w-48 truncate px-2 py-1 font-mono text-xs text-gray-600">{s.cevaplar}</td>
                  <td className="px-2 py-1 text-right">
                    {secili ? (
                      <span className="text-xs font-medium text-green-700">Seçili</span>
                    ) : diger ? (
                      <span className="text-xs text-gray-400">{diger} kitapçığı</span>
                    ) : (
                      <Button
                        varyant="ikincil"
                        boyut="kucuk"
                        onClick={() => guncelle({ kaynakSatirNo: s.satirNo, cevaplar: boyutla(optiktenAl(s.cevaplar), form.soruSayisi) })}
                      >
                        Seç
                      </Button>
                    )}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </div>
  )
}

/** Her soru için A–E düğmeleri; çoklu doğru açıksa birden fazla şık seçilebilir. Elle puanda soru başına puan. */
function SikIsaretleme({ form, kitapcik, guncelle }: AltProps) {
  const sikSec = (i: number, sik: string) =>
    guncelle({ cevaplar: kitapcik.cevaplar.map((c, j) => (j === i ? sikDegistir(c, sik, form.cokluDogru) : c)) })
  const puanGir = (i: number, deger: string) => {
    const p = Number(deger.replace(',', '.'))
    if (deger.trim() !== '' && Number.isFinite(p)) guncelle({ puanlar: kitapcik.puanlar.map((x, j) => (j === i ? p : x)) })
  }
  return (
    <div className="grid gap-x-6 gap-y-1.5 sm:grid-cols-2 xl:grid-cols-3">
      {kitapcik.cevaplar.map((cevap, i) => (
        <div key={i} className="flex items-center gap-1.5">
          <span className={`w-8 text-right text-sm tabular-nums ${cevap ? 'text-gray-600' : 'font-semibold text-red-600'}`}>{i + 1}.</span>
          {'ABCDE'.split('').map((sik) => {
            const secili = cevap.includes(sik)
            return (
              <button
                key={sik}
                type="button"
                aria-pressed={secili}
                aria-label={`${i + 1}. soru ${sik}`}
                onClick={() => sikSec(i, sik)}
                className={`h-7 w-7 rounded-full border text-xs font-semibold transition-colors ${
                  secili ? 'border-vurgu-600 bg-vurgu-500 text-gray-900' : 'border-gray-300 bg-white text-gray-600 hover:border-vurgu-500'
                }`}
              >
                {sik}
              </button>
            )
          })}
          {form.dinamikPuan ? (
            <span className="ml-1 text-xs text-gray-400">{puanBicimi(kitapcik.puanlar[i] ?? 0)} p</span>
          ) : (
            <input
              type="number"
              min={0}
              step={0.01}
              defaultValue={kitapcik.puanlar[i]}
              onChange={(e) => puanGir(i, e.target.value)}
              aria-label={`${i + 1}. soru puanı`}
              className="ml-1 w-16 rounded border border-gray-300 px-1.5 py-0.5 text-xs"
            />
          )}
        </div>
      ))}
    </div>
  )
}

/**
 * ABCDE... biçiminde tek satır. Yazılan metin hatasızsa anahtara hemen uygulanır (eksik sorular boş, fazlası atılır);
 * hatalıysa uygulanmaz ve hata gösterilir. Diğer yollardan yapılan değişiklikler metne yansır.
 */
function MetinGirisi({ form, kitapcik, guncelle }: AltProps) {
  const [taslak, setTaslak] = useState<string | null>(null)
  const metin = taslak ?? yaz(kitapcik.cevaplar)
  const sonuc = ayristir(metin, form.cokluDogru)
  const uzunluk = sonuc.hatalar.length === 0 ? uzunlukUyarisi(sonuc.cevaplar.length, form.soruSayisi) : null

  return (
    <div className="space-y-2">
      <input
        type="text"
        value={metin}
        spellCheck={false}
        onChange={(e) => {
          setTaslak(e.target.value)
          const s = ayristir(e.target.value, form.cokluDogru)
          if (s.hatalar.length === 0) guncelle({ cevaplar: boyutla(s.cevaplar, form.soruSayisi) })
        }}
        onBlur={() => sonuc.hatalar.length === 0 && setTaslak(null)}
        placeholder="ABCDEEDCDE..."
        className="w-full rounded-md border border-gray-300 px-3 py-2 font-mono text-sm tracking-wider"
        aria-label={`${kitapcik.kitapcik} kitapçığı cevap anahtarı metni`}
      />
      <p className="text-xs text-gray-500">
        Çoklu doğru için köşeli parantez: <code>AB[CD]E</code> (3. soru C veya D). Boş geçilecek soru için <code>-</code>.
      </p>
      {sonuc.hatalar.length > 0 && (
        <ul className="list-disc space-y-0.5 pl-5 text-sm text-red-600">
          {sonuc.hatalar.map((h) => (
            <li key={h}>{h}</li>
          ))}
        </ul>
      )}
      {uzunluk && <p className="text-sm text-vurgu-600">{uzunluk}</p>}
    </div>
  )
}
