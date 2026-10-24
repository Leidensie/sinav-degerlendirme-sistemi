/** Çoktan seçmeli sihirbazın adımları (GEREKSINIMLER §7). 4 ve 5 sonraki aşamalarda gelecek. */
export const COKTAN_SECMELI_ADIMLARI = ['Dosya Yükleme', 'Cevap Anahtarı', 'Veri Eşleştirme', 'Not Düzenleme', 'Öğrenme Çıktıları']

/** Şu an çalışan son adım. */
export const HAZIR_ADIM_SAYISI = 3

/**
 * Adres çubuğundaki adımı geçerli aralığa çeker: bir adım tamamlanmadan sonrakine geçilmez.
 * İstenmemişse kalınan yerden (tamamlanan son adımın bir sonrası) açılır.
 */
export function gecerliAdim(istenen: number | null, tamamlananAdim: number, hazirAdim = HAZIR_ADIM_SAYISI): number {
  const enFazla = Math.min(tamamlananAdim + 1, hazirAdim)
  if (istenen === null || !Number.isInteger(istenen)) return enFazla
  return Math.max(1, Math.min(istenen, enFazla))
}
