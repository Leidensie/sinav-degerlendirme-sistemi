import { useEffect, useRef, useState } from 'react'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import type { SinavTuru } from '@/features/dersler/types'
import { SihirbazAltligi } from '@/features/sinav-sihirbazi/SihirbazAltligi'
import {
  cokluDogruyuDegistir,
  dinamikPuaniDegistir,
  formdan,
  KITAPCIK_EN_FAZLA,
  kitapcikSayisiniDegistir,
  MAKS_PUAN_EN_FAZLA,
  maksPuaniDegistir,
  otomatikKaydedilmeli,
  puanBicimi,
  SORU_EN_FAZLA,
  soruSayisiniDegistir,
  ustSatirHatasi,
} from './anahtarFormu'
import { useAnahtarKaydet, useAnahtarSifirla, useAnahtarTamamla, useCevapAnahtari, useOptikSatirlari } from './api'
import { KitapcikPaneli } from './KitapcikPaneli'
import type { AnahtarFormu, CevapAnahtari, OptikSatiri } from './types'

type SinavRef = { dersId: string; tur: SinavTuru }
type Props = { s: SinavRef; geri: () => void; ileri: () => void }

const KAYIT_GECIKMESI = 700

/** Adım 2 (GEREKSINIMLER §7.2). Form yerelde tutulur, her değişiklik kısa bir gecikmeyle taslağa kaydedilir. */
export function CevapAnahtariAdimi({ s, geri, ileri }: Props) {
  const anahtar = useCevapAnahtari(s)
  const satirlar = useOptikSatirlari(s)
  // Sıfırla sonrası form sunucudaki başlangıç değerleriyle yeniden kurulur.
  const [surum, setSurum] = useState(0)

  if (anahtar.isPending || satirlar.isPending) return <SayfaYukleniyor metin="Cevap anahtarı yükleniyor..." />
  if (anahtar.isError) return <Uyari tur="hata">{anahtar.error.message}</Uyari>
  if (satirlar.isError) return <Uyari tur="hata">{satirlar.error.message}</Uyari>
  return (
    <AnahtarDuzenleyici
      key={surum}
      s={s}
      baslangic={anahtar.data}
      sunucu={anahtar.data}
      satirlar={satirlar.data}
      geri={geri}
      ileri={ileri}
      sifirlandi={() => setSurum((v) => v + 1)}
    />
  )
}

type DuzenleyiciProps = Props & {
  baslangic: CevapAnahtari
  sunucu: CevapAnahtari
  satirlar: OptikSatiri[]
  sifirlandi: () => void
}

