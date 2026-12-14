import { describe, expect, it } from 'vitest'
import { gecerliAdim } from '@/features/sinav-sihirbazi/adimlar'
import {
  dinamikPuaniDegistir,
  kitapcikSayisiniDegistir,
  maksPuaniDegistir,
  otomatikKaydedilmeli,
  puanToplami,
  sikDegistir,
  soruSayisiniDegistir,
  anahtarIstegi,
} from './anahtarFormu'
import { ayristir, optiktenAl, uzunlukUyarisi, yaz } from './anahtarMetni'
import { aramayaUyar, bekleyenEslesmeler, haneParcalari, herkesEslesti, okunamayanHaneGoster } from './eslestirmeYardimcilari'
import type { AnahtarFormu, Eslestirme, EslestirmeListe, EslestirmeOptik } from './types'

describe('anahtarMetni (sunucudaki AnahtarMetni ile aynı)', () => {
  it('düz metni soru soru ayırır; küçük harf ve boşluk sorun olmaz', () => {
    expect(ayristir('ab cDe', false)).toEqual({ cevaplar: ['A', 'B', 'C', 'D', 'E'], hatalar: [] })
  })

  it('köşeli parantez çoklu doğrudur, "-" girilmemiş sorudur', () => {
    expect(ayristir('AB[DC]-E[ABCDE]', true).cevaplar).toEqual(['A', 'B', 'CD', '', 'E', 'ABCDE'])
  })

  it('çoklu doğru kapalıyken birden fazla şık hatadır', () => {
    const s = ayristir('A[CD][B]', false)
    expect(s.hatalar).toHaveLength(1)
    expect(s.hatalar[0]).toMatch(/^2\. soru: birden fazla doğru şık/)
  })

  it.each([
    ['ABX', "3. karakter ('X') geçersiz"],
    ['A[BC', '2. karakterde açılan köşeli parantez kapatılmamış'],
    ['A[]B', '2. soru: köşeli parantezin içi boş'],
    ['A]B', '2. karakterde açılmamış'],
    ['A[B1]', "2. soru: köşeli parantez içinde geçersiz karakter ('1')"],
  ])('bozuk metin "%s" konumuyla hata verir', (metin, hata) => {
    const s = ayristir(metin, true)
    expect(s.hatalar).toHaveLength(1)
    expect(s.hatalar[0].startsWith(hata)).toBe(true)
  })

  it('yazım ayrıştırmanın tersidir', () => {
    const cevaplar = ['A', 'CD', '', 'E']
    expect(yaz(cevaplar)).toBe('A[CD]-E')
    expect(ayristir(yaz(cevaplar), true).cevaplar).toEqual(cevaplar)
  })

  it('uzunluk uyarısı ve optikten alma', () => {
    expect(uzunlukUyarisi(24, 25)).toBe('Metinde 24 soru var, soru sayısı 25.')
    expect(uzunlukUyarisi(25, 25)).toBeNull()
    expect(optiktenAl('AB-E')).toEqual(['A', 'B', '', 'E'])
  })
})

const form = (degisiklik: Partial<AnahtarFormu> = {}): AnahtarFormu => ({
  maksPuan: 100,
  soruSayisi: 4,
  kitapcikSayisi: 1,
  dinamikPuan: true,
  cokluDogru: false,
  kitapciklar: [{ kitapcik: 'A', kaynakSatirNo: 1, cevaplar: ['A', 'B', 'C', 'D'], puanlar: [25, 25, 25, 25] }],
  ...degisiklik,
})

