import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiFormGonder, apiGet, apiIndir, apiPost, apiPut } from '@/lib/api'
import type { DonemDegerlendirmesi, GanoYuklemeSonucu } from './types'

const donemYolu = (dersId: string) => `/dersler/${dersId}/donem-degerlendirme`
const donemAnahtari = (dersId: string) => ['dersler', 'detay', dersId, 'donem'] as const

/** Rapor; ilk açılışta sunucu güncel kuralları dönem kaydına kopyalar. */
export const useDonemDegerlendirmesi = (dersId: string) =>
  useQuery({ queryKey: donemAnahtari(dersId), queryFn: () => apiGet<DonemDegerlendirmesi>(donemYolu(dersId)), retry: false })

/** Dönem Excel'i: Kurs Özeti, Öğrenci Puanları, Sınav İstatistikleri, Öğrenme Çıktıları. */
export const donemExcelIndir = (dersId: string) => apiIndir(`${donemYolu(dersId)}/excel`, 'Donem_Degerlendirmesi.xlsx')

export type DonemIslemi = { tur: 'yeniden-hesapla' } | { tur: 'gano'; degerler: { ogrenciNo: string; gano: number | null }[] }

export function useDonemIslemi(dersId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: DonemIslemi) =>
      i.tur === 'yeniden-hesapla'
        ? apiPost<DonemDegerlendirmesi>(`${donemYolu(dersId)}/yeniden-hesapla`)
        : apiPut<DonemDegerlendirmesi>(`${donemYolu(dersId)}/gano`, { degerler: i.degerler }),
    onSuccess: (veri) => queryClient.setQueryData(donemAnahtari(dersId), veri),
  })
}

export function useGanoYukle(dersId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ dosya, degerSutunu }: { dosya: File; degerSutunu: number | null }) =>
      apiFormGonder<GanoYuklemeSonucu>(`${donemYolu(dersId)}/gano/excel-yukle`, dosya, { degerSutunu }),
    onSuccess: (sonuc) => {
      if (sonuc.rapor) queryClient.setQueryData(donemAnahtari(dersId), sonuc.rapor)
    },
  })
}
