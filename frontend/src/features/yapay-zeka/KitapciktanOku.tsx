import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Uyari } from '@/components/ui/Uyari'
import { puanBicimi } from '@/features/coktan-secmeli/anahtarFormu'
import type { AnahtarFormu, KitapcikAnahtari } from '@/features/coktan-secmeli/types'
import type { SinavTuru } from '@/features/dersler/types'
import { type SoruMetni, useKitapcikMetinleri, useKitapcikMetniKaydet, useKitapcikOku, useYapayZekaDurumu } from './api'
import { kitapciktanAnahtar } from './yapayZekaYardimcilari'
import { YapayZekaSimgesi } from './YapayZekaSimgesi'

type Props = {
  s: { dersId: string; tur: SinavTuru }
  form: AnahtarFormu
  kitapcik: KitapcikAnahtari
  degistir: (f: AnahtarFormu) => void
}

const SIKLAR = 'ABCDE'.split('')

/**
 * Cevap anahtarının 4. giriş yolu (GEREKSINIMLER-v2 §8a): soru kitapçığı (PDF/DOCX) yapay zekayla okunur, sorular düzenlenebilir
 * önizlemede gösterilir. "Onayla" metinleri kaydeder ve doğru cevapları (varsa puanları) anahtara aktarır; anahtar yine adımın
 * kendi kaydı ve "İleri" ile kesinleşir.
 */
