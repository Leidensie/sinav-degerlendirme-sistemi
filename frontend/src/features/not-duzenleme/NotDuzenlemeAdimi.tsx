import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { SihirbazAltligi } from '@/features/sinav-sihirbazi/SihirbazAltligi'
import { ekNotSablonuIndir, notExcelIndir, useNotDuzenleme, useNotIslemi, type NotIslemi, type SinavRef } from './api'
import { ElleDuzeltmeModali } from './ElleDuzeltmeModali'
import { ExcelYuklemeModali } from './ExcelYuklemeModali'
import { KalemModali } from './KalemModali'
import { NotDuzenlemeTablosu } from './NotDuzenlemeTablosu'
import { kalemBasligi, sayiYaz } from './notYardimcilari'
import { TopluDegerModali } from './TopluDegerModali'
import type { EkNotKalemi, NotDuzenleme, OzetIstatistik } from './types'

type Props = { s: SinavRef; geri: () => void; ileri: () => void }

/**
 * Adım 4 – Not düzenleme (GEREKSINIMLER §7.4). Her değişiklik hemen kaydedilir; "Notları Kaydet" adımı tamamlar.
 * Kalemler, değerler ve elle düzeltmeler öğrenci numarasına bağlıdır: eşleştirme adımı yeniden kaydedilse de korunur.
 */
