import { describe, expect, it } from 'vitest'
import {
  araligiUygula,
  ciktiUyarilari,
  degistiMi,
  eklemeDenetle,
  eslemeMetniAyristir,
  karsilastirmaAnahtari,
  tekrarEdenler,
  yonelmeEki,
  yuzde,
} from './ciktiYardimcilari'
import type { TaslakCikti } from './types'

const taslak = (aciklama: string, sorular: number[] = [], ogrenmeCiktisiId: string | null = null): TaslakCikti => ({
  anahtar: aciklama,
  ogrenmeCiktisiId,
  aciklama,
  sorular,
})

describe('karsilastirmaAnahtari', () => {
  it('Türkçe harf, büyük/küçük harf, boşluk ve noktalama farkını yok sayar', () => {
    expect(karsilastirmaAnahtari('Problem çözer.')).toBe(karsilastirmaAnahtari('problem   ÇÖZER'))
    expect(karsilastirmaAnahtari('Veri yapılarını açıklar')).toBe('VERIYAPILARINIACIKLAR')
  })
})

describe('eklemeDenetle', () => {
  const katalog = [{ id: 'k1', aciklama: 'Problem çözer', kullanimlar: ['2026-2027 Güz · Vize'] }]

  it('aynı metin katalogdaysa mevcut çıktıyı önerir', () => {
    expect(eklemeDenetle('problem cozer', [], katalog)).toEqual({ tur: 'katalogda', cikti: katalog[0] })
  })

  it('katalogdaki çıktı listede zaten kullanılıyorsa önermez, listede aynı metin varsa engeller', () => {
    expect(eklemeDenetle('Problem çözer', [taslak('Başka', [], 'k1')], katalog)).toEqual({ tur: 'yeni' })
    expect(eklemeDenetle('PROBLEM ÇÖZER!', [taslak('A'), taslak('Problem çözer')], katalog)).toEqual({ tur: 'listede', kod: 'ÖÇ2' })
  })

  it('boş metin ve yeni metin', () => {
    expect(eklemeDenetle('  . ', [], katalog)).toEqual({ tur: 'bos' })
    expect(eklemeDenetle('Kod yazar', [], katalog)).toEqual({ tur: 'yeni' })
  })
})

describe('matris', () => {
  it('sürükleyerek aralık ekler ve çıkarır (iki yönde)', () => {
    expect(araligiUygula([1, 9], 5, 3, true)).toEqual([1, 3, 4, 5, 9])
    expect(araligiUygula([1, 2, 3, 4], 2, 3, false)).toEqual([1, 4])
  })

  it('bağlanmamış soruları ve sorusuz çıktıları bulur', () => {
    expect(ciktiUyarilari([taslak('A', [1, 2]), taslak('B')], 4)).toEqual({ bagsizSorular: [3, 4], sorusuzKodlar: ['ÖÇ2'] })
    expect(ciktiUyarilari([], 4)).toEqual({ bagsizSorular: [], sorusuzKodlar: [] })
  })

  it('kaydedilmemiş değişikliği bulur', () => {
    const sunucu = [{ id: '1', ogrenmeCiktisiId: 'k1', sira: 1, kod: 'ÖÇ1', aciklama: 'A', sorular: [1], toplamPuan: 4 }]
    expect(degistiMi([taslak('A', [1], 'k1')], sunucu)).toBe(false)
    expect(degistiMi([taslak('A', [1, 2], 'k1')], sunucu)).toBe(true)
    expect(degistiMi([], sunucu)).toBe(true)
  })
})

describe('kitapçık eşlemesi', () => {
  it('metinden ayrıştırır', () => {
    expect(eslemeMetniAyristir('3, 1 2', 3)).toEqual({ degerler: [3, 1, 2] })
    expect(eslemeMetniAyristir('3,1', 3)).toEqual({ hata: '3 numara bekleniyordu, 2 girildi.' })
    expect(eslemeMetniAyristir('3,1,a', 3)).toHaveProperty('hata')
    expect(eslemeMetniAyristir('3,1,4', 3)).toHaveProperty('hata')
  })

  it('tekrar eden numaraları bulur', () => {
    expect([...tekrarEdenler([1, 2, 2, null, null, 1])]).toEqual([2, 1])
  })
})

describe('gösterim', () => {
  it('yönelme eki', () => {
    expect([1, 2, 4, 6, 9, 10, 12, 20, 30, 70].map((n) => `ÖÇ${n}${yonelmeEki(n)}`)).toEqual([
      "ÖÇ1'e",
      "ÖÇ2'ye",
      "ÖÇ4'e",
      "ÖÇ6'ya",
      "ÖÇ9'a",
      "ÖÇ10'a",
      "ÖÇ12'ye",
      "ÖÇ20'ye",
      "ÖÇ30'a",
      "ÖÇ70'e",
    ])
  })

  it('yüzde tek ondalık', () => {
    expect(yuzde(54.76190476)).toBe('%54,8')
    expect(yuzde(null)).toBe('–')
  })
})
