import { useMutation, useQuery } from '@tanstack/react-query'
import { apiGet, apiPost } from '@/lib/api'
import type { GirisYaniti, Kullanici } from './types'

export const benAnahtari = ['auth', 'ben'] as const

export function useBen(etkin: boolean) {
  return useQuery({
    queryKey: benAnahtari,
    queryFn: () => apiGet<Kullanici>('/auth/ben'),
    enabled: etkin,
    retry: false,
    staleTime: Infinity,
  })
}

export function useGiris() {
  return useMutation({
    mutationFn: (istek: { eposta: string; sifre: string }) => apiPost<GirisYaniti>('/auth/giris', istek),
  })
}

export function useSifreDegistir() {
  return useMutation({
    mutationFn: (istek: { mevcutSifre: string; yeniSifre: string }) =>
      apiPost<GirisYaniti>('/auth/sifre-degistir', istek),
  })
}

export function useSifremiUnuttum() {
  return useMutation({
    mutationFn: (istek: { eposta: string }) => apiPost('/auth/sifremi-unuttum', istek),
  })
}
