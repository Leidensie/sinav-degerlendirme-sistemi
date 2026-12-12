import type { Kullanici } from '@/features/auth/types'
import { rolVar } from '@/features/auth/yonlendirme'
import type { TurAdimi, TurAnahtari } from './turMetinleri'

/** Her turun açıldığı sayfa (çalışma alanının giriş sayfası). */
export const TUR_SAYFALARI: Record<TurAnahtari, string> = {
  ogretimElemani: '/dersler',
  yardimci: '/dersler',
  bolumBaskani: '/bolum/dersler',
  dekanlik: '/yonetim/bolumler',
}

/** Sayfaya ait tur: kullanıcının o çalışma alanına girme rolü yoksa ya da sayfa bir turun giriş sayfası değilse yok. */
export function sayfaninTuru(kullanici: Kullanici, yol: string): TurAnahtari | null {
  const y = yol.replace(/\/+$/, '') || '/'
  if (y === TUR_SAYFALARI.dekanlik) return rolVar(kullanici, 'Dekanlik') ? 'dekanlik' : null
  if (y === TUR_SAYFALARI.bolumBaskani) return rolVar(kullanici, 'BolumBaskani') ? 'bolumBaskani' : null
  if (y === '/dersler') {
    // Hem eğitmen hem yardımcı olan kullanıcıya eğitmen turu (yardımcının yapabildiklerini de kapsar).
    if (rolVar(kullanici, 'OgretimElemani')) return 'ogretimElemani'
    if (rolVar(kullanici, 'Yardimci')) return 'yardimci'
  }
  return null
}

/**
 * Kullanıcı menüsündeki "Turu Başlat": bulunulan çalışma alanının turu; alan dışındaki sayfalarda (ders sayfası, sihirbaz,
 * analiz, işlem kayıtlarım) kullanıcının ilk çalışma alanının turu.
 */
export function menudenTur(kullanici: Kullanici, yol: string): TurAnahtari | null {
  const adaylar: TurAnahtari[] = []
  if (yol.startsWith('/yonetim')) adaylar.push('dekanlik')
  if (yol.startsWith('/bolum')) adaylar.push('bolumBaskani')
  adaylar.push('ogretimElemani', 'yardimci', 'bolumBaskani', 'dekanlik')
  return adaylar.find((a) => sayfaninTuru(kullanici, TUR_SAYFALARI[a]) === a) ?? null
}

/** Sayfa açıldığında başlatılacak tur: menüden istenmişse her zaman, yoksa bu kullanıcı turu daha önce görmediyse bir kez. */
export function baslatilacakTur(
  kullanici: Kullanici,
  yol: string,
  istenen: TurAnahtari | undefined,
  gorulduMu: (anahtar: TurAnahtari) => boolean,
): TurAnahtari | null {
  const anahtar = sayfaninTuru(kullanici, yol)
  if (!anahtar) return null
  if (istenen === anahtar) return anahtar
  return gorulduMu(anahtar) ? null : anahtar
}

// Görülme durumu tarayıcıda, kullanıcı ve tur bazında saklanır (aynı bilgisayarı kullanan iki kişi birbirini etkilemez).
type Depo = Pick<Storage, 'getItem' | 'setItem'>

export const turDepoAnahtari = (kullaniciId: string, anahtar: TurAnahtari) => `sds.tur.${kullaniciId}.${anahtar}`

function tarayiciDeposu(): Depo | null {
  try {
    return typeof window === 'undefined' ? null : window.localStorage
  } catch {
    return null
  }
}

/** Depolama okunamıyorsa görülmüş sayılır: her sayfa açılışında turun yeniden çıkması daha rahatsız edicidir. */
export function turGorulduMu(kullaniciId: string, anahtar: TurAnahtari, depo: Depo | null = tarayiciDeposu()): boolean {
  if (!depo) return true
  try {
    return depo.getItem(turDepoAnahtari(kullaniciId, anahtar)) !== null
  } catch {
    return true
  }
}

export function turGorulduYaz(kullaniciId: string, anahtar: TurAnahtari, depo: Depo | null = tarayiciDeposu()): void {
  try {
    depo?.setItem(turDepoAnahtari(kullaniciId, anahtar), new Date().toISOString())
  } catch {
    // Depolama kapalıysa (gizli pencere vb.) tur bir sonraki oturumda yeniden açılabilir.
  }
}

/** "Turu Başlat"ın gezinme durumu (React Router state). Her basışta yeni numara, aynı sayfadayken de tur yeniden başlar. */
export type TurIstegi = { turBaslat: TurAnahtari; istekNo: number }

export function turIstegiOku(durum: unknown): TurIstegi | null {
  if (typeof durum !== 'object' || durum === null || !('turBaslat' in durum) || !('istekNo' in durum)) return null
  const { turBaslat, istekNo } = durum as Record<string, unknown>
  return typeof turBaslat === 'string' && typeof istekNo === 'number' && turBaslat in TUR_SAYFALARI
    ? { turBaslat: turBaslat as TurAnahtari, istekNo }
    : null
}

/**
 * Gösterilecek adımlar: hedefi bulunan adım öğeyi vurgular, bulunamayan adım ortada açılır, `yoksaAtla` verilmiş ve hedefi
 * olmayan adım atlanır. `bul` görünür öğeyi döner (yoksa null).
 */
export function gosterilecekAdimlar<T>(adimlar: readonly TurAdimi[], bul: (hedef: string) => T | null) {
  return adimlar.flatMap((a) => {
    const oge = a.hedef ? bul(a.hedef) : null
    if (a.hedef && !oge && a.yoksaAtla) return []
    return [{ oge: oge ?? undefined, baslik: a.baslik, metin: a.metin }]
  })
}

/** Sayfa verisi yüklendi mi: atlanabilir olmayan tüm hedefler bulunduysa tur beklemeden başlar. */
export const hedeflerHazirMi = (adimlar: readonly TurAdimi[], bul: (hedef: string) => unknown) =>
  adimlar.every((a) => !a.hedef || a.yoksaAtla || bul(a.hedef) !== null)
