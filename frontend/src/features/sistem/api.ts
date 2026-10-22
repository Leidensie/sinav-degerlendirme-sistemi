import { useQuery } from '@tanstack/react-query'
import { apiIstegi } from '@/lib/api'

export function useSaglikDurumu() {
  return useQuery({
    queryKey: ['sistem', 'saglik'],
    queryFn: async () => (await apiIstegi('/saglik')).text(),
  })
}
