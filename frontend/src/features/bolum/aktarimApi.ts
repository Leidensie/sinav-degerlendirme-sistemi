import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { Donem, OgretimTuru } from '@/features/dersler/types'
import { apiFormGonder, apiGet, apiIndir, apiPost } from '@/lib/api'
import { useBolumTabani } from './api'

export type DegisiklikDurumu = 'Yeni' | 'Degisen' | 'Ayni' | 'KaynaktaYok' | 'Atlandi'
export type AtamaRolu = 'OgretimElemani' | 'Yardimci'

export type AktarimDersi = {
  satir: number
  kod: string
  ad: string
  donem: Donem
  sinif: number | null
  ogretimTuru: OgretimTuru | null
  kredi: number | null
  akts: number | null
  durum: DegisiklikDurumu
  farklar: string[]
  not: string | null
}

export type AktarimCiktisi = { satir: number; dersKodu: string; sira: number | null; metin: string; durum: DegisiklikDurumu; eskiMetin: string | null }

export type AktarimKisisi = {
  satir: number
  adSoyad: string
  eposta: string
  personelNo: string
  unvan: string | null
  ogretimElemani: boolean
  yardimci: boolean
  durum: DegisiklikDurumu
  farklar: string[]
}

export type AktarimAtamasi = {
  satir: number
  dersKodu: string
  donem: Donem | null
  eposta: string
  adSoyad: string
  rol: AtamaRolu
  durum: DegisiklikDurumu
  not: string | null
}

export type DurumSayilari = { yeni: number; degisen: number; ayni: number; kaynaktaYok: number; atlandi: number }

export type AktarimOnizlemesi = {
  kaynak: string
  dosyaAdi: string
  yil: string
  dersler: AktarimDersi[]
  ciktilar: AktarimCiktisi[]
  personel: AktarimKisisi[]
  atamalar: AktarimAtamasi[]
  hatalar: { sayfa: string; satir: number; mesaj: string }[]
  uyarilar: string[]
  sayilar: { dersler: DurumSayilari; ciktilar: DurumSayilari; personel: DurumSayilari; atamalar: DurumSayilari }
  uygulanabilir: boolean
  parmakIzi: string
  /** E-postasız kaynakta (Bologna sitesi) bölümde eşleşmeyen hocalar: hesapları açılmaz. */
  epostaGerekenler: EpostaGerekenHoca[]
  eslesenHoca: number
}

export type EpostaGerekenHoca = { adSoyad: string; unvan: string | null; neden: string; dersler: string[] }

export type OkumaDurumu = 'Calisiyor' | 'Bitti' | 'Hata'

export type KaynakOkumaDurumu = { id: string; kaynak: string; durum: OkumaDurumu; kontrol: number; toplam: number; hata: string | null }

export type BolognaOkumaYaniti = { durum: KaynakOkumaDurumu; onizleme: AktarimOnizlemesi | null }

export type AktarimSonucu = {
  sayilar: AktarimOnizlemesi['sayilar']
  acilanHesap: number
  sifreListesi: string | null
  sifreListesiDosyaAdi: string | null
}

export function useAktarimSablonuIndir() {
  const taban = useBolumTabani()
  return () => apiIndir(`${taban}/ders-aktarimi/sablon`, 'Ders_Verisi_Aktarim_Sablonu.xlsx')
}

export function useAktarimOnizle() {
  const taban = useBolumTabani()
  return useMutation({
    mutationFn: ({ dosya, yil }: { dosya: File; yil: string }) => apiFormGonder<AktarimOnizlemesi>(`${taban}/ders-aktarimi/onizleme`, dosya, { yil }),
  })
}

export function useAktarimUygula() {
  const taban = useBolumTabani()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ dosya, yil, parmakIzi }: { dosya: File; yil: string; parmakIzi: string }) =>
      apiFormGonder<AktarimSonucu>(`${taban}/ders-aktarimi/uygula`, dosya, { yil, parmakIzi }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['bolum', taban] }),
  })
}

/** Bologna sitesinden okumayı başlatır (arka planda; siteye aynı anda en fazla 3 istek). */
export function useBolognaOkumaBaslat() {
  const taban = useBolumTabani()
  return useMutation({
    mutationFn: (secmeliDersler: boolean) => apiPost<KaynakOkumaDurumu>(`${taban}/ders-aktarimi/bologna`, { secmeliDersler }),
  })
}

/** Okumanın ilerlemesi; sürerken saniyede bir yenilenir, bitince seçili yılın önizlemesi gelir. */
export function useBolognaOkuma(isId: string | null, yil: string) {
  const taban = useBolumTabani()
  return useQuery({
    queryKey: ['bolum', taban, 'bologna', isId, yil],
    queryFn: () => apiGet<BolognaOkumaYaniti>(`${taban}/ders-aktarimi/bologna/${isId}?yil=${encodeURIComponent(yil)}`),
    enabled: isId !== null && yil !== '',
    refetchInterval: (q) => (q.state.data?.durum.durum === 'Calisiyor' ? 1000 : false),
    staleTime: Infinity,
    retry: false,
  })
}

export function useBolognaEksikEpostaSablonuIndir(isId: string | null) {
  const taban = useBolumTabani()
  return () => apiIndir(`${taban}/ders-aktarimi/bologna/${isId}/eksik-eposta-sablonu`, 'Bologna_Ders_Verisi_Eksik_Epostalar.xlsx')
}

export function useBolognaUygula() {
  const taban = useBolumTabani()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ isId, yil, parmakIzi }: { isId: string; yil: string; parmakIzi: string }) =>
      apiPost<AktarimSonucu>(`${taban}/ders-aktarimi/bologna/${isId}/uygula`, { yil, parmakIzi }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['bolum', taban] }),
  })
}
