import { useQuery } from '@tanstack/react-query'
import type { SinavTuru } from '@/features/dersler/types'
import { sinavAnahtari, sinavYolu } from '@/features/sinav-sihirbazi/api'
import { apiGet, apiIndir } from '@/lib/api'
import type { SinavAnalizi } from './types'

export const useSinavAnalizi = (dersId: string, tur: SinavTuru) =>
  useQuery({
    queryKey: [...sinavAnahtari(dersId, tur), 'analiz'],
    queryFn: () => apiGet<SinavAnalizi>(`${sinavYolu(dersId, tur)}/analiz`),
    retry: false,
  })

export const analizExcelIndir = (dersId: string, tur: SinavTuru) => apiIndir(`${sinavYolu(dersId, tur)}/analiz/excel`, 'Analiz.xlsx')
