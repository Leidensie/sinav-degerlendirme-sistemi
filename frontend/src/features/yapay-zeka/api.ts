import { useQuery } from '@tanstack/react-query'
import { apiGet } from '@/lib/api'

export type YapayZekaDurumu = { yapilandirildi: boolean; mesaj: string }

/** Servis durumu oturum boyunca değişmez. */
export const useYapayZekaDurumu = () =>
  useQuery({ queryKey: ['yapay-zeka', 'durum'], queryFn: () => apiGet<YapayZekaDurumu>('/yapay-zeka/durum'), staleTime: Infinity })
