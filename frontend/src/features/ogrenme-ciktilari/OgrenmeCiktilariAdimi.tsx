import { useState, type ReactNode } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Modal } from '@/components/ui/Modal'
import { OnayModali } from '@/components/ui/OnayModali'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { donemAdi, sinavTuruAdi } from '@/features/dersler/etiketler'
import { SihirbazAltligi } from '@/features/sinav-sihirbazi/SihirbazAltligi'
import { useCiktiIslemi, useCiktiKatalogu, useKopyaKaynaklari, useOgrenmeCiktilari, type SinavRef } from './api'
import { CiktiMatrisi } from './CiktiMatrisi'
import { ciktiUyarilari, degistiMi, eklemeDenetle, metniTemizle, taslaga, yeniAnahtar, yonelmeEki } from './ciktiYardimcilari'
import type { KaynakCiktisi, KopyaKaynagi, OgrenmeCiktilari, TaslakCikti } from './types'

type Props = {
  s: SinavRef
  geri: () => void
  /** "Kaydet ve Analizi Gör" başarılı olunca. */
  analizeGit: () => void
  /** Çıktıların üstünde gösterilen, sınav türüne özgü bölüm (çoktan seçmelide kitapçık soru eşleştirmesi). */
  ustBolum?: (v: OgrenmeCiktilari) => ReactNode
}

/**
 * Adım 5 – Öğrenme çıktıları (GEREKSINIMLER §7.5, §7.6). Çoktan seçmeli ve açık uçlu sınavda ortak bileşen. Çıktılar ve matris
 * kaydedilene kadar yereldir; "Kaydet ve Analizi Gör" sınavı tamamlar.
 */
export function OgrenmeCiktilariAdimi({ s, geri, analizeGit, ustBolum }: Props) {
  const veri = useOgrenmeCiktilari(s)
  if (veri.isPending) return <SayfaYukleniyor metin="Öğrenme çıktıları yükleniyor..." />
  if (veri.isError) return <Uyari tur="hata">{veri.error.message}</Uyari>
  const v = veri.data

  if (!v.hazir) {
    return (
      <div className="space-y-4">
        <Uyari>Öğrenme çıktıları için önce not düzenleme adımında "Notları Kaydet"e basın.</Uyari>
        <SihirbazAltligi geri={geri} />
      </div>
    )
  }

  return (
    <div className="space-y-4">
      {ustBolum?.(v)}
      {v.kitapcikEslemesiTamam ? (
        <CiktiBolumu s={s} v={v} geri={geri} analizeGit={analizeGit} />
      ) : (
        <>
          <Uyari tur="uyari">Kitapçık soru eşleştirmesini kaydetmeden öğrenme çıktısı girişi açılmaz.</Uyari>
          <SihirbazAltligi geri={geri} />
        </>
      )}
    </div>
  )
}

