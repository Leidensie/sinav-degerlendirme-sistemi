/** Çoktan seçmeli sihirbazın adımları (GEREKSINIMLER §7). */
export const COKTAN_SECMELI_ADIMLARI = ['Dosya Yükleme', 'Cevap Anahtarı', 'Veri Eşleştirme', 'Not Düzenleme', 'Öğrenme Çıktıları']

/** Açık uçlu sihirbazın adımları (GEREKSINIMLER §8); 4. ve 5. adım ortak bileşenlerdir. */
export const ACIK_UCLU_ADIMLARI = ['Sınıf Listesi', 'Soru Sayısı', 'Not Yükleme', 'Not Düzenleme', 'Öğrenme Çıktıları']

/** Şu an çalışan son adım. */
export const HAZIR_ADIM_SAYISI = 5

/**
 * Adres çubuğundaki adımı geçerli aralığa çeker: bir adım tamamlanmadan sonrakine geçilmez.
 * İstenmemişse kalınan yerden (tamamlanan son adımın bir sonrası) açılır.
 */
export function gecerliAdim(istenen: number | null, tamamlananAdim: number, hazirAdim = HAZIR_ADIM_SAYISI): number {
  const enFazla = Math.min(tamamlananAdim + 1, hazirAdim)
  if (istenen === null || !Number.isInteger(istenen)) return enFazla
  return Math.max(1, Math.min(istenen, enFazla))
}