export function KitapciktanOku({ s, form, kitapcik, degistir }: Props) {
  const durum = useYapayZekaDurumu()
  const kayitli = useKitapcikMetinleri(s)
  const oku = useKitapcikOku(s)
  const kaydet = useKitapcikMetniKaydet(s)
  const [dosya, setDosya] = useState<File | null>(null)
  const [sorular, setSorular] = useState<SoruMetni[] | null>(null)
  const [uyarilar, setUyarilar] = useState<string[]>([])
  const [uyarla, setUyarla] = useState(true)
  const [sonuc, setSonuc] = useState<string | null>(null)
  const kayitliMetin = kayitli.data?.find((k) => k.kitapcik === kitapcik.kitapcik)

  if (durum.data && !durum.data.yapilandirildi) {
    return (
      <Uyari tur="bilgi">
        {durum.data.mesaj} Anahtarı diğer sekmelerden girebilirsiniz.
      </Uyari>
    )
  }

  const okuBaslat = () => {
    if (!dosya) return
    setSonuc(null)
    oku.mutate(
      { dosya, kitapcik: kitapcik.kitapcik },
      {
        onSuccess: (o) => {
          setSorular(o.sorular)
          setUyarilar(o.uyarilar)
          setDosya(null)
          setUyarla(true)
        },
      },
    )
  }

  const onayla = () => {
    if (!sorular) return
    kaydet.mutate(
      { kitapcik: kitapcik.kitapcik, sorular },
      {
        onSuccess: () => {
          const { form: yeni, cevapsiz } = kitapciktanAnahtar(form, kitapcik.kitapcik, sorular, uyarla)
          degistir(yeni)
          setSorular(null)
          setSonuc(
            `${sorular.length} sorunun metni kaydedildi ve doğru cevaplar anahtara aktarıldı.` +
              (cevapsiz.length > 0 ? ` Kitapçıkta doğru cevabı işaretli olmayan sorular: ${cevapsiz.join(', ')}. Bunları diğer sekmelerden girin.` : ''),
          )
        },
      },
    )
  }

  const soruyuDegistir = (i: number, d: Partial<SoruMetni>) => setSorular((l) => l && l.map((q, j) => (j === i ? { ...q, ...d } : q)))

  if (sorular) {
    const okunamayan = sorular.filter((q) => q.okunamadi).length
    return (
      <div className="space-y-3">
        <Uyari tur="uyari">
          Yapay zekanın okuduğu sorular aşağıda. Kontrol edip gerekirse düzeltin; onaylamadan hiçbir şey kaydedilmez.
          {okunamayan > 0 && ` ${okunamayan} soru tam okunamadı (sarı satırlar).`}
        </Uyari>
        {uyarilar.length > 0 && (
          <ul className="list-disc space-y-0.5 pl-5 text-sm text-gray-700">
            {uyarilar.map((u) => (
              <li key={u}>{u}</li>
            ))}
          </ul>
        )}
        {sorular.length !== form.soruSayisi && (
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={uyarla} onChange={(e) => setUyarla(e.target.checked)} />
            Kitapçıkta {sorular.length} soru var, anahtar {form.soruSayisi} soruluk: soru sayısını {sorular.length} yap
          </label>
        )}
        <div className="max-h-[32rem] overflow-auto rounded-md border border-gray-200">
          <table className="w-full text-sm">
            <thead className="sticky top-0 z-10 bg-gray-50 text-left text-xs text-gray-500">
              <tr>
                <th className="px-2 py-1.5">No</th>
                <th className="px-2 py-1.5">Soru ve şıklar</th>
                <th className="px-2 py-1.5">Doğru</th>
                {!form.dinamikPuan && <th className="px-2 py-1.5">Puan</th>}
              </tr>
            </thead>
            <tbody>
              {sorular.map((q, i) => (
                <tr key={q.soruNo} className={`border-t border-gray-100 align-top ${q.okunamadi ? 'bg-vurgu-50' : ''}`}>
                  <td className="px-2 py-1.5 tabular-nums text-gray-600">{q.soruNo}</td>
                  <td className="space-y-1 px-2 py-1.5">
                    <textarea
                      value={q.metin}
                      rows={2}
                      onChange={(e) => soruyuDegistir(i, { metin: e.target.value, okunamadi: false })}
                      aria-label={`${q.soruNo}. soru metni`}
                      className="w-full rounded border border-gray-300 px-2 py-1 text-sm"
                    />
                    <div className="grid gap-1 sm:grid-cols-2">
                      {SIKLAR.filter((h) => h in q.secenekler).map((h) => (
                        <label key={h} className="flex items-center gap-1 text-xs">
                          <span className="w-4 font-semibold text-gray-600">{h})</span>
                          <input
                            value={q.secenekler[h]}
                            onChange={(e) => soruyuDegistir(i, { secenekler: { ...q.secenekler, [h]: e.target.value } })}
                            aria-label={`${q.soruNo}. soru ${h} şıkkı`}
                            className="w-full rounded border border-gray-200 px-1.5 py-0.5"
                          />
                        </label>
                      ))}
                    </div>
                  </td>
                  <td className="px-2 py-1.5">
                    <input
                      value={q.dogruCevap ?? ''}
                      onChange={(e) => soruyuDegistir(i, { dogruCevap: e.target.value.toUpperCase().replace(/[^A-E]/g, '') || null })}
                      aria-label={`${q.soruNo}. soru doğru cevap`}
                      placeholder="–"
                      className="w-14 rounded border border-gray-300 px-1.5 py-0.5 text-center font-mono"
                    />
                  </td>
                  {!form.dinamikPuan && (
                    <td className="px-2 py-1.5">
                      <input
                        type="number"
                        min={0}
                        step={0.01}
                        value={q.puan ?? ''}
                        onChange={(e) => soruyuDegistir(i, { puan: e.target.value === '' ? null : Number(e.target.value) })}
                        aria-label={`${q.soruNo}. soru puanı`}
                        className="w-16 rounded border border-gray-300 px-1.5 py-0.5 text-xs"
                      />
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {kaydet.isError && <Uyari tur="hata">{kaydet.error.message}</Uyari>}
        <div className="flex flex-wrap justify-end gap-2">
          <Button varyant="hayalet" onClick={() => setSorular(null)}>
            Vazgeç
          </Button>
          <Button yukleniyor={kaydet.isPending} onClick={onayla}>
            Onayla ve Anahtara Aktar
          </Button>
        </div>
      </div>
    )
  }

  return (
    <div className="space-y-3">
      <p className="flex items-start gap-2 text-sm text-gray-600">
        <YapayZekaSimgesi />
        <span>
          {kitapcik.kitapcik} kitapçığının soru dosyasını (PDF ya da DOCX, en fazla 15 MB) yükleyin. Yapay zeka soruları, şıkları ve kitapçıkta
          işaretliyse doğru cevapları okur; sonucu onaylamadan önce düzeltebilirsiniz. Öğrenci bilgisi gönderilmez.
        </span>
      </p>
      <div className="flex flex-wrap items-center gap-2">
        <input
          type="file"
          accept=".pdf,.docx,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document"
          onChange={(e) => setDosya(e.target.files?.[0] ?? null)}
          aria-label={`${kitapcik.kitapcik} kitapçığı soru dosyası`}
          className="text-sm"
        />
        <Button disabled={!dosya} yukleniyor={oku.isPending} onClick={okuBaslat}>
          {oku.isPending ? 'Okunuyor…' : 'Kitapçığı Oku'}
        </Button>
        {kayitliMetin && (
          <Button varyant="ikincil" onClick={() => { setSorular(kayitliMetin.sorular); setUyarilar([]) }}>
            Kayıtlı Metinleri Düzenle ({kayitliMetin.sorular.length} soru)
          </Button>
        )}
      </div>
      {oku.isPending && <p className="text-xs text-gray-500">Kitapçığın uzunluğuna göre bir dakika kadar sürebilir.</p>}
      {oku.isError && <Uyari tur="hata">{oku.error.message}</Uyari>}
      {sonuc && <Uyari tur="basari">{sonuc}</Uyari>}
      {!form.dinamikPuan && kitapcik.puanlar.length > 0 && (
        <p className="text-xs text-gray-500">Elle puan: kitapçıkta yazan puanlar aktarılır (şu an toplam {puanBicimi(kitapcik.puanlar.reduce((t, p) => t + p, 0))}).</p>
      )}
    </div>
  )
}
