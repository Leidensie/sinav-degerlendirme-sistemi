import { describe, expect, it } from 'vitest'
import { aralikEtiketi, basariSeviyesi, siklariBirlestir } from './analizYardimcilari'

describe('basariSeviyesi', () => {
  it('kırmızı < %50 ≤ sarı < %70 ≤ yeşil', () => {
    expect([0, 49.9, 50, 69.9, 70, 100].map(basariSeviyesi)).toEqual(['dusuk', 'dusuk', 'orta', 'orta', 'yuksek', 'yuksek'])
  })
})

describe('siklariBirlestir', () => {
  const siklar = [
    { kitapcik: 'A', kitapcikSoruNo: 1, dogruSiklar: 'A', ogrenciSayisi: 2, sayilar: { A: 1, B: 0, C: 0, D: 0, E: 0, '-': 1 } },
    { kitapcik: 'B', kitapcikSoruNo: 2, dogruSiklar: 'A', ogrenciSayisi: 1, sayilar: { A: 0, B: 1, C: 0, D: 0, E: 0, '-': 0 } },
  ]

  it('tümünü toplar; doğru şık aynıysa korur', () => {
    const t = siklariBirlestir(siklar, null)
    expect(t.ogrenciSayisi).toBe(3)
    expect(t.sayilar).toEqual({ A: 1, B: 1, C: 0, D: 0, E: 0, '-': 1 })
    expect(t.dogruSiklar).toBe('A')
  })

  it('kitapçıklarda doğru şık farklıysa belirsiz; tek kitapçıkta kendi doğrusu', () => {
    const farkli = [siklar[0], { ...siklar[1], dogruSiklar: 'C' }]
    expect(siklariBirlestir(farkli, null).dogruSiklar).toBeNull()
    expect(siklariBirlestir(farkli, 'B')).toMatchObject({ dogruSiklar: 'C', ogrenciSayisi: 1 })
  })
})

it('aralık etiketi', () => {
  expect(aralikEtiketi(0)).toBe('0–10')
  expect(aralikEtiketi(9)).toBe('90–100')
})
