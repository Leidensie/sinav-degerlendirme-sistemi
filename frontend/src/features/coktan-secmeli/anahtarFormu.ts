import { siklariNormallestir } from './anahtarMetni'
import type { AnahtarFormu, CevapAnahtari, KitapcikAnahtari } from './types'

export const KITAPCIK_EN_FAZLA = 4
export const SORU_EN_FAZLA = 200
export const MAKS_PUAN_EN_FAZLA = 1000
const HARFLER = 'ABCD'

export const kitapcikHarfleri = (sayi: number) => [...HARFLER.slice(0, sayi)]

/** "Puanları Dinamik Dağıt": maksimum puan sorulara eşit bölünür (sunucu da aynısını hesaplar). */
export const dinamikPuanlar = (maks: number, soru: number) => Array.from({ length: soru }, () => maks / soru)

/** Elle puana geçilince başlangıç: dinamik değerin 2 haneye yuvarlanmışı (toplam tutmuyorsa hoca düzeltir). */
const ellePuan = (maks: number, soru: number) => Math.round((maks / soru) * 100) / 100

export function formdan(dto: CevapAnahtari): AnahtarFormu {
  return {
    maksPuan: dto.maksPuan,
    soruSayisi: dto.soruSayisi,
    kitapcikSayisi: dto.kitapcikSayisi,
    dinamikPuan: dto.dinamikPuan,
    cokluDogru: dto.cokluDogru,
    kitapciklar: dto.kitapciklar.map((k) => ({ ...k, cevaplar: [...k.cevaplar], puanlar: [...k.puanlar] })),
  }
}

/**
 * Hiç kaydedilmemiş anahtar sunucudan dolu gelebilir (optikteki cevap anahtarı satırı otomatik seçilir).
 * Bu durumda hoca hiçbir şeye dokunmasa da anahtar taslağa kaydedilmelidir; yoksa adım "Cevap anahtarı girilmedi" der ve İleri kapalı kalır.
 */
export function otomatikKaydedilmeli(dto: Pick<CevapAnahtari, 'kaydedildi' | 'kitapciklar'>): boolean {
  return !dto.kaydedildi && dto.kitapciklar.some((k) => k.kaynakSatirNo !== null || k.cevaplar.some((c) => c.length > 0))
}

function boyutla<T>(liste: readonly T[], uzunluk: number, dolgu: T): T[] {
  return Array.from({ length: uzunluk }, (_, i) => (i < liste.length ? liste[i] : dolgu))
}

/** Puanları ayarlara göre yeniden kurar: dinamikse eşit dağıtım, elle ise mevcut değerler (yeni sorulara 0). */
function puanlariKur(form: AnahtarFormu): AnahtarFormu {
  return {
    ...form,
    kitapciklar: form.kitapciklar.map((k) => ({
      ...k,
      cevaplar: boyutla(k.cevaplar, form.soruSayisi, ''),
      puanlar: form.dinamikPuan ? dinamikPuanlar(form.maksPuan, form.soruSayisi) : boyutla(k.puanlar, form.soruSayisi, 0),
    })),
  }
}

export function soruSayisiniDegistir(form: AnahtarFormu, soruSayisi: number): AnahtarFormu {
  return puanlariKur({ ...form, soruSayisi })
}

export function maksPuaniDegistir(form: AnahtarFormu, maksPuan: number): AnahtarFormu {
  return puanlariKur({ ...form, maksPuan })
}

export function dinamikPuaniDegistir(form: AnahtarFormu, dinamikPuan: boolean): AnahtarFormu {
  if (dinamikPuan) return puanlariKur({ ...form, dinamikPuan })
  const p = ellePuan(form.maksPuan, form.soruSayisi)
  return { ...form, dinamikPuan, kitapciklar: form.kitapciklar.map((k) => ({ ...k, puanlar: k.puanlar.map(() => p) })) }
}

/** Kitapçık eklenince yeni panel boş başlar (elle puanda eşit puanla); azalınca sondakiler kalkar. */
export function kitapcikSayisiniDegistir(form: AnahtarFormu, sayi: number): AnahtarFormu {
  const kitapciklar: KitapcikAnahtari[] = kitapcikHarfleri(sayi).map(
    (harf) =>
      form.kitapciklar.find((k) => k.kitapcik === harf) ?? {
        kitapcik: harf,
        kaynakSatirNo: null,
        cevaplar: Array.from({ length: form.soruSayisi }, () => ''),
        puanlar: Array.from({ length: form.soruSayisi }, () => ellePuan(form.maksPuan, form.soruSayisi)),
      },
  )
  return puanlariKur({ ...form, kitapcikSayisi: sayi, kitapciklar })
}

/** Çoklu doğru kapalıyken çoklu şıklı sorular olduğu gibi kalır; adım tamamlanırken hata verilir. */
export function cokluDogruyuDegistir(form: AnahtarFormu, cokluDogru: boolean): AnahtarFormu {
  return { ...form, cokluDogru }
}

export function kitapciguGuncelle(form: AnahtarFormu, harf: string, degisiklik: Partial<KitapcikAnahtari>): AnahtarFormu {
  return { ...form, kitapciklar: form.kitapciklar.map((k) => (k.kitapcik === harf ? { ...k, ...degisiklik } : k)) }
}

/** Şık şık işaretleme: çoklu doğru kapalıysa seçilen şık diğerinin yerini alır; seçili şıkka tıklamak onu kaldırır. */
export function sikDegistir(cevap: string, sik: string, cokluDogru: boolean): string {
  if (cevap.includes(sik)) return cevap.replace(sik, '')
  return cokluDogru ? siklariNormallestir(cevap + sik) : sik
}

export const puanToplami = (puanlar: readonly number[]) => puanlar.reduce((t, p) => t + p, 0)

/** Arayüzde 2 hane ("3,33"). */
export const puanBicimi = (p: number) => p.toLocaleString('tr-TR', { maximumFractionDigits: 2 })

/** Sunucuya giden istek; sunucu dinamik puanları kendisi hesaplar. */
export function anahtarIstegi(form: AnahtarFormu) {
  return {
    ...form,
    kitapciklar: form.kitapciklar.map((k) => ({ ...k, puanlar: form.dinamikPuan ? [] : k.puanlar })),
  }
}

/** İstemci tarafında hızlı kontrol (düğme durumları için); asıl kontrol sunucuda. */
export function ustSatirHatasi(form: AnahtarFormu): string | null {
  if (!Number.isFinite(form.maksPuan) || form.maksPuan <= 0 || form.maksPuan > MAKS_PUAN_EN_FAZLA)
    return `Maksimum puan 0'dan büyük ve en fazla ${MAKS_PUAN_EN_FAZLA} olmalıdır.`
  if (!Number.isInteger(form.soruSayisi) || form.soruSayisi < 1 || form.soruSayisi > SORU_EN_FAZLA)
    return `Soru sayısı 1 ile ${SORU_EN_FAZLA} arasında olmalıdır.`
  return null
}
