import { describe, expect, it } from 'vitest'
import type { Kullanici, Rol } from '@/features/auth/types'
import { cumleSayisi, isaretHatalari } from '@/lib/yazimKurallari'
import { TURLAR, type TurAnahtari } from './turMetinleri'
import {
  baslatilacakTur,
  gosterilecekAdimlar,
  hedeflerHazirMi,
  menudenTur,
  sayfaninTuru,
  TUR_SAYFALARI,
  turDepoAnahtari,
  turGorulduMu,
  turGorulduYaz,
  turIstegiOku,
} from './turSecimi'

const kullanici = (...roller: Rol[]): Kullanici => ({
  id: 'k1',
  adSoyad: 'Deneme Kullanıcı',
  eposta: 'deneme@selcuk.edu.tr',
  unvan: null,
  roller,
  mustChangePassword: false,
})

const adimlar = Object.entries(TURLAR).flatMap(([tur, t]) => t.adimlar.map((a, i) => [`${tur} ${i + 1}. adım`, a] as const))

describe('tur metinleri (bilgi metinleriyle aynı yazım kuralları)', () => {
  it.each(adimlar)('%s: açıklama 2-4 cümle', (_, a) => {
    expect(cumleSayisi(a.metin)).toBeGreaterThanOrEqual(2)
    expect(cumleSayisi(a.metin)).toBeLessThanOrEqual(4)
  })

  it.each(adimlar)('%s: ünlem, noktalı virgül, emoji, madde işareti, uzun tire, pazarlama sözcüğü yok', (_, a) => {
    expect(isaretHatalari(a.metin)).toEqual([])
    expect(isaretHatalari(a.baslik)).toEqual([])
  })

  it.each(adimlar)('%s: başlık kısa ve noktasız', (_, a) => {
    expect(a.baslik.length).toBeLessThanOrEqual(50)
    expect(a.baslik).not.toMatch(/[.?:]$/)
  })

  it('her rolün turu var, ilk adım hedefsiz karşılama ve son adım kullanıcı menüsü', () => {
    expect(Object.keys(TURLAR).sort()).toEqual(['bolumBaskani', 'dekanlik', 'ogretimElemani', 'yardimci'])
    for (const t of Object.values(TURLAR)) {
      expect(t.adimlar[0].hedef).toBeUndefined()
      expect(t.adimlar.at(-1)?.hedef).toBe('kullanici-menusu')
      expect(t.adimlar.at(-1)?.metin).toContain('Turu Başlat')
    }
  })

  it('yan menü hedefleri gerçek menü yollarına karşılık gelir', () => {
    const bolum = ['dersler', 'kullanicilar', 'sifre-talepleri', 'raporlar', 'islem-kayitlari']
    const dekanlik = ['bolumler', 'donemler', 'sifre-talepleri', 'raporlar', 'islem-kayitlari', 'notlandirma', 'optik-form']
    const yanMenu = (t: TurAnahtari) => TURLAR[t].adimlar.flatMap((a) => (a.hedef?.startsWith('yan-menu-') ? [a.hedef.slice(9)] : []))
    expect(yanMenu('bolumBaskani')).toEqual(bolum)
    expect(yanMenu('dekanlik')).toEqual(dekanlik)
  })
})

