/**
 * Kullanıcıya görünen açıklama metinlerinin (bilgi kutuları, tanıtım turları) ortak yazım kuralları.
 * 2-4 kısa cümle, "siz" hitabı, düz ve resmi dil. Emoji, ünlem, noktalı virgül, madde işareti, kalın yazı,
 * uzun tire ve pazarlama sözcükleri kullanılmaz. Testler bu fonksiyonlarla denetler.
 */

export const YASAK_SOZCUKLER = ['harika', 'kolayca', 'sizin için', 'güçlü', 'akıllı', 'sorunsuz', 'tek tıkla', 'hızlıca', 'mükemmel', 'muhteşem']

/** Sayılardaki ve dosya uzantılarındaki noktalar cümle sonu sayılmaz (".txt", "2.5"). */
export const cumleSayisi = (m: string) => m.split(/[.?](?=\s|$)/).filter((p) => p.trim().length > 0).length

/** Cümle sayısı dışındaki kurallara uymayan yönleri döner; boş liste = uygun. Başlıklar için de kullanılır. */
export function isaretHatalari(m: string): string[] {
  const hatalar: string[] = []
  if (/[!—–•*#;]/.test(m)) hatalar.push('ünlem, noktalı virgül, madde işareti, kalın yazı ya da uzun tire var')
  if (/\p{Extended_Pictographic}/u.test(m)) hatalar.push('emoji var')
  if (/^\s*-/m.test(m)) hatalar.push('satır başında tire var')
  const kucuk = m.toLocaleLowerCase('tr')
  for (const s of YASAK_SOZCUKLER) if (kucuk.includes(s)) hatalar.push(`pazarlama sözcüğü: ${s}`)
  return hatalar
}
