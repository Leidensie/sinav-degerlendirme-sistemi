import { describe, expect, it } from 'vitest'
import type { Kullanici, Rol } from './types'
import { anaSayfaYolu, basHarfler, calismaAlanlari, rolEtiketleri } from './yonlendirme'

function kullanici(roller: Rol[], mustChangePassword = false): Kullanici {
  return { id: '1', adSoyad: 'Deneme Hoca', eposta: 'd@selcuk.edu.tr', unvan: null, roller, mustChangePassword }
}

describe('anaSayfaYolu', () => {
  it('şifresini değiştirmesi gereken herkesi şifre değiştirme ekranına gönderir', () => {
    expect(anaSayfaYolu(kullanici(['Dekanlik'], true))).toBe('/sifre-degistir')
    expect(anaSayfaYolu(kullanici(['OgretimElemani'], true))).toBe('/sifre-degistir')
  })

  it('yalnız Dekanlığı yönetime, yalnız bölüm başkanını bölüm sayfasına gönderir', () => {
    expect(anaSayfaYolu(kullanici(['Dekanlik']))).toBe('/yonetim')
    expect(anaSayfaYolu(kullanici(['BolumBaskani']))).toBe('/bolum')
  })

  it('öğretim elemanını ve yardımcıyı (başka rolü olsa da) ders panosuna gönderir', () => {
    expect(anaSayfaYolu(kullanici(['OgretimElemani']))).toBe('/dersler')
    expect(anaSayfaYolu(kullanici(['Yardimci']))).toBe('/dersler')
    expect(anaSayfaYolu(kullanici(['BolumBaskani', 'OgretimElemani']))).toBe('/dersler')
  })
})

describe('calismaAlanlari', () => {
  it('birden çok rolü olan kullanıcıya her rolün alanını sırayla verir', () => {
    expect(calismaAlanlari(kullanici(['OgretimElemani', 'BolumBaskani'])).map((a) => a.etiket)).toEqual(['Derslerim', 'Bölüm Yönetimi'])
    expect(calismaAlanlari(kullanici(['Yardimci'])).map((a) => a.yol)).toEqual(['/dersler'])
    expect(calismaAlanlari(kullanici(['Dekanlik'])).map((a) => a.yol)).toEqual(['/yonetim'])
  })

  it('rol etiketleri arayüzdeki adlarla döner', () => {
    expect(rolEtiketleri(kullanici(['OgretimElemani', 'BolumBaskani']))).toEqual(['Bölüm Başkanı', 'Öğretim Elemanı'])
    expect(rolEtiketleri(kullanici(['Dekanlik']))).toEqual(['Dekanlık'])
  })
})

describe('basHarfler', () => {
  it('ilk ve son adın baş harflerini Türkçe büyük harfle döner', () => {
    expect(basHarfler('ilker ünal')).toBe('İÜ')
    expect(basHarfler('  Ayşe  Nur   Çelik ')).toBe('AÇ')
    expect(basHarfler('Yönetici')).toBe('Y')
    expect(basHarfler('')).toBe('?')
  })
})