function AnahtarDuzenleyici({ s, baslangic, sunucu, satirlar, geri, ileri, sifirlandi }: DuzenleyiciProps) {
  const [form, setForm] = useState<AnahtarFormu>(() => formdan(baslangic))
  // Optikten otomatik dolan, hiç kaydedilmemiş anahtar ilk açılışta kendiliğinden kaydedilir (kirli başlar).
  const [kirli, setKirli] = useState(() => otomatikKaydedilmeli(baslangic))
  const [sifirlaAcik, setSifirlaAcik] = useState(false)
  const [azaltma, setAzaltma] = useState<number | null>(null)
  const [hata, setHata] = useState<string | null>(null)
  const kaydet = useAnahtarKaydet(s)
  const tamamla = useAnahtarTamamla(s)
  const sifirla = useAnahtarSifirla(s)
  const formRef = useRef(form)
  formRef.current = form

  const degistir = (yeni: AnahtarFormu) => {
    setForm(yeni)
    setKirli(true)
  }

  const ustHata = ustSatirHatasi(form)
  const kaydetMutate = kaydet.mutate
  useEffect(() => {
    if (!kirli || ustHata) return
    const zamanlayici = window.setTimeout(() => {
      setKirli(false)
      kaydetMutate(formRef.current, { onError: (e) => setHata(e.message), onSuccess: () => setHata(null) })
    }, KAYIT_GECIKMESI)
    return () => window.clearTimeout(zamanlayici)
  }, [form, kirli, ustHata, kaydetMutate])

  const ileriGit = async () => {
    setHata(null)
    try {
      if (kirli || !sunucu.kaydedildi) {
        setKirli(false)
        await kaydet.mutateAsync(form)
      }
      await tamamla.mutateAsync()
      ileri()
    } catch (e) {
      setHata(e instanceof Error ? e.message : String(e))
    }
  }

  const kitapcikAzalt = (sayi: number) => {
    const giden = form.kitapciklar.slice(sayi)
    if (giden.some((k) => k.cevaplar.some((c) => c.length > 0))) setAzaltma(sayi)
    else degistir(kitapcikSayisiniDegistir(form, sayi))
  }

  const kayitDurumu = kaydet.isPending || kirli ? 'Kaydediliyor…' : sunucu.kaydedildi ? 'Taslak kaydedildi' : 'Henüz kaydedilmedi'
  const guncel = !kirli && !kaydet.isPending
  const engeller = guncel ? sunucu.tamamlanmaHatalari : []

  return (
    <div className="space-y-4">
      <Card className="space-y-4">
        <div className="flex flex-wrap items-end gap-4">
          <SayiAlani
            etiket="Maksimum Puan"
            deger={form.maksPuan}
            en={1}
            enFazla={MAKS_PUAN_EN_FAZLA}
            adim={0.5}
            degisti={(v) => degistir(maksPuaniDegistir(form, v))}
          />
          <label className="text-sm">
            <span className="mb-1 block font-medium text-gray-700">Kitapçık Sayısı</span>
            <select
              value={form.kitapcikSayisi}
              onChange={(e) => {
                const n = Number(e.target.value)
                if (n < form.kitapcikSayisi) kitapcikAzalt(n)
                else degistir(kitapcikSayisiniDegistir(form, n))
              }}
              className="rounded-md border border-gray-300 bg-white px-3 py-2 text-sm"
            >
              {Array.from({ length: KITAPCIK_EN_FAZLA }, (_, i) => i + 1).map((n) => (
                <option key={n} value={n}>
                  {n} ({'ABCD'.slice(0, n).split('').join(', ')})
                </option>
              ))}
            </select>
          </label>
          <SayiAlani
            etiket="Soru Sayısı"
            deger={form.soruSayisi}
            en={1}
            enFazla={SORU_EN_FAZLA}
            adim={1}
            tamSayi
            degisti={(v) => degistir(soruSayisiniDegistir(form, v))}
          />
          <div className="space-y-2 pb-1">
            <Anahtar etiket="Puanları Dinamik Dağıt" acik={form.dinamikPuan} degisti={(v) => degistir(dinamikPuaniDegistir(form, v))} />
            <Anahtar etiket="Birden fazla şıkkı doğru kabul et" acik={form.cokluDogru} degisti={(v) => degistir(cokluDogruyuDegistir(form, v))} />
          </div>
          <span className={`ml-auto self-center text-xs ${!kirli && !kaydet.isPending && sunucu.kaydedildi ? 'text-green-700' : 'text-gray-500'}`}>{kayitDurumu}</span>
        </div>
        <p className="text-sm text-gray-600">
          {form.dinamikPuan
            ? `Her soru ${puanBicimi(form.maksPuan / form.soruSayisi)} puan (maksimum ${puanBicimi(form.maksPuan)}).`
            : 'Soru puanlarını "Şık Şık İşaretle" sekmesinde girin; her kitapçıkta toplam maksimum puana eşit olmalı.'}
          {sunucu.onerilenSoruSayisi !== null && ` Optik dosyasındaki cevap alanı ${sunucu.onerilenSoruSayisi} soruluk.`}
          {' '}İptal edilen bir soru için birden fazla (ya da tüm) şıkkı doğru işaretleyin.
        </p>
        {ustHata && <Uyari tur="hata">{ustHata}</Uyari>}
        {guncel && sunucu.uyarilar.length > 0 && (
          <Uyari tur="uyari">
            <ul className="list-disc space-y-0.5 pl-4">
              {sunucu.uyarilar.map((u) => (
                <li key={u}>{u}</li>
              ))}
            </ul>
          </Uyari>
        )}
      </Card>

      {form.kitapciklar.map((k) => (
        <KitapcikPaneli key={k.kitapcik} s={s} form={form} kitapcik={k} satirlar={satirlar} degistir={degistir} />
      ))}

      {hata && <Uyari tur="hata">{hata}</Uyari>}
      {engeller.length > 0 && (
        <Uyari tur="bilgi">
          <p className="font-medium">İleri için tamamlanması gerekenler:</p>
          <ul className="list-disc space-y-0.5 pl-4">
            {engeller.map((h) => (
              <li key={h}>{h}</li>
            ))}
          </ul>
        </Uyari>
      )}

      <SihirbazAltligi
        geri={geri}
        sifirla={() => setSifirlaAcik(true)}
        ileri={{
          tikla: () => void ileriGit(),
          yukleniyor: tamamla.isPending,
          pasif: ustHata !== null || engeller.length > 0,
          pasifNedeni: 'Cevap anahtarındaki eksikleri tamamlayın.',
        }}
      />

      <OnayModali
        acik={sifirlaAcik}
        baslik="Cevap Anahtarını Sıfırla"
        onayMetni="Sıfırla"
        yukleniyor={sifirla.isPending}
        hata={sifirla.isError ? sifirla.error.message : null}
        kapat={() => setSifirlaAcik(false)}
        onayla={() =>
          sifirla.mutate(undefined, {
            onSuccess: () => {
              setSifirlaAcik(false)
              sifirlandi()
            },
          })
        }
      >
        <p>Tüm kitapçıkların anahtarı ve puan ayarları silinecek; eşleştirme de sıfırlanır.</p>
      </OnayModali>

      <OnayModali
        acik={azaltma !== null}
        baslik="Kitapçık Sayısını Azalt"
        onayMetni="Azalt"
        kapat={() => setAzaltma(null)}
        onayla={() => {
          if (azaltma !== null) degistir(kitapcikSayisiniDegistir(form, azaltma))
          setAzaltma(null)
        }}
      >
        <p>
          {form.kitapciklar
            .slice(azaltma ?? form.kitapcikSayisi)
            .map((k) => k.kitapcik)
            .join(', ')}{' '}
          kitapçığının girilmiş anahtarı silinecek.
        </p>
      </OnayModali>
    </div>
  )
}

