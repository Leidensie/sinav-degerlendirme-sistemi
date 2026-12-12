import type { AkademikDonemDurumu, Donem, OgretimTuru, SinavFormati, SinavTuru } from './types'

export const donemAdi: Record<Donem, string> = { Guz: 'Güz', Bahar: 'Bahar' }

/** Akademik dönemin durumu (Dekanlık açar, kapatır, arşivler). */
export const donemDurumuAdi: Record<AkademikDonemDurumu, string> = { Acik: 'Açık', Kapali: 'Kapalı', Arsiv: 'Arşiv' }

export const ogretimTuruAdi: Record<OgretimTuru, string> = {
  NormalOgretim: 'NÖ',
  IkinciOgretim: 'İÖ',
  NormalVeIkinciOgretim: 'NÖ+İÖ',
}

export const ogretimTuruUzunAdi: Record<OgretimTuru, string> = {
  NormalOgretim: 'Normal Öğretim',
  IkinciOgretim: 'İkinci Öğretim',
  NormalVeIkinciOgretim: 'NÖ + İÖ',
}

export const sinavTuruAdi: Record<SinavTuru, string> = { Vize: 'Vize', Final: 'Final', Butunleme: 'Bütünleme' }

export const sinavFormatiAdi: Record<SinavFormati, string> = { CoktanSecmeli: 'Çoktan Seçmeli', AcikUclu: 'Açık Uçlu' }

/** Adres çubuğundaki sınav türü: /dersler/:id/vize/... */
const sinavTuruYollari: Record<SinavTuru, string> = { Vize: 'vize', Final: 'final', Butunleme: 'butunleme' }
const sinavFormatiYollari: Record<SinavFormati, string> = { CoktanSecmeli: 'coktan-secmeli', AcikUclu: 'acik-uclu' }

export const sinavTuruYolu = (tur: SinavTuru) => sinavTuruYollari[tur]

/** Sınav sihirbazı: /dersler/:id/vize/sihirbaz (adım verilmezse kalınan yerden açılır). */
export const sihirbazYolu = (dersId: string, tur: SinavTuru) => `/dersler/${dersId}/${sinavTuruYolu(tur)}/sihirbaz`

/** Sınav Başarı Analiz Raporu: /dersler/:id/vize/analiz */
export const analizYolu = (dersId: string, tur: SinavTuru) => `/dersler/${dersId}/${sinavTuruYolu(tur)}/analiz`

function tersBul<T extends string>(tablo: Record<T, string>, yol: string | null | undefined): T | null {
  const bulunan = (Object.keys(tablo) as T[]).find((k) => tablo[k] === yol)
  return bulunan ?? null
}

export const yoldanSinavTuru = (yol: string | null | undefined) => tersBul(sinavTuruYollari, yol)
export const yoldanSinavFormati = (yol: string | null | undefined) => tersBul(sinavFormatiYollari, yol)

export const donemDurumuRozeti: Record<AkademikDonemDurumu, string> = {
  Acik: 'bg-green-100 text-green-800',
  Kapali: 'bg-vurgu-100 text-gray-800',
  Arsiv: 'bg-gray-200 text-gray-700',
}
