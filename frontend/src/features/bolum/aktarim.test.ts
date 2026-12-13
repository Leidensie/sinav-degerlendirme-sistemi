import { describe, expect, it } from 'vitest'
import type { AktarimOnizlemesi, DurumSayilari } from './aktarimApi'
import { onayOzeti, rollerMetni, uygulanacak } from './aktarimYardimcilari'

const sifir: DurumSayilari = { yeni: 0, degisen: 0, ayni: 0, kaynaktaYok: 0, atlandi: 0 }

const onizleme = (sayilar: Partial<AktarimOnizlemesi['sayilar']>): AktarimOnizlemesi => ({
  kaynak: 'Excel şablonu',
  dosyaAdi: 'veri.xlsx',
  yil: '2026-2027',
  dersler: [],
  ciktilar: [],
  personel: [],
  atamalar: [],
  hatalar: [],
  uyarilar: [],
  sayilar: { dersler: sifir, ciktilar: sifir, personel: sifir, atamalar: sifir, ...sayilar },
  uygulanabilir: true,
  parmakIzi: 'x',
})

describe('Bologna aktarımı yardımcıları', () => {
  it('onay özeti yalnız uygulanacakları sayar', () => {
    const o = onizleme({
      dersler: { ...sifir, yeni: 4, degisen: 1, ayni: 2 },
      ciktilar: { ...sifir, yeni: 12 },
      personel: { ...sifir, yeni: 3, kaynaktaYok: 1 },
      atamalar: { ...sifir, yeni: 5, atlandi: 2 },
    })
    expect(onayOzeti(o)).toEqual([
      '4 ders açılacak',
      '1 dersin bilgileri güncellenecek',
      '12 öğrenme çıktısı eklenecek',
      '3 kişiye hesap açılacak',
      '5 ders ataması yapılacak',
    ])
  })

  it('uygulanacak sayı yeni ve değişenlerin toplamıdır', () => {
    expect(uygulanacak({ yeni: 2, degisen: 3, ayni: 9, kaynaktaYok: 1, atlandi: 4 })).toBe(5)
  })

  it('roller virgülle yazılır', () => {
    expect(rollerMetni(true, true)).toBe('Öğretim Elemanı, Yardımcı')
    expect(rollerMetni(false, true)).toBe('Yardımcı')
  })
})
