import { describe, expect, it } from 'vitest'
import { bilgiAcikMi, bilgiDepoAnahtari, bilgiDurumuYaz } from './bilgiDurumu'
import { BILGI_METINLERI, BILGI_SAYFA_ADLARI, type BilgiAnahtari } from './bilgiMetinleri'

const metinler = Object.entries(BILGI_METINLERI) as [BilgiAnahtari, string][]

// Sayılardaki ve dosya uzantılarındaki noktalar cümle sonu sayılmaz (".txt", "2.5").
const cumleSayisi = (m: string) => m.split(/[.?](?=\s|$)/).filter((p) => p.trim().length > 0).length

const YASAK_SOZCUKLER = ['harika', 'kolayca', 'sizin için', 'güçlü', 'akıllı', 'sorunsuz', 'tek tıkla', 'hızlıca', 'mükemmel', 'muhteşem']

describe('bilgi metinleri', () => {
  it.each(metinler)('%s: 2-4 cümle', (_, m) => {
    expect(cumleSayisi(m)).toBeGreaterThanOrEqual(2)
    expect(cumleSayisi(m)).toBeLessThanOrEqual(4)
  })

  it.each(metinler)('%s: ünlem, emoji, madde işareti, kalın yazı, uzun tire yok', (_, m) => {
    expect(m).not.toMatch(/[!—–•*#]/)
    expect(m).not.toMatch(/\p{Extended_Pictographic}/u)
    expect(m).not.toMatch(/^\s*-/m)
  })

  it.each(metinler)('%s: pazarlama sözcüğü yok', (_, m) => {
    const kucuk = m.toLocaleLowerCase('tr')
    for (const s of YASAK_SOZCUKLER) expect(kucuk).not.toContain(s)
  })

  it('her metnin sayfa adı var', () => {
    expect(Object.keys(BILGI_SAYFA_ADLARI).sort()).toEqual(Object.keys(BILGI_METINLERI).sort())
  })
})

describe('bilgi kutusu durumu', () => {
  const depo = () => {
    const m = new Map<string, string>()
    return { getItem: (k: string) => m.get(k) ?? null, setItem: (k: string, v: string) => void m.set(k, v), m }
  }

  it('kayıt yoksa açık gelir, kapatılınca sayfa bazında kapalı kalır', () => {
    const d = depo()
    expect(bilgiAcikMi('dersPanosu', d)).toBe(true)
    bilgiDurumuYaz('dersPanosu', false, d)
    expect(bilgiAcikMi('dersPanosu', d)).toBe(false)
    expect(bilgiAcikMi('dersSayfasi', d)).toBe(true)
    expect(d.m.get(bilgiDepoAnahtari('dersPanosu'))).toBe('0')
    bilgiDurumuYaz('dersPanosu', true, d)
    expect(bilgiAcikMi('dersPanosu', d)).toBe(true)
  })

  it('depolama yoksa ya da hata verirse açık sayılır', () => {
    expect(bilgiAcikMi('giris', null)).toBe(true)
    const bozuk = {
      getItem: () => {
        throw new Error('kapalı')
      },
      setItem: () => {
        throw new Error('kapalı')
      },
    }
    expect(bilgiAcikMi('giris', bozuk)).toBe(true)
    expect(() => bilgiDurumuYaz('giris', false, bozuk)).not.toThrow()
  })
})

describe('sihirbaz bilgi anahtarı', () => {
  it('her adımın ve iki sınav türünün kendi metni vardır', async () => {
    const { sihirbazBilgiAnahtari } = await import('@/features/sinav-sihirbazi/adimlar')
    const cs = [1, 2, 3, 4, 5].map((a) => sihirbazBilgiAnahtari(false, a))
    const au = [1, 2, 3, 4, 5].map((a) => sihirbazBilgiAnahtari(true, a))
    expect(cs[1]).toBe('coktanSecmeliCevapAnahtari')
    expect(au[2]).toBe('acikUcluNotYukleme')
    expect(new Set([...cs, ...au]).size).toBe(10)
    expect(sihirbazBilgiAnahtari(false, 9)).toBe('coktanSecmeliOgrenmeCiktilari')
  })
})
