import { describe, expect, it } from 'vitest'
import type { OptikFormatAyari } from '@/features/coktan-secmeli/types'
import { harfAraliklari, kuralHatalari, semaHatalari } from './notlandirmaYardimcilari'
import { dosyaSatirlari, optikAyariHatalari, satiriBol, satiriOku } from './optikOnizleme'

const VARSAYILAN: OptikFormatAyari = {
  ogrenciNo: { baslangic: 0, bitis: 8 },
  adSoyad: { baslangic: 21, bitis: 41 },
  kitapcik: { baslangic: 20, bitis: 20 },
  sinavTuru: { baslangic: 18, bitis: 18 },
  cevapBaslangic: 42,
  cevapBitis: null,
}

// Gerçek düzen: no 0–8, boşluk 9–17, tür 18, boşluk 19, kitapçık 20, ad 21–41, cevaplar 42+.
const SATIR = ('233301014' + ' '.repeat(9) + '1 A' + 'ÖRNEK ÖĞRENCİ'.padEnd(21) + 'ABCDE').padEnd(60)

describe('optik önizleme', () => {
  it('satırı ayardaki alanlara göre okur, cevap sonundaki boşlukları kırpar', () => {
    expect(satiriOku(SATIR, VARSAYILAN)).toEqual({
      ogrenciNo: '233301014',
      sinavTuru: '1',
      kitapcik: 'A',
      adSoyad: 'ÖRNEK ÖĞRENCİ',
      cevaplar: 'ABCDE',
      soruSayisi: 5,
    })
  })

  it('okunamayan haneli numarayı kırpmadan gösterir', () => {
    expect(satiriOku('2333010 7' + SATIR.slice(9), VARSAYILAN).ogrenciNo).toBe('2333010 7')
  })

  it('satırı alan parçalarına böler; parçalar birleşince satırın kendisi olur', () => {
    const parcalar = satiriBol(SATIR, VARSAYILAN)
    expect(parcalar.map((p) => p.metin).join('')).toBe(SATIR)
    expect(parcalar.slice(0, 6).map((p) => [p.alan, p.baslangic, p.metin.length])).toEqual([
      ['ogrenciNo', 0, 9],
      [null, 9, 9],
      ['sinavTuru', 18, 1],
      [null, 19, 1],
      ['kitapcik', 20, 1],
      ['adSoyad', 21, 21],
    ])
    expect(parcalar[6]).toMatchObject({ alan: 'cevaplar', baslangic: 42 })
  })

  it('varsayılan ayar geçerli; çakışan, ters ve negatif alanları bildirir', () => {
    expect(optikAyariHatalari(VARSAYILAN)).toEqual([])
    expect(optikAyariHatalari({ ...VARSAYILAN, kitapcik: { baslangic: 8, bitis: 8 } })).toEqual(["'Öğrenci No' ve 'Kitapçık' alanları çakışıyor."])
    expect(optikAyariHatalari({ ...VARSAYILAN, adSoyad: { baslangic: 30, bitis: 21 } })).toEqual(["'Ad Soyad' alanının bitişi başlangıcından küçük olamaz."])
    expect(optikAyariHatalari({ ...VARSAYILAN, cevapBaslangic: 30 })).toEqual(["'Ad Soyad' ve 'Cevaplar' alanları çakışıyor."])
    expect(optikAyariHatalari({ ...VARSAYILAN, ogrenciNo: { baslangic: -1, bitis: 8 } })[0]).toContain('0 veya daha büyük')
  })

  it('sınav türü alanı kullanılmıyorsa okunmaz', () => {
    expect(satiriOku(SATIR, { ...VARSAYILAN, sinavTuru: null }).sinavTuru).toBeNull()
  })

  it('dosya satırları: UTF-8 ve Windows-1254 okunur, boş satırlar atlanır', () => {
    const utf8 = new TextEncoder().encode('\uFEFFbir\r\n\r\nİKİ\nüç').buffer
    expect(dosyaSatirlari(utf8)).toEqual(['bir', 'İKİ', 'üç'])
    const cp1254 = new Uint8Array([0xdd, 0xde, 0xd0]).buffer // İŞĞ
    expect(dosyaSatirlari(cp1254)).toEqual(['İŞĞ'])
  })
})

describe('notlandırma yönetmeliği', () => {
  const yedili = [
    { harf: 'AA', altSinir: 90 },
    { harf: 'BA', altSinir: 85 },
    { harf: 'BB', altSinir: 80 },
    { harf: 'CB', altSinir: 70 },
    { harf: 'CC', altSinir: 60 },
    { harf: 'DC', altSinir: 50 },
    { harf: 'FF', altSinir: 0 },
  ]

  it('not ölçeği önizlemesi: her harfin aralığı', () => {
    expect(harfAraliklari(yedili).map((a) => `${a.harf} ${a.alt}–${a.ust}`)).toEqual([
      'AA 90–100',
      'BA 85–89',
      'BB 80–84',
      'CB 70–79',
      'CC 60–69',
      'DC 50–59',
      'FF 0–49',
    ])
  })

  it('şema kuralları sunucuyla aynı', () => {
    expect(semaHatalari('Varsayılan', yedili)).toEqual([])
    expect(semaHatalari('X', [{ harf: 'AA', altSinir: 50 }, { harf: 'BA', altSinir: 60 }, { harf: 'FF', altSinir: 0 }])).toEqual([
      'Harfler alt sınıra göre azalan sırada olmalıdır (en yüksek harf başta).',
    ])
    expect(semaHatalari('X', [{ harf: 'aa', altSinir: 50 }, { harf: 'AA', altSinir: 10 }])).toEqual([
      'AA harfi şemada iki kez geçiyor.',
      'En düşük harfin alt sınırı 0 olmalıdır (her puan bir harf almalıdır).',
    ])
    expect(semaHatalari(' ', [{ harf: 'A', altSinir: 0 }])).toHaveLength(2)
  })

  it('ağırlık toplamı ve şartlı harf denetlenir', () => {
    const k = { vize: 40, final: 60, gecme: 60, gano: 2.5, cikti: 50, sartli: ['DC'], harfler: ['AA', 'DC', 'FF'] }
    expect(kuralHatalari(k)).toEqual([])
    expect(kuralHatalari({ ...k, vize: 50 })).toEqual(['Vize ve final ağırlıklarının toplamı %100 olmalıdır.'])
    expect(kuralHatalari({ ...k, harfler: ['A', 'F'], gano: 5 })).toEqual(['GANO eşiği 0 ile 4 arasında olmalıdır.', 'Şartlı harf DC harf şemasında yok.'])
  })
})
