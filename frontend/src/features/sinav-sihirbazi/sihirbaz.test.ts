import { describe, expect, it } from 'vitest'
import { sihirbazBilgiAnahtari } from './adimlar'
import { sinavTarihiHatasi, sinavTarihiYaz } from './sinavTarihi'

describe('sihirbaz bilgi anahtarı', () => {
  it('her adımın ve iki sınav türünün kendi metni vardır', () => {
    const cs = [1, 2, 3, 4, 5].map((a) => sihirbazBilgiAnahtari(false, a))
    const au = [1, 2, 3, 4, 5].map((a) => sihirbazBilgiAnahtari(true, a))
    expect(cs[1]).toBe('coktanSecmeliCevapAnahtari')
    expect(au[2]).toBe('acikUcluNotYukleme')
    expect(new Set([...cs, ...au]).size).toBe(10)
    expect(sihirbazBilgiAnahtari(false, 9)).toBe('coktanSecmeliOgrenmeCiktilari')
  })
})

describe('sınav tarihi', () => {
  it('raporlardaki biçimde yazılır', () => {
    expect(sinavTarihiYaz('2026-11-04')).toBe('04.11.2026')
    expect(sinavTarihiYaz(null)).toBeNull()
    expect(sinavTarihiYaz('bozuk')).toBeNull()
  })

  it('boş değer temizler; 2000-2099 dışı ve bozuk değer reddedilir', () => {
    expect(sinavTarihiHatasi('')).toBeNull()
    expect(sinavTarihiHatasi('2026-11-14')).toBeNull()
    expect(sinavTarihiHatasi('1999-12-31')).not.toBeNull()
    expect(sinavTarihiHatasi('2100-01-01')).not.toBeNull()
    expect(sinavTarihiHatasi('2026-13-45')).not.toBeNull()
  })
})
