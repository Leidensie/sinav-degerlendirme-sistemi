import { describe, expect, it } from 'vitest'
import type { Kullanici, Rol } from './types'
import { anaSayfaYolu, basHarfler } from './yonlendirme'

function kullanici(roller: Rol[], mustChangePassword = false): Kullanici {
  return { id: '1', adSoyad: 'Deneme Hoca', eposta: 'd@selcuk.edu.tr', unvan: null, roller, mustChangePassword }
}

describe('anaSayfaYolu', () => {
  it('şifresini değiştirmesi gereken herkesi şifre değiştirme ekranına gönderir', () => {
    expect(anaSayfaYolu(kullanici(['Admin'], true))).toBe('/sifre-degistir')
    expect(anaSayfaYolu(kullanici(['OgretimUyesi'], true))).toBe('/sifre-degistir')
  })

  it('yalnız admini yönetim paneline gönderir', () => {
    expect(anaSayfaYolu(kullanici(['Admin']))).toBe('/yonetim')
  })

  it('öğretim üyesini (yöneticiliği olsa da) ders panosuna gönderir', () => {
    expect(anaSayfaYolu(kullanici(['OgretimUyesi']))).toBe('/dersler')
    expect(anaSayfaYolu(kullanici(['Admin', 'OgretimUyesi']))).toBe('/dersler')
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