export function NotDuzenlemeAdimi({ s, geri, ileri }: Props) {
  const notlar = useNotDuzenleme(s)
  const islem = useNotIslemi(s)
  const toast = useToast()
  const [secili, setSecili] = useState<Set<string>>(new Set())
  const [kalemModali, setKalemModali] = useState<{ kalem: EkNotKalemi | null } | null>(null)
  const [excelAcik, setExcelAcik] = useState(false)
  const [topluAcik, setTopluAcik] = useState(false)
  const [duzeltilen, setDuzeltilen] = useState<string | null>(null)
  const [sifirlaAcik, setSifirlaAcik] = useState(false)
  const [hata, setHata] = useState<string | null>(null)
  const [indiriliyor, setIndiriliyor] = useState(false)

  if (notlar.isPending) return <SayfaYukleniyor metin="Notlar yükleniyor..." />
  if (notlar.isError) return <Uyari tur="hata">{notlar.error.message}</Uyari>
  const n = notlar.data

  if (!n.hazir) {
    return (
      <div className="space-y-4">
        <Uyari>
          Not düzenleme için önce {n.sinav.format === 'AcikUclu' ? 'not yükleme' : 'veri eşleştirme'} adımını kaydedin. Daha önce girdiğiniz ek notlar
          ve düzeltmeler korunur.
        </Uyari>
        <SihirbazAltligi geri={geri} />
      </div>
    )
  }

  /** Pencereler hatayı kendileri gösterir; tablodaki işlemlerin hatası üstte görünür. */
  const calistir = (i: NotIslemi, basari?: string, bitti?: () => void) => {
    setHata(null)
    islem.reset()
    islem.mutate(i, {
      onSuccess: () => {
        if (basari) toast(basari)
        bitti?.()
      },
      onError: (h) => {
        if (!bitti) setHata(h.message)
      },
    })
  }
  const pencereHatasi = islem.isError ? islem.error.message : null

  const indir = async (fn: () => Promise<void>) => {
    setIndiriliyor(true)
    try {
      await fn()
    } catch (h) {
      toast(h instanceof Error ? h.message : 'Dosya indirilemedi.', 'hata')
    } finally {
      setIndiriliyor(false)
    }
  }

  const duzeltilenSatir = n.ogrenciler.find((o) => o.ogrenciNo === duzeltilen) ?? null
  const seciliNumaralar = [...secili].filter((no) => n.ogrenciler.some((o) => o.ogrenciNo === no))

  return (
    <div className="space-y-4">
      {n.tamamlandi && n.sinav.durum === 'Taslak' && (
        <Uyari tur="basari">Notlar kaydedildi. Değişiklik yaparsanız yeniden "Notları Kaydet"e basın.</Uyari>
      )}

      <OzetKartlari o={n.ozet} />

      {n.tablodaOlmayanNumaralar.length > 0 && (
        <Uyari tur="uyari">
          Listede olmayan {n.tablodaOlmayanNumaralar.length} öğrencinin girilmiş değeri ya da elle düzeltmesi saklı ({n.tablodaOlmayanNumaralar.slice(0, 5).join(', ')}
          {n.tablodaOlmayanNumaralar.length > 5 ? ', ...' : ''}). Bu öğrenciler sınıf listesinde ya da eşleştirmede geri gelirse değerleri yeniden uygulanır.
        </Uyari>
      )}

      {hata && <Uyari tur="hata">{hata}</Uyari>}

      <Card className="space-y-4">
        <div className="flex flex-wrap items-center gap-2">
          <Button onClick={() => setKalemModali({ kalem: null })}>+ Not Kalemi Ekle</Button>
          <Button varyant="ikincil" onClick={() => setExcelAcik(true)}>
            Excel'den Not Yükle
          </Button>
          <Button
            varyant="ikincil"
            disabled={seciliNumaralar.length === 0 || n.kalemler.length === 0}
            title={n.kalemler.length === 0 ? 'Önce bir kalem ekleyin.' : seciliNumaralar.length === 0 ? 'Tablodan öğrenci seçin.' : undefined}
            onClick={() => setTopluAcik(true)}
          >
            Seçililere Aynı Değer ({seciliNumaralar.length})
          </Button>
          <div className="ml-auto flex flex-wrap gap-2">
            <Button varyant="hayalet" disabled={indiriliyor} onClick={() => void indir(() => ekNotSablonuIndir(s))}>
              Şablon İndir
            </Button>
            <Button varyant="ikincil" yukleniyor={indiriliyor} onClick={() => void indir(() => notExcelIndir(s))}>
              Excel'e Aktar
            </Button>
          </div>
        </div>

        <KalemOzeti n={n} duzenle={(k) => setKalemModali({ kalem: k })} />

        <NotDuzenlemeTablosu
          veri={n}
          secili={secili}
          setSecili={setSecili}
          islemde={islem.isPending}
          degerKaydet={(k, ogrenciNo, deger) => calistir({ tur: 'degerler', kalemId: k.id, degerler: [{ ogrenciNo, deger }] })}
          duzelt={(satir) => {
            islem.reset()
            setDuzeltilen(satir.ogrenciNo)
          }}
          kalemDuzenle={(k) => setKalemModali({ kalem: k })}
        />
        {n.gozArdiSayisi > 0 && <p className="text-xs text-gray-500">Eşleştirmede göz ardı edilen {n.gozArdiSayisi} kayıt tabloda gösterilmez.</p>}
      </Card>

      <SihirbazAltligi
        geri={geri}
        sifirla={() => setSifirlaAcik(true)}
        ileri={
          n.tamamlandi
            ? { tikla: ileri }
            : {
                etiket: 'Notları Kaydet',
                tikla: () => {
                  setHata(null)
                  islem.mutate(
                    { tur: 'tamamla' },
                    {
                      onSuccess: () => {
                        toast('Notlar kaydedildi')
                        ileri()
                      },
                      onError: (h) => setHata(h.message),
                    },
                  )
                },
                yukleniyor: islem.isPending && islem.variables?.tur === 'tamamla',
              }
        }
      />

      <KalemModali
        acik={kalemModali !== null}
        kalem={kalemModali?.kalem ?? null}
        kalemler={n.kalemler}
        maksPuan={n.maksPuan}
        kapat={() => {
          islem.reset()
          setKalemModali(null)
        }}
        yukleniyor={islem.isPending}
        hata={kalemModali ? pencereHatasi : null}
        kaydet={(kalem, bitti) =>
          kalemModali?.kalem
            ? calistir({ tur: 'kalem-guncelle', kalemId: kalemModali.kalem.id, kalem }, 'Kalem güncellendi', bitti)
            : calistir({ tur: 'kalem-ekle', kalem }, `${kalem.ad} kalemi eklendi`, bitti)
        }
        sil={(k, bitti) => calistir({ tur: 'kalem-sil', kalemId: k.id }, `${k.ad} kalemi silindi`, bitti)}
      />

      <ExcelYuklemeModali s={s} acik={excelAcik} kapat={() => setExcelAcik(false)} kalemler={n.kalemler} />

      <TopluDegerModali
        acik={topluAcik}
        kapat={() => {
          islem.reset()
          setTopluAcik(false)
        }}
        kalemler={n.kalemler}
        seciliSayisi={seciliNumaralar.length}
        yukleniyor={islem.isPending}
        hata={topluAcik ? pencereHatasi : null}
        uygula={(k, deger, bitti) =>
          calistir(
            { tur: 'degerler', kalemId: k.id, degerler: seciliNumaralar.map((ogrenciNo) => ({ ogrenciNo, deger })) },
            `${seciliNumaralar.length} öğrencinin ${k.ad} değeri ${deger === null ? 'silindi' : 'güncellendi'}`,
            () => {
              setSecili(new Set())
              bitti()
            },
          )
        }
      />

      <ElleDuzeltmeModali
        s={s}
        satir={duzeltilenSatir}
        maksPuan={n.maksPuan}
        kapat={() => setDuzeltilen(null)}
        yukleniyor={islem.isPending}
        hata={duzeltilen ? pencereHatasi : null}
        kaydet={(alan, yeniPuan, aciklama) =>
          calistir(
            { tur: 'elle-duzelt', ogrenciNo: duzeltilen!, alan, yeniPuan, aciklama },
            yeniPuan === null ? 'Düzeltme kaldırıldı' : duzeltilenSatir?.durum === 'Girdi' ? 'Puan düzeltildi' : 'Puan girildi',
            () => undefined,
          )
        }
      />

      <OnayModali
        acik={sifirlaAcik}
        baslik="Not Düzenlemeyi Sıfırla"
        onayMetni="Sıfırla"
        yukleniyor={islem.isPending}
        hata={sifirlaAcik ? pencereHatasi : null}
        kapat={() => setSifirlaAcik(false)}
        onayla={() => calistir({ tur: 'sifirla' }, 'Not düzenleme sıfırlandı', () => setSifirlaAcik(false))}
      >
        <p>Tüm ek not kalemleri ve girilen değerler silinir, elle yapılan puan düzeltmeleri kaldırılır (düzeltme geçmişi saklanır).</p>
      </OnayModali>
    </div>
  )
}

