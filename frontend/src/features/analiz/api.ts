import { useQuery } from '@tanstack/react-query'
import type { SinavTuru } from '@/features/dersler/types'
import { sinavAnahtari, sinavYolu } from '@/features/sinav-sihirbazi/api'
import { apiGet, apiIndir } from '@/lib/api'
import type { AcikUcluAnalizi, SinavAnalizi } from './types'

export const useSinavAnalizi = (dersId: string, tur: SinavTuru, etkin = true) =>
  useQuery({
    queryKey: [...sinavAnahtari(dersId, tur), 'analiz'],
    queryFn: () => apiGet<SinavAnalizi>(`${sinavYolu(dersId, tur)}/analiz`),
    retry: false,
    enabled: etkin,
  })

export const analizExcelIndir = (dersId: string, tur: SinavTuru) => apiIndir(`${sinavYolu(dersId, tur)}/analiz/excel`, 'Analiz.xlsx')

/** Resmi TF-BM-SBA-01 formu (Analiz, Liste, İOK Kağıt); iki sınav formatında da aynı uç. */
export const resmiFormIndir = (dersId: string, tur: SinavTuru) => apiIndir(`${sinavYolu(dersId, tur)}/analiz/resmi-form`, 'TF-BM-SBA-01.xlsx')

export const useAcikUcluAnalizi = (dersId: string, tur: SinavTuru, etkin = true) =>
  useQuery({
    queryKey: [...sinavAnahtari(dersId, tur), 'acik-uclu-analiz'],
    queryFn: () => apiGet<AcikUcluAnalizi>(`${sinavYolu(dersId, tur)}/acik-uclu/analiz`),
    retry: false,
    enabled: etkin,
  })

export const acikUcluAnalizExcelIndir = (dersId: string, tur: SinavTuru) =>
  apiIndir(`${sinavYolu(dersId, tur)}/acik-uclu/analiz/excel`, 'Acik_Uclu_Analiz.xlsx')
