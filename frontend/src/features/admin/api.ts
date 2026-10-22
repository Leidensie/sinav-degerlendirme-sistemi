import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiGet, apiPost } from '@/lib/api'

export type TalepDurumu = 'Bekleyen' | 'Onaylanan' | 'Reddedilen'

export type SifreTalebi = {
  id: string
  kullaniciId: string
  adSoyad: string
  eposta: string
  tarih: string
  durum: TalepDurumu
  islemTarihi: string | null
}

const taleplerAnahtari = ['yonetim', 'sifre-talepleri'] as const

export function useSifreTalepleri(durum: TalepDurumu) {
  return useQuery({
    queryKey: [...taleplerAnahtari, durum],
    queryFn: () => apiGet<SifreTalebi[]>(`/yonetim/sifre-talepleri?durum=${durum}`),
  })
}

export function useSifreTalebiIsle() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, islem }: { id: string; islem: 'onayla' | 'reddet' }) =>
      apiPost<SifreTalebi>(`/yonetim/sifre-talepleri/${id}/${islem}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: taleplerAnahtari }),
  })
}
