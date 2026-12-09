import type { AlanAraligi, OptikFormatAyari } from '@/features/coktan-secmeli/types'

export type AlanAdi = 'ogrenciNo' | 'sinavTuru' | 'kitapcik' | 'adSoyad' | 'cevaplar'

export const ALAN_ETIKETLERI: Record<AlanAdi, string> = {
  ogrenciNo: 'Öğrenci No',
  sinavTuru: 'Sınav Türü',
  kitapcik: 'Kitapçık',
  adSoyad: 'Ad Soyad',
  cevaplar: 'Cevaplar',
}

/** Önizlemede alan renkleri (Tailwind sınıfları). */
export const ALAN_RENKLERI: Record<AlanAdi, string> = {
  ogrenciNo: 'bg-sky-200 text-sky-950',
  sinavTuru: 'bg-violet-200 text-violet-950',
  kitapcik: 'bg-amber-200 text-amber-950',
  adSoyad: 'bg-emerald-200 text-emerald-950',
  cevaplar: 'bg-rose-200 text-rose-950',
}

/** Ayardaki alanlar (0 tabanlı, bitiş dahil). Cevap bitişi yoksa satır sonuna kadar (Infinity). */
export function alanlar(ayar: OptikFormatAyari): { ad: AlanAdi; aralik: AlanAraligi }[] {
  const liste: { ad: AlanAdi; aralik: AlanAraligi }[] = [
    { ad: 'ogrenciNo', aralik: ayar.ogrenciNo },
    { ad: 'adSoyad', aralik: ayar.adSoyad },
    { ad: 'kitapcik', aralik: ayar.kitapcik },
  ]
  if (ayar.sinavTuru) liste.push({ ad: 'sinavTuru', aralik: ayar.sinavTuru })
  liste.push({ ad: 'cevaplar', aralik: { baslangic: ayar.cevapBaslangic, bitis: ayar.cevapBitis ?? Number.POSITIVE_INFINITY } })
  return liste.sort((a, b) => a.aralik.baslangic - b.aralik.baslangic)
}

/** Sunucudaki OptikFormatAyari.Dogrula ile aynı kurallar: negatif başlangıç, bitiş < başlangıç, çakışan alanlar. */
export function optikAyariHatalari(ayar: OptikFormatAyari): string[] {
  const hatalar: string[] = []
  const liste = alanlar(ayar)
  for (const { ad, aralik } of liste) {
    if (!Number.isInteger(aralik.baslangic) || (Number.isFinite(aralik.bitis) && !Number.isInteger(aralik.bitis))) {
      hatalar.push(`'${ALAN_ETIKETLERI[ad]}' alanının konumları tam sayı olmalıdır.`)
    } else if (aralik.baslangic < 0) {
      hatalar.push(`'${ALAN_ETIKETLERI[ad]}' alanının başlangıcı 0 veya daha büyük olmalıdır.`)
    } else if (aralik.bitis < aralik.baslangic) {
      hatalar.push(`'${ALAN_ETIKETLERI[ad]}' alanının bitişi başlangıcından küçük olamaz.`)
    }
  }
  if (hatalar.length > 0) return hatalar
  for (let i = 0; i < liste.length; i++) {
    for (let j = i + 1; j < liste.length; j++) {
      const a = liste[i].aralik
      const b = liste[j].aralik
      if (a.baslangic <= b.bitis && b.baslangic <= a.bitis) {
        hatalar.push(`'${ALAN_ETIKETLERI[liste[i].ad]}' ve '${ALAN_ETIKETLERI[liste[j].ad]}' alanları çakışıyor.`)
      }
    }
  }
  return hatalar
}

export type SatirParcasi = { metin: string; alan: AlanAdi | null; baslangic: number }

/** Satırı alanlara göre parçalara böler (önizlemede renklendirmek için); alan dışı karakterler alan: null. */
export function satiriBol(satir: string, ayar: OptikFormatAyari): SatirParcasi[] {
  const parcalar: SatirParcasi[] = []
  const alanOf = (i: number) => alanlar(ayar).find((a) => i >= a.aralik.baslangic && i <= a.aralik.bitis)?.ad ?? null
  for (let i = 0; i < satir.length; i++) {
    const alan = alanOf(i)
    const son = parcalar[parcalar.length - 1]
    if (son && son.alan === alan) son.metin += satir[i]
    else parcalar.push({ metin: satir[i], alan, baslangic: i })
  }
  return parcalar
}

const kes = (satir: string, a: AlanAraligi) => satir.slice(a.baslangic, Number.isFinite(a.bitis) ? a.bitis + 1 : undefined)

/** Ayarla satırdan okunan değerler (önizleme tablosu): numara kırpılmaz (okunamayan hane görünsün), cevapların sondaki boşlukları kırpılır. */
export function satiriOku(satir: string, ayar: OptikFormatAyari) {
  const cevaplar = kes(satir, { baslangic: ayar.cevapBaslangic, bitis: ayar.cevapBitis ?? Number.POSITIVE_INFINITY }).trimEnd()
  return {
    ogrenciNo: kes(satir, ayar.ogrenciNo),
    sinavTuru: ayar.sinavTuru ? kes(satir, ayar.sinavTuru).trim() : null,
    kitapcik: kes(satir, ayar.kitapcik).trim(),
    adSoyad: kes(satir, ayar.adSoyad).trim(),
    cevaplar,
    soruSayisi: cevaplar.length,
  }
}

/** Yüklenen .txt'nin ilk satırları (önizleme için; dosya sunucuya gönderilmez). UTF-8 değilse Windows-1254 denenir. */
export function dosyaSatirlari(bayt: ArrayBuffer, en = 6): string[] {
  let metin: string
  try {
    metin = new TextDecoder('utf-8', { fatal: true }).decode(bayt)
  } catch {
    metin = new TextDecoder('windows-1254').decode(bayt)
  }
  return metin
    .replace(/^\uFEFF/, '')
    .split(/\r?\n/)
    .filter((s) => s.trim().length > 0)
    .slice(0, en)
}
