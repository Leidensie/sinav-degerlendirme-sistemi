import { describe, expect, it } from 'vitest'
import { BOS_BOLUM_DERS_FORMU, bolumDersIstegi, bolumDersSemasi, donemCoz, donemDegeri } from './semalar'

describe('bolum ders formu', () => {
  it('dönem değeri yıl ve dönem olarak çözülür', () => {
    expect(donemCoz(donemDegeri({ yil: '2026-2027', donem: 'Bahar' }))).toEqual({ yil: '2026-2027', donem: 'Bahar' })
    expect(donemCoz('')).toBeNull()
    expect(donemCoz('2026-2027|Yaz')).toBeNull()
  })

  it('dönem seçilmeden form geçmez', () => {
    const mesajlar = bolumDersSemasi.safeParse({ ...BOS_BOLUM_DERS_FORMU, kod: 'BIL301', ad: 'Algoritmalar' }).error?.issues.map((i) => i.message)
    expect(mesajlar).toEqual(['Dönem seçiniz.'])
  })

  it('isteğe seçilen dönem, eğitmen ve sadeleştirilmiş kod yazılır', () => {
    const form = bolumDersSemasi.parse({
      ...BOS_BOLUM_DERS_FORMU,
      kod: ' bil 301',
      ad: 'Algoritmalar',
      donem: '2026-2027|Guz',
      sinif: '3',
      egitmenId: 'e1',
    })
    expect(bolumDersIstegi(form)).toEqual({
      kod: 'BIL 301',
      ad: 'Algoritmalar',
      yil: '2026-2027',
      donem: 'Guz',
      ogretimTuru: null,
      sinif: 3,
      egitmenId: 'e1',
    })
  })

  it('eğitmen seçilmezse boş gönderilir', () => {
    const form = bolumDersSemasi.parse({ ...BOS_BOLUM_DERS_FORMU, kod: 'MAT102', ad: 'Analiz', donem: '2026-2027|Bahar' })
    expect(bolumDersIstegi(form).egitmenId).toBeNull()
  })
})
