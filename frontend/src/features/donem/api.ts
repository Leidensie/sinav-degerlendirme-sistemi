import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiGet, apiIndir, apiPost } from '@/lib/api'
import type { DonemDegerlendirmesi } from './types'

const donemYolu = (dersId: string) => `/dersler/${dersId}/donem-degerlendirme`
const donemAnahtari = (dersId: string) => ['dersler', 'detay', dersId, 'donem'] as const

/** Rapor; ilk açılışta sunucu güncel kuralları dönem kaydına kopyalar. */
export const useDonemDegerlendirmesi = (dersId: string) =>
  useQuery({ queryKey: donemAnahtari(dersId), queryFn: () => apiGet<DonemDegerlendirmesi>(donemYolu(dersId)), retry: false })

/** Dönem Excel'i: Kurs Özeti, Öğrenci Puanları, Sınav İstatistikleri, Öğrenme Çıktıları. */
export const donemExcelIndir = (dersId: string) => apiIndir(`${donemYolu(dersId)}/excel`, 'Donem_Degerlendirmesi.xlsx')

export function useYenidenHesapla(dersId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => apiPost<DonemDegerlendirmesi>(`${donemYolu(dersId)}/yeniden-hesapla`),
    onSuccess: (veri) => queryClient.setQueryData(donemAnahtari(dersId), veri),
  })
}
