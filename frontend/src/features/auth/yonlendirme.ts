import type { Kullanici, Rol } from './types'

export function rolVar(kullanici: Kullanici, rol: Rol): boolean {
  return kullanici.roller.includes(rol)
}

export function rollerdenBiriVar(kullanici: Kullanici, roller: readonly Rol[]): boolean {
  return roller.some((r) => kullanici.roller.includes(r))
}

/** Arayüzde görünen rol adları. */
export const ROL_ETIKETLERI: Record<Rol, string> = {
  Dekanlik: 'Dekanlık',
  BolumBaskani: 'Bölüm Başkanı',
  OgretimElemani: 'Öğretim Elemanı',
  Yardimci: 'Yardımcı Öğretim Elemanı',
}

const ROL_SIRASI: Rol[] = ['Dekanlik', 'BolumBaskani', 'OgretimElemani', 'Yardimci']

export const rolEtiketleri = (kullanici: Kullanici) =>
  ROL_SIRASI.filter((r) => rolVar(kullanici, r)).map((r) => ROL_ETIKETLERI[r])

/** Ders panosuna girebilen roller. */
export const DERS_ROLLERI: readonly Rol[] = ['OgretimElemani', 'Yardimci']

/** Rapor ekranlarını açabilecekler (başkan ve Dekanlık yalnız gönderilmiş raporu). */
export const RAPOR_ROLLERI: readonly Rol[] = [...DERS_ROLLERI, 'BolumBaskani', 'Dekanlik']

export type CalismaAlani = { yol: string; etiket: string }

/**
 * Kullanıcının rollerine göre girebileceği ana bölümler (birleşik menü). Sıra, girişten sonra açılan sayfayı da belirler:
 * dersi olan (öğretim elemanı ya da yardımcı) önce ders panosuna, yalnız bölüm başkanı bölüm sayfasına, yalnız Dekanlık yönetime gider.
 */
export function calismaAlanlari(kullanici: Kullanici): CalismaAlani[] {
  const alanlar: CalismaAlani[] = []
  if (rollerdenBiriVar(kullanici, DERS_ROLLERI)) alanlar.push({ yol: '/dersler', etiket: 'Derslerim' })
  if (rolVar(kullanici, 'BolumBaskani')) alanlar.push({ yol: '/bolum', etiket: 'Bölüm Yönetimi' })
  if (rolVar(kullanici, 'Dekanlik')) alanlar.push({ yol: '/yonetim', etiket: 'Dekanlık' })
  return alanlar
}

/** Girişten sonra gidilecek sayfa: şifre değiştirmesi gereken → şifre değiştirme, yoksa ilk çalışma alanı. */
export function anaSayfaYolu(kullanici: Kullanici): string {
  if (kullanici.mustChangePassword) return '/sifre-degistir'
  return calismaAlanlari(kullanici)[0]?.yol ?? '/sifre-degistir'
}

export function basHarfler(adSoyad: string): string {
  const parcalar = adSoyad.trim().split(/\s+/).filter(Boolean)
  if (parcalar.length === 0) return '?'
  const ilk = parcalar[0][0]
  const son = parcalar.length > 1 ? parcalar[parcalar.length - 1][0] : ''
  return (ilk + son).toLocaleUpperCase('tr-TR')
}
