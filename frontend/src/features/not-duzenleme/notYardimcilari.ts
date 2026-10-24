import { aramayaUyar } from '@/features/coktan-secmeli/eslestirmeYardimcilari'
import type { EkNotKalemi, EkNotTuru, NotSatiri } from './types'

export const kalemTuruAdi: Record<EkNotTuru, string> = { EkPuan: 'Ek puan', AgirlikliNot: 'Ağırlıklı not' }

/** Tablo ve Excel başlığı: "Proje (%30)", "Sunum (ek puan)". */
export function kalemBasligi(k: Pick<EkNotKalemi, 'ad' | 'tur' | 'agirlik'>): string {
  return k.tur === 'AgirlikliNot' ? `${k.ad} (%${sayiYaz(k.agirlik ?? 0)})` : `${k.ad} (ek puan)`
}

const bicim = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 2 })

/** Türkçe ondalık (12,5); boşsa "–". */
export function sayiYaz(n: number | null | undefined): string {
  return n === null || n === undefined ? '–' : bicim.format(n)
}

/** "12,5", "12.5", "+5", "-5" kabul edilir; boş metin değeri siler (null). */
export function degerAyristir(metin: string, enAz: number, enFazla: number): { deger: number | null } | { hata: string } {
  const temiz = metin.trim().replace(',', '.')
  if (temiz === '') return { deger: null }
  if (!/^[+-]?\d+(\.\d+)?$/.test(temiz)) return { hata: 'Sayı girin (örn. 12,5).' }
  const deger = Number(temiz)
  if (deger < enAz || deger > enFazla) return { hata: `${sayiYaz(enAz)} ile ${sayiYaz(enFazla)} arasında olmalı.` }
  return { deger: Math.round(deger * 100) / 100 }
}

/** Kalem eklenince ya da düzenlenince ağırlıklı kalemlerin yeni toplamı. */
export function yeniAgirlikToplami(kalemler: EkNotKalemi[], duzenlenenId: string | null, tur: EkNotTuru, agirlik: number | null): number {
  const digerleri = kalemler.filter((k) => k.id !== duzenlenenId).reduce((t, k) => t + (k.agirlik ?? 0), 0)
  return digerleri + (tur === 'AgirlikliNot' ? (agirlik ?? 0) : 0)
}

/** Ağırlıklar toplamı %100 olursa sınav puanı nota katılmaz: kaydetmeden önce sorulur (GEREKSINIMLER §7.4). */
export const SINAV_PUANI_KATILMAZ_UYARISI = 'Sınav puanı nota hiç katılmayacak, emin misiniz?'

export const sinavPuaniKatilmazMi = (agirlikToplami: number) => agirlikToplami === 100

/** Sunucudaki EkNotKurali ile aynı mesaj; toplam %100'ü aşıyorsa kaydedilmez. */
export const agirlikToplamiHatasi = (agirlikToplami: number): string | null =>
  agirlikToplami > 100 ? `Ağırlıklı kalemlerin toplamı %100'ü geçemez (şu an %${sayiYaz(agirlikToplami)}).` : null

export type SiralamaAnahtari = 'no' | 'ad' | 'ham' | 'duzeltilmis' | `kalem:${string}`
export type Siralama = { anahtar: SiralamaAnahtari; artan: boolean }

function siraDegeri(s: NotSatiri, anahtar: SiralamaAnahtari): string | number {
  switch (anahtar) {
    case 'no':
      return s.ogrenciNo
    case 'ad':
      return s.adSoyad
    case 'ham':
      return s.hamPuan
    case 'duzeltilmis':
      return s.duzeltilmisPuan
    default:
      // Değeri girilmemiş öğrenciler, artan sıralamada da sona kalsın diye en küçükten küçük sayılır.
      return s.kalemler[anahtar.slice('kalem:'.length)] ?? Number.NEGATIVE_INFINITY
  }
}

/** Arama (numara/ad, Türkçe harf duyarsız) ve sıralama; eşitlikte numara sırası korunur. */
export function tabloyuSuz(satirlar: NotSatiri[], arama: string, siralama: Siralama): NotSatiri[] {
  const yon = siralama.artan ? 1 : -1
  return satirlar
    .filter((s) => aramayaUyar(s, arama))
    .sort((a, b) => {
      const x = siraDegeri(a, siralama.anahtar)
      const y = siraDegeri(b, siralama.anahtar)
      const fark = typeof x === 'string' && typeof y === 'string' ? x.localeCompare(y, 'tr-TR') : Number(x) - Number(y)
      return fark !== 0 ? fark * yon : a.ogrenciNo.localeCompare(b.ogrenciNo)
    })
}
