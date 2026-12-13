import { useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { IndirDugmesi } from '@/components/ui/IndirDugmesi'
import { OnayModali } from '@/components/ui/OnayModali'
import { Uyari } from '@/components/ui/Uyari'
import { donemAdi, ogretimTuruAdi } from '@/features/dersler/etiketler'
import { useBolumDersleri } from './api'
import {
  type AktarimOnizlemesi,
  type AktarimSonucu,
  type DegisiklikDurumu,
  type DurumSayilari,
  useAktarimOnizle,
  useAktarimSablonuIndir,
  useAktarimUygula,
} from './aktarimApi'
import { base64Indir, DURUM_ETIKETLERI, DURUM_ROZETLERI, onayOzeti, rolAdi, rollerMetni, uygulanacak } from './aktarimYardimcilari'

type Bolum = 'dersler' | 'ciktilar' | 'personel' | 'atamalar'

const BOLUM_ADLARI: Record<Bolum, string> = {
  dersler: 'Dersler',
  ciktilar: 'Öğrenme Çıktıları',
  personel: 'Personel',
  atamalar: 'Ders Atamaları',
}

/**
 * Bölüm başkanı › Bologna'dan Ders Verisi Aktar (GEREKSINIMLER-v2 §7): şablon indirme, dosya yükleme, sistemle karşılaştırma
 * (yeni / değişen / aynı / kaynakta yok), onayla uygulama ve tek seferlik geçici şifre listesi.
 */
export function DersAktarimiSayfasi() {
  const bilgi = useBilgiKutusu('bolumAktarim')
  const dersler = useBolumDersleri(null)
  const sablonIndir = useAktarimSablonuIndir()
  const onizle = useAktarimOnizle()
  const uygula = useAktarimUygula()
  const [dosya, setDosya] = useState<File | null>(null)
  const [secilenYil, setSecilenYil] = useState<string | null>(null)
  const [onizleme, setOnizleme] = useState<AktarimOnizlemesi | null>(null)
  const [sonuc, setSonuc] = useState<AktarimSonucu | null>(null)
  const [onayAcik, setOnayAcik] = useState(false)
  const [sekme, setSekme] = useState<Bolum>('dersler')
  const [yalnizDegisen, setYalnizDegisen] = useState(false)

  const yil = secilenYil ?? dersler.data?.yil ?? ''
  const yillar = dersler.data ? [...new Set([...dersler.data.acikDonemler.map((d) => d.yil), ...dersler.data.yillar])].sort().reverse() : []

  const sifirla = () => {
    setOnizleme(null)
    setSonuc(null)
    onizle.reset()
    uygula.reset()
  }

  const onizlemeIste = () => {
    if (!dosya || !yil) return
    setSonuc(null)
    onizle.mutate({ dosya, yil }, { onSuccess: (o) => setOnizleme(o) })
  }

  const uygulamayiOnayla = () => {
    if (!dosya || !onizleme) return
    uygula.mutate(
      { dosya, yil: onizleme.yil, parmakIzi: onizleme.parmakIzi },
      {
        onSuccess: (s) => {
          setSonuc(s)
          setOnayAcik(false)
          setOnizleme(null)
        },
      },
    )
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center gap-3">
        <div className="mr-auto">
          <Link to="/bolum/dersler" className="text-sm text-gray-500 hover:text-gray-700">
            ← Bölüm Dersleri
          </Link>
          <div className="flex items-center gap-2">
            <h1 className="text-xl font-semibold">Bologna'dan Ders Verisi Aktar</h1>
            <BilgiDugmesi bilgi={bilgi} />
          </div>
        </div>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <Card>
        <div className="grid gap-5 md:grid-cols-[1fr_auto]">
          <div className="space-y-4">
            <div>
              <h2 className="font-semibold">1. Şablonu doldurun</h2>
              <p className="text-sm text-gray-600">
                Boş şablonda Dersler, ÖğrenmeÇıktıları, Personel ve DersAtamaları sayfaları ve her sütunun açıklaması vardır.
              </p>
            </div>
            <div>
              <h2 className="font-semibold">2. Dosyayı yükleyip önizleyin</h2>
              <div className="mt-2 flex flex-wrap items-end gap-3">
                <label className="flex flex-col gap-1 text-sm text-gray-600">
                  Akademik Yıl
                  <select
                    value={yil}
                    onChange={(e) => {
                      setSecilenYil(e.target.value)
                      sifirla()
                    }}
                    className="rounded-md border border-gray-300 bg-white px-3 py-2 text-sm font-medium text-gray-900 shadow-xs outline-none focus:border-vurgu-500 focus:ring-2 focus:ring-vurgu-100"
                  >
                    {yillar.map((y) => (
                      <option key={y} value={y}>
                        {y}
                      </option>
                    ))}
                  </select>
                </label>
                <label className="flex flex-col gap-1 text-sm text-gray-600">
                  Ders verisi dosyası (.xlsx)
                  <input
                    type="file"
                    accept=".xlsx,.xls"
                    onChange={(e) => {
                      setDosya(e.target.files?.[0] ?? null)
                      sifirla()
                    }}
                    className="text-sm file:mr-3 file:rounded-md file:border-0 file:bg-gray-100 file:px-3 file:py-2 file:text-sm file:font-medium hover:file:bg-gray-200"
                  />
                </label>
                <Button onClick={onizlemeIste} disabled={!dosya || !yil} yukleniyor={onizle.isPending}>
                  Önizle
                </Button>
              </div>
            </div>
          </div>
          <div>
            <IndirDugmesi varyant="ikincil" indir={sablonIndir}>
              Boş Şablonu İndir
            </IndirDugmesi>
          </div>
        </div>
        {onizle.isError && (
          <div className="mt-4">
            <Uyari tur="hata">{onizle.error.message}</Uyari>
          </div>
        )}
      </Card>

      {sonuc && <SonucKarti sonuc={sonuc} />}

      {onizleme && (
        <>
          <Card>
            <div className="flex flex-wrap items-start gap-3">
              <div className="mr-auto">
                <h2 className="font-semibold">3. Karşılaştırmayı kontrol edin</h2>
                <p className="text-sm text-gray-600">
                  {onizleme.dosyaAdi} · {onizleme.kaynak} · {onizleme.yil}. Hiçbir şey silinmez, "Kaynakta yok" satırları yalnız bilgi içindir.
                </p>
              </div>
              <Button onClick={() => setOnayAcik(true)} disabled={!onizleme.uygulanabilir}>
                Onayla ve Uygula
              </Button>
            </div>

            <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
              {(Object.keys(BOLUM_ADLARI) as Bolum[]).map((b) => (
                <SayiKarti key={b} baslik={BOLUM_ADLARI[b]} sayilar={onizleme.sayilar[b]} secili={sekme === b} sec={() => setSekme(b)} />
              ))}
            </div>

            <div className="mt-4 space-y-2">
              {onizleme.hatalar.length > 0 && (
                <Uyari tur="hata">
                  <p className="font-medium">
                    Dosyada {onizleme.hatalar.length} hata var. Düzeltip dosyayı yeniden yükleyin, hatalar giderilmeden aktarım uygulanamaz.
                  </p>
                  <ul className="mt-1 list-inside list-disc">
                    {onizleme.hatalar.slice(0, 50).map((h, i) => (
                      <li key={i}>
                        {h.sayfa}
                        {h.satir > 0 && `, ${h.satir}. satır`}: {h.mesaj}
                      </li>
                    ))}
                  </ul>
                </Uyari>
              )}
              {onizleme.uyarilar.map((u) => (
                <Uyari key={u} tur="uyari">
                  {u}
                </Uyari>
              ))}
              {onizleme.hatalar.length === 0 && !onizleme.uygulanabilir && (
                <Uyari tur="bilgi">Uygulanacak bir değişiklik yok, sistem dosyadaki verilerle aynı.</Uyari>
              )}
            </div>
          </Card>

          <Card dolgusuz>
            <div className="flex flex-wrap items-center gap-2 border-b border-gray-100 px-4 py-3">
              <h3 className="mr-auto font-semibold">{BOLUM_ADLARI[sekme]}</h3>
              <label className="flex items-center gap-1.5 text-sm text-gray-600">
                <input type="checkbox" checked={yalnizDegisen} onChange={(e) => setYalnizDegisen(e.target.checked)} />
                Yalnız yeni ve değişenler
              </label>
            </div>
            <div className="max-h-[32rem] overflow-auto">
              <Tablo onizleme={onizleme} sekme={sekme} yalnizDegisen={yalnizDegisen} />
            </div>
          </Card>

          <OnayModali
            acik={onayAcik}
            baslik="Ders verisi uygulansın mı?"
            onayMetni="Uygula"
            tehlikeli={false}
            kapat={() => setOnayAcik(false)}
            onayla={uygulamayiOnayla}
            yukleniyor={uygula.isPending}
            hata={uygula.isError ? uygula.error.message : null}
          >
            <ul className="list-inside list-disc text-sm text-gray-700">
              {onayOzeti(onizleme).map((s) => (
                <li key={s}>{s}</li>
              ))}
            </ul>
            {onizleme.sayilar.personel.yeni > 0 && (
              <p className="mt-3 text-sm text-gray-600">
                Açılan hesapların geçici şifreleri bir sonraki ekranda yalnız bir kez indirilebilir.
              </p>
            )}
          </OnayModali>
        </>
      )}
    </div>
  )
}

function SayiKarti({ baslik, sayilar, secili, sec }: { baslik: string; sayilar: DurumSayilari; secili: boolean; sec: () => void }) {
  const parcalar: [DegisiklikDurumu, number][] = [
    ['Yeni', sayilar.yeni],
    ['Degisen', sayilar.degisen],
    ['Ayni', sayilar.ayni],
    ['KaynaktaYok', sayilar.kaynaktaYok],
    ['Atlandi', sayilar.atlandi],
  ]
  return (
    <button
      type="button"
      onClick={sec}
      className={`rounded-md border p-3 text-left transition ${secili ? 'border-vurgu-500 ring-2 ring-vurgu-100' : 'border-gray-200 hover:border-gray-300'}`}
    >
      <div className="text-sm font-semibold">{baslik}</div>
      <div className="mt-2 flex flex-wrap gap-1">
        {parcalar
          .filter(([, n]) => n > 0)
          .map(([d, n]) => (
            <Rozet key={d} durum={d}>
              {n} {DURUM_ETIKETLERI[d].toLocaleLowerCase('tr')}
            </Rozet>
          ))}
        {uygulanacak(sayilar) === 0 && sayilar.ayni + sayilar.kaynaktaYok + sayilar.atlandi === 0 && <span className="text-xs text-gray-400">Kayıt yok</span>}
      </div>
    </button>
  )
}

function Rozet({ durum, children }: { durum: DegisiklikDurumu; children?: ReactNode }) {
  return <span className={`inline-block rounded px-1.5 py-0.5 text-xs font-medium whitespace-nowrap ${DURUM_ROZETLERI[durum]}`}>{children ?? DURUM_ETIKETLERI[durum]}</span>
}

const th = 'px-3 py-2 text-left text-xs font-medium text-gray-500 uppercase'
const td = 'px-3 py-2 align-top'

function Tablo({ onizleme, sekme, yalnizDegisen }: { onizleme: AktarimOnizlemesi; sekme: Bolum; yalnizDegisen: boolean }) {
  const goster = (d: DegisiklikDurumu) => !yalnizDegisen || d === 'Yeni' || d === 'Degisen'
  const bos = <p className="p-6 text-center text-sm text-gray-500">Gösterilecek satır yok.</p>

  if (sekme === 'dersler') {
    const satirlar = onizleme.dersler.filter((d) => goster(d.durum))
    if (satirlar.length === 0) return bos
    return (
      <table className="min-w-full text-sm">
        <thead className="sticky top-0 bg-gray-50">
          <tr>
            <th className={th}>Durum</th>
            <th className={th}>Ders</th>
            <th className={th}>Dönem</th>
            <th className={th}>Sınıf</th>
            <th className={th}>Tür</th>
            <th className={th}>Kredi / AKTS</th>
            <th className={th}>Ayrıntı</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-100">
          {satirlar.map((d) => (
            <tr key={`${d.kod}-${d.donem}`}>
              <td className={td}>
                <Rozet durum={d.durum} />
              </td>
              <td className={td}>
                <span className="font-medium text-vurgu-600">{d.kod}</span> · {d.ad}
              </td>
              <td className={td}>{donemAdi[d.donem]}</td>
              <td className={td}>{d.sinif ?? '–'}</td>
              <td className={td}>{d.ogretimTuru ? ogretimTuruAdi[d.ogretimTuru] : '–'}</td>
              <td className={`${td} tabular-nums`}>
                {d.kredi ?? '–'} / {d.akts ?? '–'}
              </td>
              <td className={`${td} text-xs text-gray-600`}>
                {[...d.farklar, d.not].filter(Boolean).map((f) => (
                  <div key={f}>{f}</div>
                ))}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    )
  }

  if (sekme === 'ciktilar') {
    const satirlar = onizleme.ciktilar.filter((c) => goster(c.durum))
    if (satirlar.length === 0) return bos
    return (
      <table className="min-w-full text-sm">
        <thead className="sticky top-0 bg-gray-50">
          <tr>
            <th className={th}>Durum</th>
            <th className={th}>Ders</th>
            <th className={th}>Sıra</th>
            <th className={th}>Öğrenme Çıktısı</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-100">
          {satirlar.map((c, i) => (
            <tr key={i}>
              <td className={td}>
                <Rozet durum={c.durum} />
              </td>
              <td className={`${td} font-medium text-vurgu-600`}>{c.dersKodu}</td>
              <td className={`${td} tabular-nums`}>{c.sira ? `ÖÇ${c.sira}` : '–'}</td>
              <td className={td}>
                {c.metin}
                {c.eskiMetin && <div className="text-xs text-gray-500 line-through">{c.eskiMetin}</div>}
                {c.durum === 'Degisen' && !c.eskiMetin && <div className="text-xs text-gray-500">Elle girilmiş aynı çıktı, Bologna sırası yazılacak.</div>}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    )
  }

  if (sekme === 'personel') {
    const satirlar = onizleme.personel.filter((p) => goster(p.durum))
    if (satirlar.length === 0) return bos
    return (
      <table className="min-w-full text-sm">
        <thead className="sticky top-0 bg-gray-50">
          <tr>
            <th className={th}>Durum</th>
            <th className={th}>Ad Soyad</th>
            <th className={th}>E-posta</th>
            <th className={th}>Personel No</th>
            <th className={th}>Rol</th>
            <th className={th}>Ayrıntı</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-100">
          {satirlar.map((p) => (
            <tr key={p.eposta}>
              <td className={td}>
                <Rozet durum={p.durum} />
              </td>
              <td className={td}>
                {p.unvan && <span className="text-gray-500">{p.unvan} </span>}
                {p.adSoyad}
              </td>
              <td className={td}>{p.eposta}</td>
              <td className={`${td} tabular-nums`}>{p.personelNo}</td>
              <td className={td}>{rollerMetni(p.ogretimElemani, p.yardimci)}</td>
              <td className={`${td} text-xs text-gray-600`}>
                {p.durum === 'Yeni' ? 'Hesap açılacak' : p.farklar.map((f) => <div key={f}>{f}</div>)}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    )
  }

  const satirlar = onizleme.atamalar.filter((a) => goster(a.durum))
  if (satirlar.length === 0) return bos
  return (
    <table className="min-w-full text-sm">
      <thead className="sticky top-0 bg-gray-50">
        <tr>
          <th className={th}>Durum</th>
          <th className={th}>Ders</th>
          <th className={th}>Kişi</th>
          <th className={th}>Rol</th>
          <th className={th}>Ayrıntı</th>
        </tr>
      </thead>
      <tbody className="divide-y divide-gray-100">
        {satirlar.map((a, i) => (
          <tr key={i}>
            <td className={td}>
              <Rozet durum={a.durum} />
            </td>
            <td className={td}>
              <span className="font-medium text-vurgu-600">{a.dersKodu}</span>
              {a.donem && <span className="text-gray-500"> · {donemAdi[a.donem]}</span>}
            </td>
            <td className={td}>
              {a.adSoyad}
              <div className="text-xs text-gray-500">{a.eposta}</div>
            </td>
            <td className={td}>{rolAdi(a.rol)}</td>
            <td className={`${td} text-xs text-gray-600`}>{a.durum === 'KaynaktaYok' ? 'Atama kaldırılmaz' : a.not}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function SonucKarti({ sonuc }: { sonuc: AktarimSonucu }) {
  const [indirildi, setIndirildi] = useState(false)
  const s = sonuc.sayilar
  return (
    <Card>
      <h2 className="font-semibold text-emerald-700">Ders verisi aktarıldı</h2>
      <p className="mt-1 text-sm text-gray-700">
        {s.dersler.yeni} ders açıldı, {s.dersler.degisen} ders güncellendi, {s.ciktilar.yeni + s.ciktilar.degisen} öğrenme çıktısı eklendi ya da
        güncellendi, {sonuc.acilanHesap} hesap açıldı, {s.atamalar.yeni} ders ataması yapıldı.
      </p>
      {sonuc.sifreListesi && sonuc.sifreListesiDosyaAdi && (
        <div className="mt-4 space-y-3">
          <Uyari tur="uyari">
            Açılan {sonuc.acilanHesap} hesabın geçici şifreleri yalnız bu listede. Sayfadan ayrılınca liste yeniden indirilemez, şifreler sunucuda
            saklanmaz. Unutulan şifre için Bölüm Kullanıcıları ekranından şifre sıfırlayabilirsiniz.
          </Uyari>
          <div className="flex flex-wrap items-center gap-3">
            <Button
              onClick={() => {
                base64Indir(sonuc.sifreListesi!, sonuc.sifreListesiDosyaAdi!)
                setIndirildi(true)
              }}
            >
              Geçici Şifre Listesini İndir
            </Button>
            {indirildi && <span className="text-sm text-emerald-700">İndirildi. Kişilere ilettikten sonra dosyayı silin.</span>}
          </div>
        </div>
      )}
      <div className="mt-4">
        <Link to="/bolum/dersler" className="text-sm font-medium text-vurgu-600 hover:underline">
          Bölüm Derslerine dön
        </Link>
      </div>
    </Card>
  )
}
