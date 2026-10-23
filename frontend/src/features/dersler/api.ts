import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api'
import type { AkademikYillar, DersDetay, DersGuncelleIstegi, DersOlusturIstegi, DersOzeti } from './types'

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

export function useDersGuncelle(dersId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (istek: DersGuncelleIstegi) => apiPut<DersOzeti>(`/dersler/${dersId}`, istek),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: derslerAnahtari }),
  })
}

export function useDersSil(dersId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => apiDelete(`/dersler/${dersId}`),
    onSuccess: () => {
      // Silinen dersin detayı yeniden istenmesin (403 döner). Panoya dönülünce önbellekteki eski liste yenilenene
      // kadar silinen ders bir an görünmesin diye listelerden hemen çıkarılır; sonra her şey tazelenir.
      queryClient.removeQueries({ queryKey: [...derslerAnahtari, 'detay', dersId] })
      queryClient.setQueriesData<DersOzeti[]>({ queryKey: [...derslerAnahtari, 'liste'] }, (liste) =>
        liste?.filter((d) => d.id !== dersId),
      )
      return queryClient.invalidateQueries({ queryKey: derslerAnahtari })
    },
  })
}
