import { useEffect, useState } from 'react'
import { Button } from '@/components/ui/Button'
import { degerAyristir, kalemBasligi, sayiYaz, tabloyuSuz, type Siralama, type SiralamaAnahtari } from './notYardimcilari'
import { GIRMEDI_PUANI, type EkNotKalemi, type NotDuzenleme, type NotSatiri } from './types'

type Props = {
  veri: NotDuzenleme
  secili: ReadonlySet<string>
  setSecili: (s: Set<string>) => void
  /** Hücreden çıkınca (ya da Enter) değişen değer kaydedilir; null değeri siler. */
  degerKaydet: (kalem: EkNotKalemi, ogrenciNo: string, deger: number | null) => void
  duzelt: (satir: NotSatiri) => void
  kalemDuzenle: (kalem: EkNotKalemi) => void
  islemde: boolean
}

/**
 * Not düzenleme tablosu (GEREKSINIMLER §7.4): seçim, Öğrenci No, Ad Soyad, Ham Puan, her ek not kalemi ayrı sütun,
 * Düzeltilmiş Puan, Harf Notu (yönetmeliğin harf şeması). Sıralanabilir ve aranabilir; kalem değerleri hücrede düzenlenir. Çoktan seçmeli ve açık uçlu sınavda ortaktır.
 */
