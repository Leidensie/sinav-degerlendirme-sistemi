import { describe, expect, it } from 'vitest'
import { dosyaAdiniOku } from '@/lib/api'
import { agirlikToplamiHatasi, degerAyristir, kalemBasligi, sinavPuaniKatilmazMi, tabloyuSuz, yeniAgirlikToplami } from './notYardimcilari'
import type { EkNotKalemi, NotSatiri } from './types'

const kalem = (id: string, tur: EkNotKalemi['tur'], agirlik: number | null): EkNotKalemi => ({
  id, ad: id, tur, agirlik, sira: 1, degerEnAz: 0, degerEnFazla: 100, degerSayisi: 0,
})

const satir = (ogrenciNo: string, adSoyad: string, duzeltilmisPuan: number, proje: number | null = null): NotSatiri => ({
  id: ogrenciNo, ogrenciNo, adSoyad, durum: 'Girdi', girdi: true, elleGirdi: false, kitapcik: 'A', hesaplananHam: duzeltilmisPuan, hamPuan: duzeltilmisPuan,
  kalemler: { p: proje }, hesaplananDuzeltilmis: duzeltilmisPuan, duzeltilmisPuan,
  hamElle: false, duzeltilmisElle: false, hamDegisti: false, duzeltilmisDegisti: false, harf: null,
})

describe('kalem başlığı', () => {
  it('ağırlıklı notta yüzde, ek puanda tür yazılır', () => {
    expect(kalemBasligi({ ad: 'Proje', tur: 'AgirlikliNot', agirlik: 30 })).toBe('Proje (%30)')
    expect(kalemBasligi({ ad: 'Proje', tur: 'AgirlikliNot', agirlik: 12.5 })).toBe('Proje (%12,5)')
    expect(kalemBasligi({ ad: 'Sunum', tur: 'EkPuan', agirlik: null })).toBe('Sunum (ek puan)')
  })
})

describe('değer ayrıştırma', () => {
  it('virgüllü ve noktalı ondalık, işaretli sayı kabul edilir', () => {
    expect(degerAyristir('12,5', 0, 100)).toEqual({ deger: 12.5 })
    expect(degerAyristir(' 7.25 ', 0, 100)).toEqual({ deger: 7.25 })
    expect(degerAyristir('-5', -100, 100)).toEqual({ deger: -5 })
    expect(degerAyristir('+5', -100, 100)).toEqual({ deger: 5 })
  })

  it('boş metin değeri siler', () => {
    expect(degerAyristir('  ', 0, 100)).toEqual({ deger: null })
  })

  it('aralık dışı ve sayı olmayan değer hatadır', () => {
    expect(degerAyristir('101', 0, 100)).toEqual({ hata: '0 ile 100 arasında olmalı.' })
    expect(degerAyristir('-5', 0, 100)).toHaveProperty('hata')
    expect(degerAyristir('on', 0, 100)).toHaveProperty('hata')
    expect(degerAyristir('1,2,3', 0, 100)).toHaveProperty('hata')
  })
})

describe('ağırlık toplamı', () => {
  const kalemler = [kalem('p', 'AgirlikliNot', 30), kalem('o', 'AgirlikliNot', 20), kalem('b', 'EkPuan', null)]

  it('yeni ağırlıklı kalem eklenir, ek puan ağırlığa sayılmaz', () => {
    expect(yeniAgirlikToplami(kalemler, null, 'AgirlikliNot', 50)).toBe(100)
    expect(yeniAgirlikToplami(kalemler, null, 'EkPuan', 50)).toBe(50)
  })

  it('düzenlenen kalemin eski ağırlığı çıkarılır', () => {
    expect(yeniAgirlikToplami(kalemler, 'p', 'AgirlikliNot', 80)).toBe(100)
    expect(yeniAgirlikToplami(kalemler, 'p', 'EkPuan', null)).toBe(20)
  })

  it('toplam tam %100 olunca sınav puanı nota katılmaz (sorulur); aşarsa hata', () => {
    expect(sinavPuaniKatilmazMi(100)).toBe(true)
    expect(sinavPuaniKatilmazMi(99.5)).toBe(false)
    expect(agirlikToplamiHatasi(100)).toBeNull()
    expect(agirlikToplamiHatasi(110)).toBe("Ağırlıklı kalemlerin toplamı %100'ü geçemez (şu an %110).")
  })
})

describe('tablo süzme ve sıralama', () => {
  const satirlar = [satir('233301016', 'Çağrı Öz', 70, 90), satir('233301014', 'Ali Şen', 85), satir('233301015', 'İpek Ay', 70, 40)]

  it('numara ya da ad ile Türkçe harf duyarsız aranır', () => {
    expect(tabloyuSuz(satirlar, 'çağ', { anahtar: 'no', artan: true }).map((s) => s.ogrenciNo)).toEqual(['233301016'])
    expect(tabloyuSuz(satirlar, 'ipek', { anahtar: 'no', artan: true }).map((s) => s.ogrenciNo)).toEqual(['233301015'])
    expect(tabloyuSuz(satirlar, '3301014', { anahtar: 'no', artan: true })).toHaveLength(1)
  })

  it('puana göre azalan sıralamada eşitler numara sırasıyla gelir', () => {
    expect(tabloyuSuz(satirlar, '', { anahtar: 'duzeltilmis', artan: false }).map((s) => s.ogrenciNo)).toEqual([
      '233301014', '233301015', '233301016',
    ])
  })

  it('kalem sütununa göre sıralanır, değeri olmayan en küçüktür', () => {
    expect(tabloyuSuz(satirlar, '', { anahtar: 'kalem:p', artan: false }).map((s) => s.ogrenciNo)).toEqual([
      '233301016', '233301015', '233301014',
    ])
  })

  it('ada göre Türkçe alfabeyle sıralanır', () => {
    expect(tabloyuSuz(satirlar, '', { anahtar: 'ad', artan: true }).map((s) => s.adSoyad)).toEqual(['Ali Şen', 'Çağrı Öz', 'İpek Ay'])
  })
})

describe('indirilen dosyanın adı', () => {
  it('filename* önceliklidir, yoksa filename, o da yoksa varsayılan', () => {
    expect(dosyaAdiniOku("attachment; filename=a.xlsx; filename*=UTF-8''B%C4%B0L_Notlar.xlsx", 'x')).toBe('BİL_Notlar.xlsx')
    expect(dosyaAdiniOku('attachment; filename="BIL301_VIZE_Notlar.xlsx"', 'x')).toBe('BIL301_VIZE_Notlar.xlsx')
    expect(dosyaAdiniOku(null, 'Notlar.xlsx')).toBe('Notlar.xlsx')
  })
})