describe('anahtarFormu', () => {
  it('soru sayısı değişince cevaplar kısalır/uzar, dinamik puan yeniden dağılır', () => {
    const f = soruSayisiniDegistir(form(), 5)
    expect(f.kitapciklar[0].cevaplar).toEqual(['A', 'B', 'C', 'D', ''])
    expect(f.kitapciklar[0].puanlar).toEqual([20, 20, 20, 20, 20])
    expect(soruSayisiniDegistir(form(), 2).kitapciklar[0].cevaplar).toEqual(['A', 'B'])
  })

  it('maksimum puan değişince dinamik puan yeniden dağılır', () => {
    expect(maksPuaniDegistir(form(), 50).kitapciklar[0].puanlar).toEqual([12.5, 12.5, 12.5, 12.5])
  })

  it('elle puana geçince eşit puan 2 haneye yuvarlanır; toplam tutmayabilir', () => {
    const f = dinamikPuaniDegistir(soruSayisiniDegistir(form(), 3), false)
    expect(f.kitapciklar[0].puanlar).toEqual([33.33, 33.33, 33.33])
    expect(puanToplami(f.kitapciklar[0].puanlar)).toBeCloseTo(99.99)
  })

  it('kitapçık eklenince boş panel gelir, azalınca sondaki kalkar', () => {
    const f = kitapcikSayisiniDegistir(form(), 2)
    expect(f.kitapciklar.map((k) => k.kitapcik)).toEqual(['A', 'B'])
    expect(f.kitapciklar[1]).toEqual({ kitapcik: 'B', kaynakSatirNo: null, cevaplar: ['', '', '', ''], puanlar: [25, 25, 25, 25] })
    expect(kitapcikSayisiniDegistir(f, 1).kitapciklar.map((k) => k.kitapcik)).toEqual(['A'])
  })

  it('şık işaretleme: tek doğruda yer değiştirir, çokluda eklenir, seçili şık kaldırılır', () => {
    expect(sikDegistir('A', 'C', false)).toBe('C')
    expect(sikDegistir('A', 'C', true)).toBe('AC')
    expect(sikDegistir('AC', 'A', true)).toBe('C')
    expect(sikDegistir('A', 'A', false)).toBe('')
  })

  it('dinamik puanda istek puan göndermez (sunucu hesaplar)', () => {
    expect(anahtarIstegi(form()).kitapciklar[0].puanlar).toEqual([])
    expect(anahtarIstegi(form({ dinamikPuan: false })).kitapciklar[0].puanlar).toEqual([25, 25, 25, 25])
  })
})

describe('sihirbaz adımı', () => {
  it('tamamlanmamış adımın sonrasına geçilmez; istenmemişse kalınan yerden açılır', () => {
    expect(gecerliAdim(null, 0)).toBe(1)
    expect(gecerliAdim(null, 2)).toBe(3)
    expect(gecerliAdim(3, 1)).toBe(2)
    expect(gecerliAdim(1, 2)).toBe(1)
    expect(gecerliAdim(null, 3)).toBe(4)
    expect(gecerliAdim(5, 3)).toBe(4)
    expect(gecerliAdim(5, 4)).toBe(5)
    expect(gecerliAdim(0, 3)).toBe(1)
    // Tamamlanmış sınav (5) son adımda açılır; adımlar incelenebilir.
    expect(gecerliAdim(null, 5)).toBe(5)
    expect(gecerliAdim(2, 5)).toBe(2)
  })
})

const optik = (d: Partial<EslestirmeOptik>): EslestirmeOptik => ({
  id: 'o1', satirNo: 2, ogrenciNo: '233301014', numaraBos: false, adSoyad: 'ALİ YILMAZ', kitapcik: 'A', seciliKitapcik: null,
  etkinKitapcik: 'A', kitapcikSecilmeli: false, eslesenListeId: null, eslesmeKaynagi: null, gozArdi: false, adUyumsuz: false, ...d,
})
const liste = (d: Partial<EslestirmeListe>): EslestirmeListe => ({
  id: 'l1', dosyaSira: 1, satirNo: 5, ogrenciNo: '233301014', adSoyad: 'Ali Yılmaz', eslesenOptikId: null, gozArdi: false,
  hataliOptikSatirNo: null, ...d,
})
const sayilar = { optikToplam: 1, optikEslesmemis: 0, optikGozArdi: 0, listeToplam: 1, listeEslesmemis: 0, listeGozArdi: 0, eslesen: 1, oneri: 0 }

