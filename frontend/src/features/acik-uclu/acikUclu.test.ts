import { describe, expect, it } from 'vitest'
import { boyutla, esitTamPuanlar, puanOku, soruToplami, yapiHatasi, yapiOzeti } from './acikUclu'

describe('açık uçlu yardımcıları', () => {
  it('puan metni okunur: virgül ve nokta, boş = girmedi, 0 = sıfır', () => {
    expect(puanOku('7,5')).toBe(7.5)
    expect(puanOku(' 12.25 ')).toBe(12.25)
    expect(puanOku('')).toBeNull()
    expect(puanOku('0')).toBe(0)
    expect(puanOku('G')).toBeUndefined()
  })

  it('soru yapısı denetlenir: elle tam puanların toplamı maksimuma eşit olmalı', () => {
    expect(yapiHatasi(10, 100, true, [])).toBeNull()
    expect(yapiHatasi(0, 100, true, [])).toContain('Soru sayısı')
    expect(yapiHatasi(2, 20, false, [5, 15])).toBeNull()
    expect(yapiHatasi(2, 20, false, [5, 10])).toBe('Soru tam puanlarının toplamı 15; maksimum puana (20) eşit olmalıdır.')
    expect(yapiHatasi(2, 20, false, [0, 20])).toContain("0'dan büyük")
  })

  it('eşit dağıtım, boyutlama, toplam ve özet', () => {
    expect(esitTamPuanlar(100, 4)).toEqual([25, 25, 25, 25])
    expect(boyutla([1, 2, 3], 2, 0)).toEqual([1, 2])
    expect(boyutla([1], 3, 0)).toEqual([1, 0, 0])
    expect(soruToplami([7.5, null, 2])).toBe(9.5)
    expect(soruToplami([null, null])).toBeNull()
    expect(soruToplami([0, null])).toBe(0)
    expect(yapiOzeti(10, 100)).toBe('10 soru, maksimum 100 puan olarak tanımlandı')
  })
})
