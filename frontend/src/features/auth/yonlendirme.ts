import type { Kullanici, Rol } from './types'

export function rolVar(kullanici: Kullanici, rol: Rol): boolean {
  return kullanici.roller.includes(rol)
}

/**
 * Girişten sonra gidilecek sayfa (GEREKSINIMLER §4): şifre değiştirmesi gereken → şifre değiştirme,
 * öğretim üyesi (yöneticiliği olsa da) → ders panosu, yalnız admin → yönetim paneli.
 */
export function anaSayfaYolu(kullanici: Kullanici): string {
  if (kullanici.mustChangePassword) return '/sifre-degistir'
  if (rolVar(kullanici, 'OgretimUyesi')) return '/dersler'
  return '/yonetim'
}

export function basHarfler(adSoyad: string): string {
  const parcalar = adSoyad.trim().split(/\s+/).filter(Boolean)
  if (parcalar.length === 0) return '?'
  const ilk = parcalar[0][0]
  const son = parcalar.length > 1 ? parcalar[parcalar.length - 1][0] : ''
  return (ilk + son).toLocaleUpperCase('tr-TR')
}
