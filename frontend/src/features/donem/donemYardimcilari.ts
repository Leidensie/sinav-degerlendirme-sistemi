import { aramayaUyar } from '@/features/coktan-secmeli/eslestirmeYardimcilari'
import type { DonemDurumu, DonemOgrencisi, EtkinSinav } from './types'

/** Durum renkleri (yeşil = geçti, sarı = şartlı, kırmızı = kaldı); her zaman adla birlikte gösterilir. */
export const DURUM_RENKLERI: Record<DonemDurumu, string> = { Gecti: '#16a34a', Sartli: '#d49b00', Kaldi: '#dc2626' }

export const durumAdi: Record<DonemDurumu, string> = { Gecti: 'Geçti', Sartli: 'Şartlı', Kaldi: 'Kaldı' }
export const etkinSinavAdi: Record<EtkinSinav, string> = { Yok: 'Yok', Final: 'Final', Butunleme: 'Bütünleme' }

/** Durum süzgeci: üç durum + hiçbir sınava girmeyenler + yalnızca bazı listelerde olanlar. */
export type DurumSuzgeci = 'tumu' | DonemDurumu | 'girmedi' | 'eksik'

export type DonemSiralamaAnahtari = 'no' | 'ad' | 'vize' | 'final' | 'butunleme' | 'etkin' | 'agirlikli' | 'harf' | 'gano'
export type DonemSiralama = { anahtar: DonemSiralamaAnahtari; artan: boolean }

export type DonemSuzgeci = { arama: string; harf: string | null; durum: DurumSuzgeci }

/**
 * Durum süzgeci. "Kaldı", sınavlara girip kalanlardır; hiçbir sınava girmeyenler ayrıca "Sınavlara girmedi" süzgecindedir.
 * Harf süzgeci de (grafikle tutarlı olsun diye) yalnız sınavlara girenleri gösterir.
 */
export function suzgeceUyar(o: DonemOgrencisi, s: DonemSuzgeci): boolean {
  if (!aramayaUyar(o, s.arama)) return false
  if (s.harf !== null && (o.harf !== s.harf || o.sinavlaraGirmedi)) return false
  switch (s.durum) {
    case 'tumu':
      return true
    case 'girmedi':
      return o.sinavlaraGirmedi
    case 'eksik':
      return o.eksikListeler.length > 0
    default:
      return !o.sinavlaraGirmedi && o.durum === s.durum
  }
}

function deger(o: DonemOgrencisi, anahtar: DonemSiralamaAnahtari, harfSirasi: string[]): string | number | null {
  switch (anahtar) {
    case 'no':
      return o.ogrenciNo
    case 'ad':
      return o.adSoyad
    case 'harf':
      return harfSirasi.indexOf(o.harf)
    case 'agirlikli':
      return o.agirlikli
    default:
      return o[anahtar]
  }
}

/** Süzer ve sıralar; boş değerler (girmedi, GANO yok) her yönde sona kalır, eşitlikte numara sırası. */
export function donemListesi(
  ogrenciler: DonemOgrencisi[],
  suzgec: DonemSuzgeci,
  siralama: DonemSiralama,
  harfSirasi: string[],
): DonemOgrencisi[] {
  const yon = siralama.artan ? 1 : -1
  return ogrenciler
    .filter((o) => suzgeceUyar(o, suzgec))
    .sort((a, b) => {
      const x = deger(a, siralama.anahtar, harfSirasi)
      const y = deger(b, siralama.anahtar, harfSirasi)
      if (x === null || y === null) {
        if (x !== y) return x === null ? 1 : -1
        return a.ogrenciNo.localeCompare(b.ogrenciNo)
      }
      const fark = typeof x === 'string' && typeof y === 'string' ? x.localeCompare(y, 'tr-TR') : Number(x) - Number(y)
      return fark !== 0 ? fark * yon : a.ogrenciNo.localeCompare(b.ogrenciNo)
    })
}

/** GANO hücresi: "2,60" / "2.6" kabul, boş = sil; 0–4 dışı hata. */
export function ganoAyristir(metin: string): { gano: number | null } | { hata: string } {
  const temiz = metin.trim().replace(',', '.')
  if (temiz === '') return { gano: null }
  const sayi = Number(temiz)
  if (!Number.isFinite(sayi) || !/^\d+(\.\d+)?$/.test(temiz)) return { hata: 'GANO sayı olmalıdır (örn. 2,60).' }
  if (sayi < 0 || sayi > 4) return { hata: 'GANO 0 ile 4 arasında olmalıdır.' }
  return { gano: Math.round(sayi * 100) / 100 }
}

export const ganoYaz = (gano: number | null) => (gano === null ? '' : gano.toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }))

/** Ortalamanın düştüğü %10'luk aralık (histogramda vurgulanır). */
export const ortalamaAraligi = (ortalama: number | null) => (ortalama === null ? null : Math.min(Math.floor(ortalama / 10), 9))