export function NotDuzenlemeTablosu({ veri, secili, setSecili, degerKaydet, duzelt, kalemDuzenle, islemde }: Props) {
  const [arama, setArama] = useState('')
  const [siralama, setSiralama] = useState<Siralama>({ anahtar: 'no', artan: true })
  const gorunen = tabloyuSuz(veri.ogrenciler, arama, siralama)
  const hepsiSecili = gorunen.length > 0 && gorunen.every((s) => secili.has(s.ogrenciNo))

  const sec = (no: string) => {
    const yeni = new Set(secili)
    if (yeni.has(no)) yeni.delete(no)
    else yeni.add(no)
    setSecili(yeni)
  }
  const hepsiniSec = () => {
    const yeni = new Set(secili)
    for (const s of gorunen) {
      if (hepsiSecili) yeni.delete(s.ogrenciNo)
      else yeni.add(s.ogrenciNo)
    }
    setSecili(yeni)
  }

  const baslik = (anahtar: SiralamaAnahtari, etiket: string, sinif = '') => (
    <th className={`px-2 py-2 font-medium ${sinif}`} aria-sort={siralama.anahtar === anahtar ? (siralama.artan ? 'ascending' : 'descending') : undefined}>
      <button
        type="button"
        className="inline-flex items-center gap-1 hover:text-gray-900"
        onClick={() => setSiralama((s) => ({ anahtar, artan: s.anahtar === anahtar ? !s.artan : anahtar === 'no' || anahtar === 'ad' }))}
      >
        {etiket}
        <span className="text-[10px] text-gray-400">{siralama.anahtar === anahtar ? (siralama.artan ? '▲' : '▼') : '↕'}</span>
      </button>
    </th>
  )

  return (
    <div className="space-y-2">
      <div className="flex flex-wrap items-center gap-2">
        <input
          type="search"
          value={arama}
          onChange={(e) => setArama(e.target.value)}
          placeholder="Numara ya da ad ile ara"
          aria-label="Öğrenci ara"
          className="w-full max-w-xs rounded-md border border-gray-300 px-2 py-1.5 text-sm"
        />
        <span className="text-xs text-gray-500">
          {gorunen.length} / {veri.ogrenciler.length} öğrenci · {secili.size} seçili
        </span>
      </div>
      <div className="max-h-[70vh] overflow-auto rounded-md border border-gray-200">
        <table className="w-full min-w-max text-sm">
          <thead className="sticky top-0 z-10 bg-gray-50 text-left text-xs text-gray-600 shadow-sm">
            <tr>
              <th className="w-8 px-2 py-2">
                <input type="checkbox" checked={hepsiSecili} onChange={hepsiniSec} aria-label="Görünen tüm öğrencileri seç" />
              </th>
              {baslik('no', 'Öğrenci No')}
              {baslik('ad', 'Ad Soyad')}
              {baslik('ham', 'Ham Puan', 'text-right')}
              {veri.kalemler.map((k) => (
                <th key={k.id} className="px-2 py-2 font-medium">
                  <div className="flex items-center gap-1">
                    <button
                      type="button"
                      className="inline-flex items-center gap-1 hover:text-gray-900"
                      onClick={() =>
                        setSiralama((s) => ({ anahtar: `kalem:${k.id}`, artan: s.anahtar === `kalem:${k.id}` ? !s.artan : false }))
                      }
                    >
                      {kalemBasligi(k)}
                      <span className="text-[10px] text-gray-400">
                        {siralama.anahtar === `kalem:${k.id}` ? (siralama.artan ? '▲' : '▼') : '↕'}
                      </span>
                    </button>
                    <button
                      type="button"
                      onClick={() => kalemDuzenle(k)}
                      className="rounded px-1 text-gray-400 hover:bg-gray-200 hover:text-gray-700"
                      aria-label={`${k.ad} kalemini düzenle`}
                      title="Kalemi düzenle"
                    >
                      ✎
                    </button>
                  </div>
                </th>
              ))}
              {baslik('duzeltilmis', 'Düzeltilmiş Puan', 'text-right')}
              <th className="px-2 py-2 text-center font-medium" title={`Harf notu şeması: ${veri.harfSemasi.ad} (sürüm ${veri.harfSemasi.surum})`}>
                Harf Notu
              </th>
              <th className="px-2 py-2" />
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-100">
            {gorunen.length === 0 && (
              <tr>
                <td colSpan={veri.kalemler.length + 7} className="px-3 py-6 text-center text-gray-500">
                  Gösterilecek öğrenci yok.
                </td>
              </tr>
            )}
            {gorunen.map((s) => {
              const girdi = s.girdi
              return (
                <tr key={s.ogrenciNo} className={`${secili.has(s.ogrenciNo) ? 'bg-vurgu-50' : ''} ${girdi ? '' : 'text-gray-500'}`}>
                  <td className="px-2 py-1">
                    <input type="checkbox" checked={secili.has(s.ogrenciNo)} onChange={() => sec(s.ogrenciNo)} aria-label={`${s.ogrenciNo} seç`} />
                  </td>
                  <td className="px-2 py-1 font-mono">{s.ogrenciNo}</td>
                  <td className="px-2 py-1">
                    {s.adSoyad}
                    {!girdi && <span className="ml-2 rounded bg-gray-100 px-1.5 py-0.5 text-[11px] text-gray-600">Girmedi</span>}
                    {s.elleGirdi && (
                      <span
                        className="ml-2 rounded bg-blue-100 px-1.5 py-0.5 text-[11px] text-blue-800"
                        title="Optik kaydı yok; puan elle girildi, sınava girmiş sayılır."
                      >
                        Elle girildi
                      </span>
                    )}
                  </td>
                  <td className="px-2 py-1 text-right tabular-nums">
                    {girdi && s.hamPuan !== GIRMEDI_PUANI ? (
                      <PuanHucresi puan={s.hamPuan} elle={s.hamElle} hesaplanan={s.hesaplananHam} degisti={s.hamDegisti} />
                    ) : (
                      '–'
                    )}
                  </td>
                  {veri.kalemler.map((k) => (
                    <td key={k.id} className="px-2 py-1">
                      <DegerHucresi
                        kalem={k}
                        deger={s.kalemler[k.id] ?? null}
                        etiket={`${s.ogrenciNo} – ${k.ad}`}
                        kaydet={(d) => degerKaydet(k, s.ogrenciNo, d)}
                        pasif={islemde}
                        uygulanmaz={!girdi}
                      />
                    </td>
                  ))}
                  <td className="px-2 py-1 text-right font-semibold tabular-nums">
                    {girdi ? (
                      <PuanHucresi puan={s.duzeltilmisPuan} elle={s.duzeltilmisElle} hesaplanan={s.hesaplananDuzeltilmis} degisti={s.duzeltilmisDegisti} />
                    ) : (
                      '–'
                    )}
                  </td>
                  <td className="px-2 py-1 text-center font-medium">{s.harf ?? '–'}</td>
                  <td className="px-2 py-1 text-right">
                    <Button
                      varyant="hayalet"
                      boyut="kucuk"
                      onClick={() => duzelt(s)}
                      title={girdi ? undefined : 'Optik kağıdı okunamadı ya da kaybolduysa puanını girin.'}
                    >
                      {girdi ? 'Düzelt' : 'Puan Gir'}
                    </Button>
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

function PuanHucresi({ puan, elle, hesaplanan, degisti }: { puan: number; elle: boolean; hesaplanan: number; degisti: boolean }) {
  const hesaplananMetni = hesaplanan === GIRMEDI_PUANI ? 'yok (optik kaydı yok)' : sayiYaz(hesaplanan)
  return (
    <span className="inline-flex items-center justify-end gap-1">
      {degisti && (
        <span className="text-vurgu-600" title={`Elle düzeltmeden sonra hesaplanan puan değişti; şimdi hesaplanan: ${sayiYaz(hesaplanan)}`}>
          ⚠
        </span>
      )}
      {elle && (
        <span className="rounded bg-blue-100 px-1 text-[10px] font-medium text-blue-800" title={`Elle girildi. Hesaplanan: ${hesaplananMetni}`}>
          elle
        </span>
      )}
      {sayiYaz(puan)}
    </span>
  )
}

type DegerHucresiProps = {
  kalem: EkNotKalemi
  deger: number | null
  etiket: string
  kaydet: (deger: number | null) => void
  pasif: boolean
  uygulanmaz: boolean
}

/** Kalem değeri: odaktan çıkınca ya da Enter'da, değiştiyse kaydedilir; Esc geri alır. */
function DegerHucresi({ kalem, deger, etiket, kaydet, pasif, uygulanmaz }: DegerHucresiProps) {
  const sunucudaki = deger === null ? '' : sayiYaz(deger)
  const [metin, setMetin] = useState(sunucudaki)
  const [hata, setHata] = useState<string | null>(null)

  useEffect(() => {
    setMetin(sunucudaki)
    setHata(null)
  }, [sunucudaki])

  const bitir = () => {
    const sonuc = degerAyristir(metin, kalem.degerEnAz, kalem.degerEnFazla)
    if ('hata' in sonuc) {
      setHata(sonuc.hata)
      return
    }
    setHata(null)
    if (sonuc.deger !== deger) kaydet(sonuc.deger)
  }

  return (
    <input
      value={metin}
      onChange={(e) => setMetin(e.target.value)}
      onBlur={bitir}
      onKeyDown={(e) => {
        if (e.key === 'Enter') e.currentTarget.blur()
        if (e.key === 'Escape') {
          setMetin(sunucudaki)
          setHata(null)
        }
      }}
      disabled={pasif}
      inputMode="decimal"
      aria-label={etiket}
      aria-invalid={hata ? true : undefined}
      title={hata ?? (uygulanmaz ? 'Öğrenci sınava girmedi: değer saklanır ama nota uygulanmaz.' : undefined)}
      className={`w-20 rounded border px-1.5 py-0.5 text-right tabular-nums ${
        hata ? 'border-red-400 bg-red-50' : 'border-gray-200 focus:border-vurgu-500'
      } ${uygulanmaz ? 'bg-gray-50 text-gray-400' : ''}`}
    />
  )
}
