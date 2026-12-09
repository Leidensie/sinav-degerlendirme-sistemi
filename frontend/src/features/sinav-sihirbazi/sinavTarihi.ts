/** "2026-11-14" → "14.11.2026" (raporlardaki biçim). Boş ya da bozuk değerde null. */
export function sinavTarihiYaz(iso: string | null | undefined): string | null {
  const m = iso ? /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso) : null
  return m ? `${m[3]}.${m[2]}.${m[1]}` : null
}

export const SINAV_TARIHI_EN_ERKEN = '2000-01-01'
export const SINAV_TARIHI_EN_GEC = '2099-12-31'

/** Tarih kutusundaki değer: boş (temizle) ya da 2000–2099 arası geçerli bir gün; tarayıcı yarım girişte boş verir. */
export function sinavTarihiHatasi(deger: string): string | null {
  if (deger === '') return null
  if (!/^\d{4}-\d{2}-\d{2}$/.test(deger) || Number.isNaN(Date.parse(deger))) return 'Geçerli bir tarih girin.'
  if (deger < SINAV_TARIHI_EN_ERKEN || deger > SINAV_TARIHI_EN_GEC) return 'Sınav tarihi 2000-2099 arasında olmalıdır.'
  return null
}