function CiktiBolumu({ s, v, geri, analizeGit }: { s: SinavRef; v: OgrenmeCiktilari; geri: () => void; analizeGit: () => void }) {
  const islem = useCiktiIslemi(s)
  const katalog = useCiktiKatalogu(s.dersId)
  const toast = useToast()
  const [taslak, setTaslak] = useState<TaslakCikti[]>(() => v.ciktilar.map(taslaga))
  const [yeniMetin, setYeniMetin] = useState('')
  const [oneri, setOneri] = useState<KaynakCiktisi | null>(null)
  const [eklemeHatasi, setEklemeHatasi] = useState<string | null>(null)
  const [silinecek, setSilinecek] = useState<number | null>(null)
  const [getirAcik, setGetirAcik] = useState(false)
  const [kopyalaAcik, setKopyalaAcik] = useState(false)
  const [geriOnayi, setGeriOnayi] = useState(false)
  const [hata, setHata] = useState<string | null>(null)

  const degisti = degistiMi(taslak, v.ciktilar)
  const { bagsizSorular, sorusuzKodlar } = ciktiUyarilari(taslak, v.soruSayisi)
  const katalogListesi = katalog.data ?? []
  const listedekiIdler = new Set(taslak.map((c) => c.ogrenmeCiktisiId))
  const getirilebilir = katalogListesi.filter((k) => !listedekiIdler.has(k.id))

  const guncelle = (i: number, f: (c: TaslakCikti) => TaslakCikti) => setTaslak((t) => t.map((c, j) => (j === i ? f(c) : c)))
  const ekle = (c: Omit<TaslakCikti, 'anahtar'>) => setTaslak((t) => [...t, { ...c, anahtar: yeniAnahtar() }])

  const yeniEkle = () => {
    setEklemeHatasi(null)
    const metin = metniTemizle(yeniMetin)
    const sonuc = eklemeDenetle(metin, taslak, katalogListesi)
    switch (sonuc.tur) {
      case 'bos':
        setEklemeHatasi('Çıktının açıklamasını yazın.')
        return
      case 'listede':
        setEklemeHatasi(`Bu çıktı listede zaten var (${sonuc.kod}).`)
        return
      case 'katalogda':
        setOneri(sonuc.cikti)
        return
      case 'yeni':
        ekle({ ogrenmeCiktisiId: null, aciklama: metin, sorular: [] })
        setYeniMetin('')
    }
  }

  const kaydet = (sonra?: () => void) => {
    setHata(null)
    islem.mutate(
      { tur: 'kaydet', ciktilar: taslak },
      {
        onSuccess: (yeni) => {
          setTaslak(yeni.ciktilar.map(taslaga))
          if (sonra) sonra()
          else toast('Öğrenme çıktıları kaydedildi')
        },
        onError: (h) => setHata(h.message),
      },
    )
  }

  const tamamla = () => {
    const bitir = () =>
      islem.mutate(
        { tur: 'tamamla' },
        {
          onSuccess: () => {
            toast('Sınav tamamlandı')
            analizeGit()
          },
          onError: (h) => setHata(h.message),
        },
      )
    if (degisti) kaydet(bitir)
    else bitir()
  }

  return (
    <>
      {hata && <Uyari tur="hata">{hata}</Uyari>}
      <Card className="space-y-4">
        <div className="flex flex-wrap items-start gap-2">
          <div className="mr-auto">
            <h2 className="text-base font-semibold">Öğrenme Çıktıları</h2>
            <p className="mt-1 text-sm text-gray-500">
              Çıktıyı ekleyin, sonra matriste hangi sorularla ölçüldüğünü işaretleyin. Bir soru birden fazla çıktıya bağlanabilir.
            </p>
          </div>
          <Button varyant="ikincil" onClick={() => setGetirAcik(true)}>
            Öğrenme Çıktılarını Getir
          </Button>
          <Button varyant="ikincil" onClick={() => setKopyalaAcik(true)}>
            Önceki Sınavdan Kopyala
          </Button>
        </div>

        <div className="space-y-2">
          <label htmlFor="yeni-cikti" className="text-sm font-medium">
            Yeni öğrenme çıktısı
          </label>
          <div className="flex flex-col gap-2 sm:flex-row">
            <textarea
              id="yeni-cikti"
              rows={2}
              value={yeniMetin}
              onChange={(e) => {
                setYeniMetin(e.target.value)
                setOneri(null)
                setEklemeHatasi(null)
              }}
              placeholder="örn. Temel veri yapılarını açıklar ve uygun olanı seçer."
              className="min-w-0 flex-1 rounded-md border border-gray-300 px-3 py-2 text-sm"
            />
            <Button className="self-start" onClick={yeniEkle}>
              Öğrenme Çıktısı Ekle
            </Button>
          </div>
          {eklemeHatasi && <p className="text-sm text-red-600">{eklemeHatasi}</p>}
          {oneri && (
            <Uyari tur="uyari">
              <p>
                Bu metin dersin mevcut bir çıktısıyla aynı: <strong>“{oneri.aciklama}”</strong>
                {oneri.kullanimlar.length > 0 && <span className="text-gray-600"> ({oneri.kullanimlar.join(', ')})</span>}. Mevcut çıktıyı
                kullanırsanız dönem değerlendirmesinde aynı çıktı sayılır.
              </p>
              <div className="mt-2 flex flex-wrap gap-2">
                <Button
                  boyut="kucuk"
                  onClick={() => {
                    ekle({ ogrenmeCiktisiId: oneri.id, aciklama: oneri.aciklama, sorular: [] })
                    setOneri(null)
                    setYeniMetin('')
                  }}
                >
                  Mevcut Çıktıyı Kullan
                </Button>
                <Button
                  boyut="kucuk"
                  varyant="ikincil"
                  onClick={() => {
                    ekle({ ogrenmeCiktisiId: null, aciklama: metniTemizle(yeniMetin), sorular: [] })
                    setOneri(null)
                    setYeniMetin('')
                  }}
                >
                  Yeni Çıktı Olarak Ekle
                </Button>
              </div>
            </Uyari>
          )}
        </div>

        {taslak.length === 0 ? (
          <Uyari tur="uyari">Analiz için en az bir öğrenme çıktısı eklemelisiniz.</Uyari>
        ) : (
          <>
            <CiktiMatrisi
              ciktilar={taslak}
              soruSayisi={v.soruSayisi}
              soruPuanlari={v.soruPuanlari}
              sorulariDegistir={(i, sorular) => guncelle(i, (c) => ({ ...c, sorular }))}
              aciklamaDegistir={(i, aciklama) => guncelle(i, (c) => ({ ...c, aciklama: metniTemizle(aciklama) }))}
              tasi={(i, yon) =>
                setTaslak((t) => {
                  const yeni = [...t]
                  ;[yeni[i], yeni[i + yon]] = [yeni[i + yon], yeni[i]]
                  return yeni
                })
              }
              sil={setSilinecek}
            />
            {(bagsizSorular.length > 0 || sorusuzKodlar.length > 0) && (
              <Uyari tur="uyari">
                <ul className="list-inside list-disc space-y-0.5">
                  {bagsizSorular.length > 0 && (
                    <li>
                      {bagsizSorular.length} soru hiçbir çıktıya bağlı değil ({bagsizSorular.join(', ')}).
                    </li>
                  )}
                  {sorusuzKodlar.map((k) => (
                    <li key={k}>
                      {k}
                      {yonelmeEki(Number(k.slice(2)))} hiç soru bağlanmadı; başarısı hesaplanamaz.
                    </li>
                  ))}
                </ul>
                <p className="mt-1 text-xs text-gray-600">Bu uyarılar kaydetmeyi engellemez.</p>
              </Uyari>
            )}
          </>
        )}
      </Card>

      <SihirbazAltligi
        geri={() => (degisti ? setGeriOnayi(true) : geri())}
        ileri={{
          etiket: 'Kaydet ve Analizi Gör',
          tikla: tamamla,
          pasif: taslak.length === 0,
          pasifNedeni: 'En az bir öğrenme çıktısı ekleyin.',
          yukleniyor: islem.isPending && (islem.variables?.tur === 'tamamla' || islem.variables?.tur === 'kaydet'),
        }}
      />
      <div className="-mt-2 flex items-center justify-end gap-3 text-sm">
        {degisti && <span className="text-xs text-gray-500">Kaydedilmemiş değişiklikler var.</span>}
        <Button varyant="ikincil" disabled={!degisti} onClick={() => kaydet()}>
          Taslağı Kaydet
        </Button>
      </div>

      <OnayModali
        acik={silinecek !== null}
        baslik={silinecek === null ? '' : `ÖÇ${silinecek + 1} silinsin mi?`}
        onayMetni="Sil"
        kapat={() => setSilinecek(null)}
        onayla={() => {
          setTaslak((t) => t.filter((_, i) => i !== silinecek))
          setSilinecek(null)
        }}
      >
        <p>
          “{silinecek !== null ? taslak[silinecek]?.aciklama : ''}” çıktısı ve soru eşleşmeleri bu sınavdan kaldırılır. Değişiklik kaydedince
          geçerli olur.
        </p>
      </OnayModali>

      <OnayModali
        acik={geriOnayi}
        baslik="Kaydedilmemiş değişiklikler"
        onayMetni="Kaydetmeden Geri Dön"
        kapat={() => setGeriOnayi(false)}
        onayla={geri}
      >
        <p>Çıktılarda kaydetmediğiniz değişiklikler var. Geri dönerseniz bu değişiklikler kaybolur.</p>
      </OnayModali>

      <GetirModali
        acik={getirAcik}
        kapat={() => setGetirAcik(false)}
        yukleniyor={katalog.isPending}
        hata={katalog.isError ? katalog.error.message : null}
        ciktilar={getirilebilir}
        ekle={(secilenler) => {
          secilenler.forEach((k) => ekle({ ogrenmeCiktisiId: k.id, aciklama: k.aciklama, sorular: [] }))
          setGetirAcik(false)
        }}
      />

      <KopyalaModali
        s={s}
        acik={kopyalaAcik}
        kapat={() => setKopyalaAcik(false)}
        doluMu={taslak.length > 0}
        kopyala={(k) => {
          setTaslak(k.ciktilar.map((c) => ({ anahtar: yeniAnahtar(), ogrenmeCiktisiId: c.ogrenmeCiktisiId, aciklama: c.aciklama, sorular: [...c.sorular] })))
          setKopyalaAcik(false)
          toast(`${k.ciktilar.length} çıktı ve eşleştirmesi getirildi. Kaydetmeyi unutmayın.`)
        }}
      />
    </>
  )
}

