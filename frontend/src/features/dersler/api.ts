import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api'
import type { AkademikYillar, DersDetay, DersOzeti, Egitmen, YardimciAdayi } from './types'

const derslerAnahtari = ['dersler'] as const

export function useAkademikYillar() {
  return useQuery({
    queryKey: [...derslerAnahtari, 'yillar'],
    queryFn: () => apiGet<AkademikYillar>('/akademik-yillar'),
  })
}

export function useDersler(yil: string | undefined) {
  return useQuery({
    queryKey: [...derslerAnahtari, 'liste', yil],
    queryFn: () => apiGet<DersOzeti[]>(`/dersler?yil=${encodeURIComponent(yil ?? '')}`),
    enabled: yil !== undefined,
  })
}

export function useDers(dersId: string | undefined) {
  return useQuery({
    queryKey: [...derslerAnahtari, 'detay', dersId],
    queryFn: () => apiGet<DersDetay>(`/dersler/${dersId}`),
    enabled: dersId !== undefined,
    retry: false,
  })
}

/** Eğitmenin dersine atayabileceği yardımcılar: bölümdeki aktif yardımcı öğretim elemanları. */
export function useYardimciAdaylari(dersId: string, etkin: boolean) {
  return useQuery({
    queryKey: [...derslerAnahtari, 'yardimci-adaylari', dersId],
    queryFn: () => apiGet<YardimciAdayi[]>(`/dersler/${dersId}/yardimci-adaylari`),
    enabled: etkin,
  })
}

export function useYardimciIslemi(dersId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: { tur: 'ekle' | 'cikar'; kullaniciId: string }) =>
      i.tur === 'ekle'
        ? apiPost<Egitmen[]>(`/dersler/${dersId}/yardimcilar`, { kullaniciId: i.kullaniciId })
        : apiDelete<Egitmen[]>(`/dersler/${dersId}/yardimcilar/${i.kullaniciId}`),
    onSuccess: (yardimcilar) =>
      queryClient.setQueryData<DersDetay>([...derslerAnahtari, 'detay', dersId], (d) => (d ? { ...d, yardimcilar } : d)),
  })
}
