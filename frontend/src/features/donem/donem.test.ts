import { describe, expect, it } from 'vitest'
import { donemListesi, ortalamaAraligi, suzgeceUyar, type DonemSuzgeci } from './donemYardimcilari'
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
  eksikListeler: [],
  ...ek,
})

const liste = [
  ogrenci('240000001', 'Ali Şen', 62, 'CC', 'Gecti'),
  ogrenci('240000002', 'Çağrı Öz', 56, 'DC', 'Sartli'),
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
  })
})

it('ortalamanın histogram aralığı (100 son aralıkta)', () => {
  expect(ortalamaAraligi(64.57)).toBe(6)
  expect(ortalamaAraligi(100)).toBe(9)
  expect(ortalamaAraligi(null)).toBeNull()
})