describe('tur seçimi', () => {
  it('çalışma alanının giriş sayfası rolün turunu açar', () => {
    expect(sayfaninTuru(kullanici('OgretimElemani'), '/dersler')).toBe('ogretimElemani')
    expect(sayfaninTuru(kullanici('Yardimci'), '/dersler/')).toBe('yardimci')
    expect(sayfaninTuru(kullanici('OgretimElemani', 'Yardimci'), '/dersler')).toBe('ogretimElemani')
    expect(sayfaninTuru(kullanici('BolumBaskani'), '/bolum/dersler')).toBe('bolumBaskani')
    expect(sayfaninTuru(kullanici('Dekanlik'), '/yonetim/bolumler')).toBe('dekanlik')
  })

  it('giriş sayfası olmayan ya da rolü olmayan sayfada tur yok', () => {
    expect(sayfaninTuru(kullanici('OgretimElemani'), '/dersler/abc')).toBeNull()
    expect(sayfaninTuru(kullanici('BolumBaskani'), '/bolum/kullanicilar')).toBeNull()
    expect(sayfaninTuru(kullanici('BolumBaskani'), '/dersler')).toBeNull()
    expect(sayfaninTuru(kullanici('OgretimElemani'), '/yonetim/bolumler')).toBeNull()
  })

  it('ilk açılışta bir kez, sonra yalnız menüden istenince başlar', () => {
    const k = kullanici('BolumBaskani', 'OgretimElemani')
    const gorulen = new Set<TurAnahtari>()
    const goruldu = (a: TurAnahtari) => gorulen.has(a)

    expect(baslatilacakTur(k, '/dersler', undefined, goruldu)).toBe('ogretimElemani')
    gorulen.add('ogretimElemani')
    expect(baslatilacakTur(k, '/dersler', undefined, goruldu)).toBeNull()
    expect(baslatilacakTur(k, '/bolum/dersler', undefined, goruldu)).toBe('bolumBaskani')
    expect(baslatilacakTur(k, '/dersler', 'ogretimElemani', goruldu)).toBe('ogretimElemani')
    expect(baslatilacakTur(k, '/dersler', 'dekanlik', goruldu)).toBeNull()
  })

  it('menüden: bulunulan çalışma alanının turu, alan dışında ilk alanın turu', () => {
    const k = kullanici('BolumBaskani', 'OgretimElemani', 'Dekanlik')
    expect(menudenTur(k, '/bolum/raporlar')).toBe('bolumBaskani')
    expect(menudenTur(k, '/yonetim/donemler')).toBe('dekanlik')
    expect(menudenTur(k, '/dersler/123/vize/analiz')).toBe('ogretimElemani')
    expect(menudenTur(kullanici('Dekanlik'), '/islem-kayitlari')).toBe('dekanlik')
    expect(menudenTur(kullanici('Yardimci'), '/islem-kayitlari')).toBe('yardimci')
    expect(TUR_SAYFALARI[menudenTur(kullanici('BolumBaskani'), '/')!]).toBe('/bolum/dersler')
  })

  it('gezinme durumu yalnız geçerli istekse okunur', () => {
    expect(turIstegiOku({ turBaslat: 'dekanlik', istekNo: 5 })).toEqual({ turBaslat: 'dekanlik', istekNo: 5 })
    expect(turIstegiOku(null)).toBeNull()
    expect(turIstegiOku({ turBaslat: 'bilinmeyen', istekNo: 5 })).toBeNull()
    expect(turIstegiOku({ turBaslat: 'dekanlik' })).toBeNull()
  })
})

describe('tur adımları', () => {
  const ornek = [
    { baslik: 'Giriş', metin: 'a' },
    { hedef: 'var', baslik: 'Var', metin: 'b' },
    { hedef: 'yok', baslik: 'Ortada', metin: 'c' },
    { hedef: 'atla', yoksaAtla: true, baslik: 'Atlanır', metin: 'd' },
  ]
  const bul = (h: string) => (h === 'var' ? h : null)

  it('bulunamayan hedef ortada gösterilir, yoksaAtla adımı atlanır', () => {
    expect(gosterilecekAdimlar(ornek, bul)).toEqual([
      { oge: undefined, baslik: 'Giriş', metin: 'a' },
      { oge: 'var', baslik: 'Var', metin: 'b' },
      { oge: undefined, baslik: 'Ortada', metin: 'c' },
    ])
  })

  it('atlanabilir olmayan tüm hedefler varsa sayfa hazırdır', () => {
    expect(hedeflerHazirMi(ornek, bul)).toBe(false)
    expect(hedeflerHazirMi(ornek, (h) => (h === 'atla' ? null : h))).toBe(true)
  })
})

describe('tur görülme durumu', () => {
  const depo = () => {
    const m = new Map<string, string>()
    return { getItem: (k: string) => m.get(k) ?? null, setItem: (k: string, v: string) => void m.set(k, v), m }
  }

  it('kullanıcı ve tur bazında saklanır', () => {
    const d = depo()
    expect(turGorulduMu('k1', 'dekanlik', d)).toBe(false)
    turGorulduYaz('k1', 'dekanlik', d)
    expect(turGorulduMu('k1', 'dekanlik', d)).toBe(true)
    expect(turGorulduMu('k2', 'dekanlik', d)).toBe(false)
    expect(turGorulduMu('k1', 'bolumBaskani', d)).toBe(false)
    expect(d.m.has(turDepoAnahtari('k1', 'dekanlik'))).toBe(true)
  })

  it('depolama yoksa ya da hata verirse görülmüş sayılır ve yazma hatası yutulur', () => {
    expect(turGorulduMu('k1', 'dekanlik', null)).toBe(true)
    const bozuk = {
      getItem: () => {
        throw new Error('kapalı')
      },
      setItem: () => {
        throw new Error('kapalı')
      },
    }
    expect(turGorulduMu('k1', 'dekanlik', bozuk)).toBe(true)
    expect(() => turGorulduYaz('k1', 'dekanlik', bozuk)).not.toThrow()
  })
})
