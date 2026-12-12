import { describe, expect, it } from 'vitest'
import type { AnahtarFormu } from '@/features/coktan-secmeli/types'
import type { SoruMetni } from './api'
import { ciktiOnerileriniUygula, kitapciktanAnahtar, onerileriUygula, sikEslemesiHatasi } from './yapayZekaYardimcilari'

const soru = (soruNo: number, dogruCevap: string | null, puan: number | null = null): SoruMetni => ({
  soruNo,
  metin: `Soru ${soruNo}`,
  secenekler: { A: 'a', B: 'b', C: 'c', D: 'd' },
  dogruCevap,
  puan,
  okunamadi: false,
})

const form = (o: Partial<AnahtarFormu> = {}): AnahtarFormu => ({
  maksPuan: 100,
  soruSayisi: 3,
  kitapcikSayisi: 2,
  dinamikPuan: true,
  cokluDogru: false,
  kitapciklar: [
    { kitapcik: 'A', kaynakSatirNo: 5, cevaplar: ['A', 'B', 'C'], puanlar: [] },
    { kitapcik: 'B', kaynakSatirNo: null, cevaplar: ['', '', ''], puanlar: [] },
  ],
  ...o,
})

describe('kitapçıktan anahtar', () => {
  it('işaretli doğru cevaplar yazılır, işaretsiz soruda eski cevap kalır, optik satırı bırakılır', () => {
    const { form: yeni, cevapsiz } = kitapciktanAnahtar(form(), 'A', [soru(1, 'd'), soru(2, null), soru(3, 'cb')], false)
    expect(yeni.kitapciklar[0]).toMatchObject({ cevaplar: ['D', 'B', 'BC'], kaynakSatirNo: null })
    expect(yeni.kitapciklar[1].cevaplar).toEqual(['', '', ''])
    expect(cevapsiz).toEqual([2])
  })

  it('soru sayısı farklıysa istenirse uyarlanır; elle puanda kitapçıktaki puanlar alınır', () => {
    const f = form({ dinamikPuan: false, kitapciklar: [{ kitapcik: 'A', kaynakSatirNo: null, cevaplar: ['', '', ''], puanlar: [30, 30, 40] }] })
    const { form: yeni } = kitapciktanAnahtar(f, 'A', [soru(1, 'A', 25), soru(2, 'B', 25), soru(3, 'C'), soru(4, 'D', 25)], true)
    expect(yeni.soruSayisi).toBe(4)
    expect(yeni.kitapciklar[0].cevaplar).toEqual(['A', 'B', 'C', 'D'])
    expect(yeni.kitapciklar[0].puanlar).toEqual([25, 25, 40, 25])
  })

  it('soru sayısı uyarlanmazsa fazla sorular atılır', () => {
    const { form: yeni } = kitapciktanAnahtar(form(), 'B', [soru(1, 'A'), soru(2, 'B'), soru(3, 'C'), soru(4, 'D')], false)
    expect(yeni.soruSayisi).toBe(3)
    expect(yeni.kitapciklar[1].cevaplar).toEqual(['A', 'B', 'C'])
  })
})

describe('şık eşlemesi', () => {
  it('boş geçerli, ilk k harfin permütasyonu olmalı', () => {
    expect(sikEslemesiHatasi('')).toBeNull()
    expect(sikEslemesiHatasi('cabd')).toBeNull()
    expect(sikEslemesiHatasi('AAB')).not.toBeNull()
    expect(sikEslemesiHatasi('ABF')).not.toBeNull()
    expect(sikEslemesiHatasi('A')).not.toBeNull()
  })
})

describe('eşleme önerisini uygula', () => {
  it('önerilen A numarası ve şık eşlemesi yazılır, önerisi olmayan soru değişmez', () => {
    const sonuc = onerileriUygula([2, 1, 3], ['', '', ''], [
      { kitapcikSoruNo: 1, aSoruNo: 3, sikEslemesi: 'BACD', gerekce: null },
      { kitapcikSoruNo: 3, aSoruNo: null, sikEslemesi: null, gerekce: null },
    ])
    expect(sonuc).toEqual({ asorulari: [3, 1, 3], sikler: ['BACD', '', ''] })
  })
})

describe('çıktı önerisini uygula', () => {
  const taslak = [
    { anahtar: 'a', ogrenmeCiktisiId: null, aciklama: 'Bir', sorular: [5] },
    { anahtar: 'b', ogrenmeCiktisiId: null, aciklama: 'İki', sorular: [] },
  ]

  it('kabul edilen önerilerin soruları çıktıya eklenir, mevcut bağlar korunur', () => {
    const yeni = ciktiOnerileriniUygula(taslak, [
      { soruNo: 1, birincil: 1, ikincil: 2, gerekce: null },
      { soruNo: 5, birincil: 2, ikincil: null, gerekce: null },
      { soruNo: 3, birincil: 9, ikincil: null, gerekce: null },
    ])
    expect(yeni.map((c) => c.sorular)).toEqual([[1, 5], [1, 5]])
    expect(taslak[0].sorular).toEqual([5])
  })
})