describe('eşleştirme yardımcıları', () => {
  it('numara ya da adın bir kısmıyla Türkçe harf duyarsız arar', () => {
    const k = { ogrenciNo: '233301014', adSoyad: 'Şerife Çakır' }
    expect(aramayaUyar(k, '3301')).toBe(true)
    expect(aramayaUyar(k, 'çakır')).toBe(true)
    expect(aramayaUyar(k, 'ŞERİFE')).toBe(true)
    expect(aramayaUyar(k, 'serife')).toBe(false)
    expect(aramayaUyar(k, '  ')).toBe(true)
  })

  it('bekleyen eşleşmeler: elle ve öneriyle yapılanlar ile adı uyumsuz otomatikler', () => {
    const e = {
      optik: [
        optik({ id: 'a', eslesenListeId: 'x', eslesmeKaynagi: 'Otomatik' }),
        optik({ id: 'b', eslesenListeId: 'y', eslesmeKaynagi: 'Elle' }),
        optik({ id: 'c', eslesenListeId: 'z', eslesmeKaynagi: 'Otomatik', adUyumsuz: true }),
        optik({ id: 'd' }),
      ],
      liste: [liste({ id: 'x' }), liste({ id: 'y' }), liste({ id: 'z' })],
    } as Eslestirme
    expect(bekleyenEslesmeler(e).map((x) => x.optik.id)).toEqual(['b', 'c'])
  })

  it('farklı hane parçalanır; herkes eşleşti ekranı göz ardı varken çıkmaz', () => {
    expect(haneParcalari('043301078', 0)).toEqual(['', '0', '43301078'])
    expect(herkesEslesti({ sayilar } as Eslestirme)).toBe(true)
    expect(herkesEslesti({ sayilar: { ...sayilar, listeEslesmemis: 2 } } as Eslestirme)).toBe(false)
    expect(herkesEslesti({ sayilar: { ...sayilar, optikGozArdi: 1 } } as Eslestirme)).toBe(false)
  })

  it('okunamayan hane "?" ile gösterilir ve vurgulanır', () => {
    expect(okunamayanHaneGoster('2433120 5')).toBe('2433120?5')
    expect(okunamayanHaneGoster('*43312045')).toBe('?43312045')
    expect(okunamayanHaneGoster('BOS-01')).toBe('BOS-01')
    expect(okunamayanHaneGoster('243312045')).toBe('243312045')
    expect(haneParcalari('2433120 5', 7)).toEqual(['2433120', '?', '5'])
  })
})

describe('otomatikKaydedilmeli (optikten dolan anahtar)', () => {
  const kitapcik = (kaynakSatirNo: number | null, cevaplar: string[]) => ({ kitapcik: 'A', kaynakSatirNo, cevaplar, puanlar: cevaplar.map(() => 4) })

  it('hiç kaydedilmemiş ve optikteki anahtar satırından dolmuşsa kendiliğinden kaydedilir', () => {
    expect(otomatikKaydedilmeli({ kaydedildi: false, kitapciklar: [kitapcik(1, ['D', 'C', 'D']), kitapcik(2, ['C', 'C', 'E'])] })).toBe(true)
  })

  it('kısmen dolu başlangıç da kaydedilir (eksikleri İleri engeli olarak görünür)', () => {
    expect(otomatikKaydedilmeli({ kaydedildi: false, kitapciklar: [kitapcik(null, ['A', '', ''])] })).toBe(true)
  })

  it('boş başlangıç kaydedilmez: hoca bir şey girene kadar "Henüz kaydedilmedi"', () => {
    expect(otomatikKaydedilmeli({ kaydedildi: false, kitapciklar: [kitapcik(null, ['', '', ''])] })).toBe(false)
  })

  it('zaten kaydedilmiş anahtar yeniden kaydedilmez', () => {
    expect(otomatikKaydedilmeli({ kaydedildi: true, kitapciklar: [kitapcik(1, ['D', 'C', 'D'])] })).toBe(false)
  })
})
