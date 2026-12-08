import type { Eslestirme, EslestirmeListe, EslestirmeOptik, OneriTuru } from './types'

export type KayitDurumu = 'eslesti' | 'oneri' | 'eslesmedi' | 'gozArdi'

export const durumEtiketi: Record<KayitDurumu, string> = {
  eslesti: 'Eşleşti',
  oneri: 'Öneri var',
  eslesmedi: 'Eşleşmedi',
  gozArdi: 'Göz ardı',
}

export const oneriTuruEtiketi: Record<OneriTuru, string> = {
  BenzerNumara: 'Benzer numara',
  OkunamayanHane: 'Okunamayan hane',
  BenzerAd: 'Ad benzerliği',
}

const buyuk = (s: string) => s.toLocaleUpperCase('tr-TR')

/** Numara ya da adın bir kısmıyla arama (Türkçe büyük/küçük harf duyarsız). */
export function aramayaUyar(kayit: { ogrenciNo: string; adSoyad: string }, arama: string): boolean {
  const a = buyuk(arama.trim())
  return a.length === 0 || kayit.ogrenciNo.includes(a) || buyuk(kayit.adSoyad).includes(a)
}

export function optikDurumu(o: EslestirmeOptik, oneriVar: ReadonlySet<string>): KayitDurumu {
  if (o.gozArdi) return 'gozArdi'
  if (o.eslesenListeId) return 'eslesti'
  return oneriVar.has(o.id) ? 'oneri' : 'eslesmedi'
}

export function listeDurumu(l: EslestirmeListe, oneriVar: ReadonlySet<string>): KayitDurumu {
  if (l.gozArdi) return 'gozArdi'
  if (l.eslesenOptikId) return 'eslesti'
  return oneriVar.has(l.id) ? 'oneri' : 'eslesmedi'
}

export type Eslesme = { optik: EslestirmeOptik; liste: EslestirmeListe }

/**
 * "Bekleyen Eşleştirmeler" paneli: hocanın yaptığı (öneri onayı, elle) eşleşmeler ve otomatik olsa da adı listedekiyle
 * uyumsuz görünenler. Numarası birebir tutan sıradan eşleşmeler listeyi kalabalıklaştırmasın diye gösterilmez.
 */
export function bekleyenEslesmeler(e: Eslestirme): Eslesme[] {
  const liste = new Map(e.liste.map((l) => [l.id, l]))
  return e.optik
    .filter((o) => o.eslesenListeId && (o.eslesmeKaynagi !== 'Otomatik' || o.adUyumsuz))
    .map((o) => ({ optik: o, liste: liste.get(o.eslesenListeId!)! }))
    .filter((x) => x.liste !== undefined)
}

/** Optik okuyucunun okuyamadığı hane (boşluk, *, -) arayüzde "?" olarak gösterilir. */
export const okunamayanHaneGoster = (no: string) => (/^[\d\s*-]+$/.test(no) && /\d/.test(no) ? no.replace(/[\s*-]/g, '?') : no)

/** Benzer numara / okunamayan hane önerisinde haneyi vurgulamak için: [önce, farklı hane, sonra]. */
export function haneParcalari(no: string, hane: number): [string, string, string] {
  const g = okunamayanHaneGoster(no)
  return [g.slice(0, hane), g.slice(hane, hane + 1), g.slice(hane + 1)]
}

/** Herkes eşleşti mi (büyük onay ekranı). Göz ardı edilen varsa "herkes katıldı" denemez. */
export function herkesEslesti(e: Eslestirme): boolean {
  const s = e.sayilar
  return s.optikToplam > 0 && s.optikEslesmemis === 0 && s.listeEslesmemis === 0 && s.optikGozArdi === 0 && s.listeGozArdi === 0
}
