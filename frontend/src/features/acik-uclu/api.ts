import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { SinavTuru } from '@/features/dersler/types'
import { sinavAnahtari, sinavDegisti, sinavYolu } from '@/features/sinav-sihirbazi/api'
import { apiFormGonder, apiGet, apiIndir, apiPost, apiPut } from '@/lib/api'
import type { NotYukleme, PuanYuklemeSonucu, SoruYapisi } from './types'

export type SinavRef = { dersId: string; tur: SinavTuru }

const acikYolu = ({ dersId, tur }: SinavRef) => `${sinavYolu(dersId, tur)}/acik-uclu`

// ---- Adım 2 ----

export const useSoruYapisi = (s: SinavRef) =>
  useQuery({ queryKey: [...sinavAnahtari(s.dersId, s.tur), 'soru-yapisi'], queryFn: () => apiGet<SoruYapisi>(`${acikYolu(s)}/soru-yapisi`) })

export type SoruYapisiIstegi = { soruSayisi: number; maksPuan: number; dinamikPuan: boolean; soruPuanlari: number[] | null }

export function useSoruYapisiKaydet(s: SinavRef) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (istek: SoruYapisiIstegi) => apiPut<SoruYapisi>(`${acikYolu(s)}/soru-yapisi`, istek),
    onSuccess: (veri) => {
      queryClient.setQueryData([...sinavAnahtari(s.dersId, s.tur), 'soru-yapisi'], veri)
      sinavDegisti(queryClient, s.dersId, s.tur, veri.sinav)
    },
  })
}

// ---- Adım 3 ----

const puanAnahtari = (s: SinavRef) => [...sinavAnahtari(s.dersId, s.tur), 'puanlar']

export const usePuanlar = (s: SinavRef) => useQuery({ queryKey: puanAnahtari(s), queryFn: () => apiGet<NotYukleme>(`${acikYolu(s)}/puanlar`) })

export type PuanIslemi =
  | { tur: 'elle'; ogrenciNo: string; sinavNotu: number | null; soruPuanlari: (number | null)[] | null }
  | { tur: 'tamamla' }
  | { tur: 'sifirla' }

/** Yanıt adımın yeni durumudur: tabloya yazılır, sınavın diğer sorguları tazelenir. */
export function usePuanIslemi(s: SinavRef) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: PuanIslemi) =>
      i.tur === 'elle'
        ? apiPut<NotYukleme>(`${acikYolu(s)}/puanlar/elle`, { ogrenciNo: i.ogrenciNo, sinavNotu: i.sinavNotu, soruPuanlari: i.soruPuanlari })
        : apiPost<NotYukleme>(`${acikYolu(s)}/puanlar/${i.tur}`),
    onSuccess: (veri) => {
      queryClient.setQueryData(puanAnahtari(s), veri)
      sinavDegisti(queryClient, s.dersId, s.tur, veri.sinav)
    },
  })
}

export function usePuanYukle(s: SinavRef) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ dosya, degerSutunu }: { dosya: File; degerSutunu?: number }) =>
      apiFormGonder<PuanYuklemeSonucu>(`${acikYolu(s)}/puanlar/yukle`, dosya, { degerSutunu }),
    onSuccess: (veri) => {
      if (!veri.tablo) return
      queryClient.setQueryData(puanAnahtari(s), veri.tablo)
      sinavDegisti(queryClient, s.dersId, s.tur, veri.tablo.sinav)
    },
  })
}

export const puanSablonuIndir = (s: SinavRef) => apiIndir(`${acikYolu(s)}/puanlar/sablon`, 'Puan_Sablonu.xlsx')