type GetirProps = {
  acik: boolean
  kapat: () => void
  yukleniyor: boolean
  hata: string | null
  ciktilar: KaynakCiktisi[]
  ekle: (secilenler: KaynakCiktisi[]) => void
}

/** "Öğrenme Çıktılarını Getir": aynı ders kodunun önceki sınavlarda (bu yıl ya da geçmiş yıllar) kullanılmış çıktıları. */
function GetirModali({ acik, kapat, yukleniyor, hata, ciktilar, ekle }: GetirProps) {
  const [secili, setSecili] = useState<Set<string>>(new Set())
  const kapatVeTemizle = () => {
    setSecili(new Set())
    kapat()
  }

  return (
    <Modal
      acik={acik}
      kapat={kapatVeTemizle}
      baslik="Öğrenme Çıktılarını Getir"
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapatVeTemizle}>
            Vazgeç
          </Button>
          <Button
            disabled={secili.size === 0}
            onClick={() => {
              ekle(ciktilar.filter((c) => secili.has(c.id)))
              setSecili(new Set())
            }}
          >
            Seçilenleri Ekle ({secili.size})
          </Button>
        </>
      }
    >
      <div className="space-y-3 text-sm">
        <p className="text-gray-600">Bu dersin önceki sınavlarında kullanılan çıktılar. Getirilen çıktı aynı çıktı sayılır; metnini düzeltebilirsiniz.</p>
        {hata && <Uyari tur="hata">{hata}</Uyari>}
        {yukleniyor ? (
          <p className="text-gray-500">Yükleniyor...</p>
        ) : ciktilar.length === 0 ? (
          <Uyari>Getirilecek çıktı yok. Bu dersin daha önce çıktı girilmiş bir sınavı yok ya da hepsi listede.</Uyari>
        ) : (
          <>
            <button
              type="button"
              className="text-xs text-gray-600 hover:underline"
              onClick={() => setSecili(secili.size === ciktilar.length ? new Set() : new Set(ciktilar.map((c) => c.id)))}
            >
              {secili.size === ciktilar.length ? 'Seçimi kaldır' : 'Tümünü seç'}
            </button>
            <ul className="max-h-80 space-y-2 overflow-auto">
              {ciktilar.map((c) => (
                <li key={c.id}>
                  <label className="flex cursor-pointer gap-2 rounded-md border border-gray-200 p-2 hover:bg-gray-50">
                    <input
                      type="checkbox"
                      checked={secili.has(c.id)}
                      onChange={(e) => {
                        const yeni = new Set(secili)
                        if (e.target.checked) yeni.add(c.id)
                        else yeni.delete(c.id)
                        setSecili(yeni)
                      }}
                      className="mt-0.5"
                    />
                    <span>
                      <span className="block">{c.aciklama}</span>
                      <span className="block text-xs text-gray-500">{c.kullanimlar.join(' · ')}</span>
                    </span>
                  </label>
                </li>
              ))}
            </ul>
          </>
        )}
      </div>
    </Modal>
  )
}

