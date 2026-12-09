import type { HarfAraligi } from '@/features/not-duzenleme/types'

/** Her harfin puan aralığı ("90–100", "85–89"): üst sınır bir üstteki harfin alt sınırının bir eksiği. */
export function harfAraliklari(araliklar: HarfAraligi[]): { harf: string; alt: number; ust: number }[] {
  return araliklar.map((a, i) => ({ harf: a.harf, alt: a.altSinir, ust: i === 0 ? 100 : araliklar[i - 1].altSinir - 1 }))
}

/** Sunucudaki HarfNotuSemasi.Dogrula ile aynı kurallar (kaydetmeden önce gösterilir). */
export function semaHatalari(ad: string, araliklar: HarfAraligi[]): string[] {
  const hatalar: string[] = []
  if (ad.trim().length === 0) hatalar.push('Şema adı boş olamaz.')
  if (araliklar.length < 2) {
    hatalar.push('Harf notu şemasında en az iki harf olmalıdır.')
    return hatalar
  }
  if (araliklar.some((a) => a.harf.trim().length === 0 || a.harf.trim().length > 4)) hatalar.push('Harf adı boş olamaz ve en fazla 4 karakter olmalıdır.')
  const harfler = araliklar.map((a) => a.harf.trim().toLocaleUpperCase('tr-TR'))
  for (const h of new Set(harfler.filter((h, i) => h && harfler.indexOf(h) !== i))) hatalar.push(`${h} harfi şemada iki kez geçiyor.`)
  if (araliklar.some((a) => !Number.isFinite(a.altSinir) || a.altSinir < 0 || a.altSinir > 100)) hatalar.push('Alt sınırlar 0 ile 100 arasında olmalıdır.')
  if (araliklar.some((a, i) => i > 0 && a.altSinir >= araliklar[i - 1].altSinir)) {
    hatalar.push('Harfler alt sınıra göre azalan sırada olmalıdır (en yüksek harf başta).')
  }
  if (araliklar[araliklar.length - 1].altSinir !== 0) hatalar.push('En düşük harfin alt sınırı 0 olmalıdır (her puan bir harf almalıdır).')
  return hatalar
}

/** Ağırlıklar ve eşikler (sunucudaki NotlandirmaYonetmeligi.Dogrula ve AnalizKurallari.Dogrula ile aynı). */
export function kuralHatalari(k: { vize: number; final: number; gecme: number; gano: number; cikti: number; sartli: string[]; harfler: string[] }): string[] {
  const hatalar: string[] = []
  const gecersiz = (x: number, en: number, ust: number) => !Number.isFinite(x) || x < en || x > ust
  if (gecersiz(k.vize, 0, 100) || gecersiz(k.final, 0, 100) || k.vize + k.final !== 100) hatalar.push('Vize ve final ağırlıklarının toplamı %100 olmalıdır.')
  if (gecersiz(k.gecme, 0, 100)) hatalar.push('Geçme eşiği 0 ile 100 arasında olmalıdır.')
  if (gecersiz(k.gano, 0, 4)) hatalar.push('GANO eşiği 0 ile 4 arasında olmalıdır.')
  if (gecersiz(k.cikti, 0, 100)) hatalar.push('Çıktı eşiği 0 ile 100 arasında olmalıdır.')
  for (const h of k.sartli.filter((h) => !k.harfler.includes(h))) hatalar.push(`Şartlı harf ${h} harf şemasında yok.`)
  return hatalar
}
