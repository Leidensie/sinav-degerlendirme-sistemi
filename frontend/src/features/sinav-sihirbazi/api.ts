import { useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { SinavFormati, SinavTuru } from '@/features/dersler/types'
import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api'
import type { Sinav } from './types'

export const sinavYolu = (dersId: string, tur: SinavTuru) => `/dersler/${dersId}/sinavlar/${tur}`

/** Bir sınavın tüm sihirbaz sorguları bu önekle başlar. */
export const sinavAnahtari = (dersId: string, tur: SinavTuru) => ['sinavlar', dersId, tur] as const

/**
 * Sihirbazda bir adım değişince sunucu bağlı adımları sıfırlayabilir: sınavın tüm sorguları ve ders kartı tazelenir.
 * Yanıttaki güncel sınav özeti hemen yazılır (adım göstergesi beklemeden güncellenir).
 */
export function sinavDegisti(queryClient: QueryClient, dersId: string, tur: SinavTuru, sinav?: Sinav) {
  if (sinav) queryClient.setQueryData([...sinavAnahtari(dersId, tur), 'ozet'], sinav)
  void queryClient.invalidateQueries({ queryKey: sinavAnahtari(dersId, tur) })
  void queryClient.invalidateQueries({ queryKey: ['dersler', 'detay', dersId] })
}

export function useSinav(dersId: string, tur: SinavTuru) {
  return useQuery({
    queryKey: [...sinavAnahtari(dersId, tur), 'ozet'],
    queryFn: () => apiGet<Sinav>(sinavYolu(dersId, tur)),
    retry: false,
  })
}

export function useSinavOlustur(dersId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (istek: { tur: SinavTuru; format: SinavFormati }) => apiPost<Sinav>(`/dersler/${dersId}/sinavlar`, istek),
    onSuccess: (sinav) => sinavDegisti(queryClient, dersId, sinav.tur, sinav),
  })
}

/** Sınav tarihi (isteğe bağlı); tamamlanmış sınavda da değiştirilebilir. Analiz ve dönem sorguları tazelenir. */
export function useSinavTarihiKaydet(dersId: string, tur: SinavTuru) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (sinavTarihi: string | null) => apiPut<Sinav>(`${sinavYolu(dersId, tur)}/tarih`, { sinavTarihi }),
    // Ders detayıyla birlikte dönem değerlendirmesi de (aynı önek) tazelenir.
    onSuccess: (sinav) => sinavDegisti(queryClient, dersId, tur, sinav),
  })
}

export function useSinavSil(dersId: string, tur: SinavTuru) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => apiDelete(sinavYolu(dersId, tur)),
    onSuccess: () => {
      queryClient.removeQueries({ queryKey: sinavAnahtari(dersId, tur) })
      return queryClient.invalidateQueries({ queryKey: ['dersler', 'detay', dersId] })
    },
  })
}