type KopyalaProps = { s: SinavRef; acik: boolean; kapat: () => void; doluMu: boolean; kopyala: (k: KopyaKaynagi) => void }

/** "Önceki sınavdan kopyala": aynı dersin başka bir sınavındaki çıktılar ve eşleştirme (soru sayısı uyuyorsa). */
function KopyalaModali({ s, acik, kapat, doluMu, kopyala }: KopyalaProps) {
  const kaynaklar = useKopyaKaynaklari(s, acik)
  return (
    <Modal acik={acik} kapat={kapat} baslik="Önceki Sınavdan Kopyala">
      <div className="space-y-3 text-sm">
        <p className="text-gray-600">Seçtiğiniz sınavın çıktıları ve soru eşleştirmesi getirilir. Soru sayısı bu sınavla aynı olmalıdır.</p>
        {doluMu && <Uyari tur="uyari">Kopyalama, listedeki çıktıların yerini alır (kaydedene kadar geri alabilirsiniz: Geri ile çıkın).</Uyari>}
        {kaynaklar.isPending ? (
          <p className="text-gray-500">Yükleniyor...</p>
        ) : kaynaklar.isError ? (
          <Uyari tur="hata">{kaynaklar.error.message}</Uyari>
        ) : kaynaklar.data.length === 0 ? (
          <Uyari>Bu dersin çıktı girilmiş başka bir sınavı yok.</Uyari>
        ) : (
          <ul className="max-h-80 space-y-2 overflow-auto">
            {kaynaklar.data.map((k) => (
              <li key={k.sinavId} className="flex items-center gap-3 rounded-md border border-gray-200 p-2">
                <div className="flex-1">
                  <div className="font-medium">
                    {k.yil} {donemAdi[k.donem]} · {sinavTuruAdi[k.tur]}
                  </div>
                  <div className="text-xs text-gray-500">
                    {k.ciktilar.length} çıktı · {k.soruSayisi ?? '?'} soru
                    {!k.uygun && ' · soru sayısı farklı'}
                  </div>
                </div>
                <Button boyut="kucuk" varyant="ikincil" disabled={!k.uygun} title={k.uygun ? undefined : 'Soru sayısı bu sınavla aynı değil.'} onClick={() => kopyala(k)}>
                  Kopyala
                </Button>
              </li>
            ))}
          </ul>
        )}
      </div>
    </Modal>
  )
}
