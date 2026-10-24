/**
 * Cevap anahtarının tek satırlık metin biçimi (GEREKSINIMLER §7.2): ABCDE...; çoklu doğru için köşeli parantez
 * (AB[CD]E → 3. soru C veya D), girilmemiş soru için "-". Boşluklar yok sayılır, küçük harf büyür.
 * Sunucudaki Sds.Domain.Sinavlar.AnahtarMetni ile aynı kural; asıl doğrulama sunucudadır.
 */
export const BOS = '-'
const GECERLI = 'ABCDE'

export const gecerliSik = (c: string) => GECERLI.includes(c.toUpperCase()) && c.length === 1

/** Şıkları büyük harfe çevirir, tekrarları atar ve sıralar ("dc" → "CD"); A–E dışını atar. */
export function siklariNormallestir(siklar: string): string {
  return [...new Set([...siklar.toUpperCase()].filter(gecerliSik))].sort().join('')
}

export type AyristirmaSonucu = { cevaplar: string[]; hatalar: string[] }

export function ayristir(metin: string, cokluDogru: boolean): AyristirmaSonucu {
  const cevaplar: string[] = []
  const hatalar: string[] = []

  for (let i = 0; i < metin.length; i++) {
    const c = metin[i]
    if (/\s/.test(c)) continue
    if (c === BOS) {
      cevaplar.push('')
      continue
    }
    if (c === '[') {
      const kapanis = metin.indexOf(']', i + 1)
      if (kapanis < 0) {
        hatalar.push(`${i + 1}. karakterde açılan köşeli parantez kapatılmamış.`)
        break
      }
      const grup = [...metin.slice(i + 1, kapanis)].filter((ch) => !/\s/.test(ch))
      const soruNo = cevaplar.length + 1
      const gecersiz = grup.find((ch) => !gecerliSik(ch))
      if (grup.length === 0) hatalar.push(`${soruNo}. soru: köşeli parantezin içi boş.`)
      else if (gecersiz !== undefined)
        hatalar.push(`${soruNo}. soru: köşeli parantez içinde geçersiz karakter ('${gecersiz}'); yalnızca A–E kullanılabilir.`)
      const siklar = siklariNormallestir(grup.join(''))
      if (!cokluDogru && siklar.length > 1)
        hatalar.push(`${soruNo}. soru: birden fazla doğru şık için "Birden fazla şıkkı doğru kabul et" seçeneğini açın.`)
      cevaplar.push(siklar)
      i = kapanis
      continue
    }
    if (c === ']') {
      hatalar.push(`${i + 1}. karakterde açılmamış bir köşeli parantez kapatılıyor.`)
      continue
    }
    if (!gecerliSik(c)) {
      hatalar.push(`${i + 1}. karakter ('${c}') geçersiz; yalnızca A–E, '-' ve köşeli parantez kullanılabilir.`)
      continue
    }
    cevaplar.push(c.toUpperCase())
  }
  return { cevaplar, hatalar }
}

export function yaz(cevaplar: readonly string[]): string {
  return cevaplar.map((c) => (c.length === 0 ? BOS : c.length === 1 ? c : `[${c}]`)).join('')
}

export function uzunlukUyarisi(bulunan: number, soruSayisi: number): string | null {
  return bulunan === soruSayisi ? null : `Metinde ${bulunan} soru var, soru sayısı ${soruSayisi}.`
}

/** Optik satırının cevapları (A–E ya da "-") anahtar cevaplarına çevrilir. */
export function optiktenAl(optikCevaplari: string): string[] {
  return [...optikCevaplari].map((c) => (gecerliSik(c) ? c.toUpperCase() : ''))
}
