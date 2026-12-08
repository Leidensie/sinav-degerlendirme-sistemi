import { describe, expect, it } from 'vitest'
import { donemListesi, ganoAyristir, ortalamaAraligi, suzgeceUyar, type DonemSuzgeci } from './donemYardimcilari'
import type { DonemOgrencisi } from './types'

const HARFLER = ['AA', 'BA', 'BB', 'CB', 'CC', 'DC', 'FF']

const ogrenci = (no: string, ad: string, agirlikli: number, harf: string, durum: DonemOgrencisi['durum'], ek: Partial<DonemOgrencisi> = {}): DonemOgrencisi => ({
  ogrenciNo: no,
  adSoyad: ad,
  vize: 50,
  final: 50,
  butunleme: null,
  etkin: 50,
  etkinSinav: 'Final',
  agirlikli,
  harf,
  durum,
  sinavlaraGirmedi: false,
  ganoIleKarar: false,
  gano: null,
  eksikListeler: [],
  ...ek,
})

const liste = [
  ogrenci('240000001', 'Ali Şen', 62, 'CC', 'Gecti'),
  ogrenci('240000002', 'Çağrı Öz', 56, 'DC', 'Sartli', { gano: 2.4 }),
  ogrenci('240000003', 'İpek Ay', 36, 'FF', 'Kaldi', { final: null }),
  ogrenci('240000004', 'Oya Su', 0, 'FF', 'Kaldi', { vize: null, final: null, etkin: null, sinavlaraGirmedi: true }),
  ogrenci('240000005', 'Ece Al', 48, 'FF', 'Kaldi', { vize: null, eksikListeler: ['Vize'] }),
]

const suz = (s: Partial<DonemSuzgeci>) => liste.filter((o) => suzgeceUyar(o, { arama: '', harf: null, durum: 'tumu', ...s })).map((o) => o.ogrenciNo)

describe('dönem listesi süzgeçleri', () => {
  it('"Kaldı" sınavlara girip kalanlardır; hiçbir sınava girmeyenler ayrı süzgeçtedir', () => {
    expect(suz({ durum: 'Kaldi' })).toEqual(['240000003', '240000005'])
    expect(suz({ durum: 'girmedi' })).toEqual(['240000004'])
    expect(suz({ durum: 'Sartli' })).toEqual(['240000002'])
  })

  it('harf süzgeci (grafikteki gibi) yalnız sınavlara girenleri gösterir', () => {
    expect(suz({ harf: 'FF' })).toEqual(['240000003', '240000005'])
  })

  it('eksik liste süzgeci yalnızca bazı sınav listelerinde olanları gösterir', () => {
    expect(suz({ durum: 'eksik' })).toEqual(['240000005'])
  })

  it('arama Türkçe harf duyarsızdır ve süzgeçlerle birleşir', () => {
    expect(suz({ arama: 'çağ' })).toEqual(['240000002'])
    expect(suz({ arama: 'ipek', durum: 'Gecti' })).toEqual([])
  })
})

describe('dönem listesi sıralama', () => {
  it('harf şema sırasıyla, boş değerler her yönde sona', () => {
    const tum: DonemSuzgeci = { arama: '', harf: null, durum: 'tumu' }
    expect(donemListesi(liste, tum, { anahtar: 'harf', artan: true }, HARFLER).map((o) => o.harf)).toEqual(['CC', 'DC', 'FF', 'FF', 'FF'])
    expect(donemListesi(liste, tum, { anahtar: 'final', artan: false }, HARFLER).map((o) => o.ogrenciNo)).toEqual([
      '240000001',
      '240000002',
      '240000005',
      '240000003',
      '240000004',
    ])
    expect(donemListesi(liste, tum, { anahtar: 'agirlikli', artan: false }, HARFLER)[0].ogrenciNo).toBe('240000001')
    expect(donemListesi(liste, tum, { anahtar: 'gano', artan: true }, HARFLER)[0].ogrenciNo).toBe('240000002')
  })
})

describe('GANO girişi', () => {
  it('virgül ve nokta kabul eder, boş siler, aralık dışını reddeder', () => {
    expect(ganoAyristir('2,60')).toEqual({ gano: 2.6 })
    expect(ganoAyristir(' 3.456 ')).toEqual({ gano: 3.46 })
    expect(ganoAyristir('')).toEqual({ gano: null })
    expect(ganoAyristir('4,5')).toHaveProperty('hata')
    expect(ganoAyristir('abc')).toHaveProperty('hata')
    expect(ganoAyristir('-1')).toHaveProperty('hata')
  })
})

it('ortalamanın histogram aralığı (100 son aralıkta)', () => {
  expect(ortalamaAraligi(64.57)).toBe(6)
  expect(ortalamaAraligi(100)).toBe(9)
  expect(ortalamaAraligi(null)).toBeNull()
})
