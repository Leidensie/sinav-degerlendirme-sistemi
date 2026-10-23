import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiGet, apiPost } from '@/lib/api'
import type { AkademikYillar, DersDetay, DersOlusturIstegi, DersOzeti } from './types'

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

export function useDersOlustur() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (istek: DersOlusturIstegi) => apiPost<DersOzeti>('/dersler', istek),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: derslerAnahtari }),
  })
}
