/** Sunucudaki SinavDosyasi.EnBuyukBoyut ile aynı. */
export const DOSYA_EN_BUYUK = 5 * 1024 * 1024

export const boyutBicimi = (bayt: number) =>
  bayt < 1024 ? `${bayt} B` : bayt < 1024 * 1024 ? `${(bayt / 1024).toFixed(1)} KB` : `${(bayt / 1024 / 1024).toFixed(1)} MB`