/** Yazarken ara değerleri (boş, "1.") bozmayan sayı girişi; geçerli değer geldikçe bildirir. */
function SayiAlani(props: { etiket: string; deger: number; en: number; enFazla: number; adim: number; tamSayi?: boolean; degisti: (v: number) => void }) {
  const { etiket, deger, en, enFazla, adim, tamSayi, degisti } = props
  const [metin, setMetin] = useState(String(deger))
  const [onceki, setOnceki] = useState(deger)
  if (deger !== onceki) {
    setOnceki(deger)
    setMetin(String(deger))
  }
  const sayi = Number(metin.replace(',', '.'))
  const gecerli = metin.trim() !== '' && Number.isFinite(sayi) && sayi >= en && sayi <= enFazla && (!tamSayi || Number.isInteger(sayi))
  return (
    <label className="text-sm">
      <span className="mb-1 block font-medium text-gray-700">{etiket}</span>
      <input
        type="number"
        inputMode="decimal"
        min={en}
        max={enFazla}
        step={adim}
        value={metin}
        onChange={(e) => {
          setMetin(e.target.value)
          const v = Number(e.target.value.replace(',', '.'))
          if (e.target.value.trim() !== '' && Number.isFinite(v) && v >= en && v <= enFazla && (!tamSayi || Number.isInteger(v))) {
            setOnceki(v)
            degisti(v)
          }
        }}
        aria-invalid={!gecerli || undefined}
        className={`w-28 rounded-md border bg-white px-3 py-2 text-sm ${gecerli ? 'border-gray-300' : 'border-red-400'}`}
      />
      {!gecerli && <span className="mt-1 block text-xs text-red-600">{en}–{enFazla}</span>}
    </label>
  )
}

function Anahtar({ etiket, acik, degisti }: { etiket: string; acik: boolean; degisti: (v: boolean) => void }) {
  return (
    <label className="flex cursor-pointer items-center gap-2 text-sm">
      <button
        type="button"
        role="switch"
        aria-checked={acik}
        onClick={() => degisti(!acik)}
        className={`relative h-5 w-9 rounded-full transition-colors ${acik ? 'bg-vurgu-500' : 'bg-gray-300'}`}
      >
        <span className={`absolute top-0.5 h-4 w-4 rounded-full bg-white shadow transition-all ${acik ? 'left-4' : 'left-0.5'}`} />
      </button>
      <span onClick={() => degisti(!acik)}>{etiket}</span>
    </label>
  )
}