function OzetKartlari({ o }: { o: OzetIstatistik }) {
  const kutu = (etiket: string, deger: string) => (
    <div className="rounded-md bg-gray-50 px-3 py-2">
      <p className="text-xs text-gray-500">{etiket}</p>
      <p className="text-lg font-semibold tabular-nums">{deger}</p>
    </div>
  )
  return (
    <Card className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
      {kutu('Toplam / Giren', `${o.toplam} / ${o.giren}`)}
      {kutu('Ortalama', sayiYaz(o.ortalama))}
      {kutu('Medyan', sayiYaz(o.medyan))}
      {kutu('Std. Sapma', sayiYaz(o.stdSapma))}
      {kutu('En Yüksek', sayiYaz(o.enYuksek))}
      {kutu('En Düşük', sayiYaz(o.enDusuk))}
    </Card>
  )
}

function KalemOzeti({ n, duzenle }: { n: NotDuzenleme; duzenle: (k: EkNotKalemi) => void }) {
  if (n.kalemler.length === 0) {
    return (
      <p className="text-sm text-gray-500">
        Henüz ek not kalemi yok. Proje, ödev gibi ağırlıklı notlar ya da bonus/ceza gibi ek puanlar için kalem ekleyin; her kalem tabloda ayrı sütun olur.
      </p>
    )
  }
  return (
    <div className="flex flex-wrap items-center gap-2 text-sm">
      {n.kalemler.map((k) => (
        <button
          key={k.id}
          type="button"
          onClick={() => duzenle(k)}
          className="rounded-full border border-gray-300 px-3 py-0.5 text-gray-700 hover:border-vurgu-500 hover:bg-vurgu-50"
        >
          {kalemBasligi(k)} <span className="text-xs text-gray-400">· {k.degerSayisi} değer</span>
        </button>
      ))}
      {n.agirlikToplami > 0 && (
        <span className={`text-xs ${n.agirlikToplami >= 100 ? 'font-medium text-red-600' : 'text-gray-500'}`}>
          Sınav puanının ağırlığı %{sayiYaz(100 - n.agirlikToplami)}
          {n.agirlikToplami >= 100 && ' — sınav puanı nota katılmıyor'}
        </span>
      )}
    </div>
  )
}
