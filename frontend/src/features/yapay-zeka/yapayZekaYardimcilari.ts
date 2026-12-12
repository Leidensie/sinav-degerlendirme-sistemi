import { soruSayisiniDegistir } from '@/features/coktan-secmeli/anahtarFormu'
import { siklariNormallestir } from '@/features/coktan-secmeli/anahtarMetni'
import type { AnahtarFormu } from '@/features/coktan-secmeli/types'
import type { TaslakCikti } from '@/features/ogrenme-ciktilari/types'
import type { SoruCiktiOnerisi, SoruEslemeOnerisi, SoruMetni } from './api'

/**
 * Onaylanan kitapçık sorularını cevap anahtarı formuna aktarır. Kitapçıkta işaretli olmayan sorunun cevabı değişmez (cevapsiz listesinde
 * döner); elle puanda yazılı puanlar alınır. Anahtar artık optik satırından gelmediği için kaynak satır bırakılır.
 */
export function kitapciktanAnahtar(
  form: AnahtarFormu,
  harf: string,
  sorular: SoruMetni[],
  soruSayisiniUyarla: boolean,
): { form: AnahtarFormu; cevapsiz: number[] } {
  const temel = soruSayisiniUyarla && sorular.length > 0 && sorular.length !== form.soruSayisi ? soruSayisiniDegistir(form, sorular.length) : form
  const bySoru = new Map(sorular.map((s) => [s.soruNo, s]))
  const cevapsiz: number[] = []
  const kitapciklar = temel.kitapciklar.map((k) => {
    if (k.kitapcik !== harf) return k
    const cevaplar = k.cevaplar.map((eski, i) => {
      const dogru = siklariNormallestir(bySoru.get(i + 1)?.dogruCevap ?? '')
      if (dogru === '') cevapsiz.push(i + 1)
      return dogru === '' ? eski : dogru
    })
    const puanlar = temel.dinamikPuan ? k.puanlar : k.puanlar.map((p, i) => bySoru.get(i + 1)?.puan ?? p)
    return { ...k, kaynakSatirNo: null, cevaplar, puanlar }
  })
  return { form: { ...temel, kitapciklar }, cevapsiz }
}

/** Şık eşlemesi ("CABD"): boş olabilir; doluysa ABCDE'nin ilk 2–5 harfinin bir sıralaması (sunucudaki kuralla aynı). */
export function sikEslemesiHatasi(deger: string): string | null {
  const d = deger.trim().toUpperCase()
  if (d === '') return null
  if (d.length < 2 || d.length > 5) return '2–5 harf olmalı'
  const beklenen = 'ABCDE'.slice(0, d.length)
  if ([...d].sort().join('') !== beklenen) return `${beklenen} harflerini birer kez içermeli`
  return null
}

/** Eşleme önerisini düzenlenebilir alanlara yazar; önerisi olmayan ya da A numarası önerilmeyen soruda mevcut değer kalır. */
export function onerileriUygula(
  asorulari: number[],
  sikler: string[],
  oneriler: SoruEslemeOnerisi[],
): { asorulari: number[]; sikler: string[] } {
  const yeniA = [...asorulari]
  const yeniSik = [...sikler]
  for (const o of oneriler) {
    const i = o.kitapcikSoruNo - 1
    if (i < 0 || i >= yeniA.length) continue
    if (o.aSoruNo !== null) yeniA[i] = o.aSoruNo
    if (o.sikEslemesi) yeniSik[i] = o.sikEslemesi
  }
  return { asorulari: yeniA, sikler: yeniSik }
}

/**
 * Kabul edilen soru–çıktı önerilerini matrise ekler (çıktılar ekrandaki sırayla 1'den numaralı). Mevcut işaretler silinmez;
 * öneri yalnız ekler, öğretim elemanı matriste düzeltir.
 */
export function ciktiOnerileriniUygula(taslak: TaslakCikti[], oneriler: SoruCiktiOnerisi[]): TaslakCikti[] {
  return taslak.map((c, i) => {
    const sira = i + 1
    const eklenen = oneriler.filter((o) => o.birincil === sira || o.ikincil === sira).map((o) => o.soruNo)
    return eklenen.length === 0 ? c : { ...c, sorular: [...new Set([...c.sorular, ...eklenen])].sort((a, b) => a - b) }
  })
}
