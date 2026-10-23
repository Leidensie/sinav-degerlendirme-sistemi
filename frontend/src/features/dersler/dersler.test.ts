import { describe, expect, it } from 'vitest'
import { sinavTuruYolu, yoldanSinavFormati, yoldanSinavTuru } from './etiketler'
import { dersIstegi, yeniDersSemasi, type YeniDersFormuGirdisi } from './semalar'
import type { DersOzeti } from './types'
import { donemlereAyir, yilSecenekleri } from './yardimcilar'

const form = (degisiklik: Partial<YeniDersFormuGirdisi> = {}): YeniDersFormuGirdisi => ({
  kod: 'bil301',
  ad: 'Veri Yapıları',
  donem: 'Guz',
  ogretimTuru: '',
  sinif: '',
  ...degisiklik,
})

describe('yeniDersSemasi', () => {
  it('ders kodunu Türkçe kurallarla büyütür ve boşlukları sadeleştirir', () => {
    expect(yeniDersSemasi.parse(form({ kod: '  bil   301 ' })).kod).toBe('BİL 301')
    expect(yeniDersSemasi.parse(form({ kod: 'BIL301' })).kod).toBe('BIL301')
  })

  it('geçersiz kodu ve boş adı reddeder', () => {
    const hatalar = (d: Partial<YeniDersFormuGirdisi>) =>
      yeniDersSemasi.safeParse(form(d)).error?.issues.map((i) => i.message) ?? []
    expect(hatalar({ kod: '' })).toContain('Ders kodu giriniz.')
    expect(hatalar({ kod: 'B' })[0]).toMatch(/2–20 karakter/)
    expect(hatalar({ kod: 'BIL_301' })[0]).toMatch(/yalnızca harf/)
    expect(hatalar({ ad: '   ' })).toContain('Ders adı giriniz.')
  })

  it('boş öğretim türü ve sınıf sunucuya null gider', () => {
    const istek = dersIstegi(yeniDersSemasi.parse(form()), '2026-2027')
    expect(istek).toEqual({
      kod: 'BİL301',
      ad: 'Veri Yapıları',
      yil: '2026-2027',
      donem: 'Guz',
      ogretimTuru: null,
      sinif: null,
    })
    const dolu = dersIstegi(yeniDersSemasi.parse(form({ ogretimTuru: 'IkinciOgretim', sinif: '3' })), '2025-2026')
    expect(dolu.ogretimTuru).toBe('IkinciOgretim')
    expect(dolu.sinif).toBe(3)
  })
})

describe('donemlereAyir', () => {
  const ders = (kod: string, donem: DersOzeti['donem']): DersOzeti => ({
    id: kod,
    kod,
    ad: kod,
    yil: '2026-2027',
    donem,
    ogretimTuru: null,
    sinif: null,
  })

  it('önce Güz sonra Bahar, her dönemde koda göre sıralar; boş dönem de döner', () => {
    const sonuc = donemlereAyir([ders('ÇEV101', 'Guz'), ders('BİL302', 'Guz'), ders('CEV101', 'Guz')])
    expect(sonuc.map((s) => s.donem)).toEqual(['Guz', 'Bahar'])
    expect(sonuc[0].dersler.map((d) => d.kod)).toEqual(['BİL302', 'CEV101', 'ÇEV101'])
    expect(sonuc[1].dersler).toEqual([])
  })
})

describe('yilSecenekleri', () => {
  it('adres çubuğundaki yıl listede yoksa sırasına eklenir', () => {
    expect(yilSecenekleri(['2026-2027', '2025-2026'], '2025-2026')).toEqual(['2026-2027', '2025-2026'])
    expect(yilSecenekleri(['2026-2027', '2020-2021'], '2023-2024')).toEqual(['2026-2027', '2023-2024', '2020-2021'])
  })
})

describe('sınav türü ve formatı yolları', () => {
  it('gidiş-dönüş çevrilir, bilinmeyen yol null olur', () => {
    expect(sinavTuruYolu('Butunleme')).toBe('butunleme')
    expect(yoldanSinavTuru('butunleme')).toBe('Butunleme')
    expect(yoldanSinavTuru('donem')).toBeNull()
    expect(yoldanSinavFormati('acik-uclu')).toBe('AcikUclu')
    expect(yoldanSinavFormati(null)).toBeNull()
  })
})
