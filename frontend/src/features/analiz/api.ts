import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import type { SinavTuru } from '@/features/dersler/types'
import { sinavAnahtari, sinavYolu } from '@/features/sinav-sihirbazi/api'
import { apiGet, apiIndir } from '@/lib/api'
import type { AcikUcluAnalizi, IokKagitlari, SinavAnalizi } from './types'

export const useSinavAnalizi = (dersId: string, tur: SinavTuru, etkin = true) =>
  useQuery({
    queryKey: [...sinavAnahtari(dersId, tur), 'analiz'],
    queryFn: () => apiGet<SinavAnalizi>(`${sinavYolu(dersId, tur)}/analiz`),
    retry: false,
    enabled: etkin,
  })

export const analizExcelIndir = (dersId: string, tur: SinavTuru) => apiIndir(`${sinavYolu(dersId, tur)}/analiz/excel`, 'Analiz.xlsx')

/** Resmi TF-BM-SBA-01 formu (Analiz, Liste, İOK Kağıt); iki sınav formatında da aynı uç. İOK sayfası her gruptan `kagit` kağıtla. */
export const resmiFormIndir = (dersId: string, tur: SinavTuru, kagit = 1) =>
  apiIndir(`${sinavYolu(dersId, tur)}/analiz/resmi-form?kagit=${kagit}`, 'TF-BM-SBA-01.xlsx')

/** İyi / Orta / Kötü kağıtlar (GEREKSINIMLER-v2 §6). */
export const useIokKagitlari = (dersId: string, tur: SinavTuru, kagit: number) =>
  useQuery({
    queryKey: [...sinavAnahtari(dersId, tur), 'kagitlar', kagit],
    queryFn: () => apiGet<IokKagitlari>(`${sinavYolu(dersId, tur)}/analiz/kagitlar?kagit=${kagit}`),
    placeholderData: keepPreviousData,
    retry: false,
  })

export const iokKagitlariIndir = (dersId: string, tur: SinavTuru, kagit: number) =>
  apiIndir(`${sinavYolu(dersId, tur)}/analiz/kagitlar/excel?kagit=${kagit}`, 'IOK_Kagitlar.xlsx')

/** Seçilen kağıt sayısı adres çubuğunda (?kagit=n) durur: resmi form ve İOK bölümü aynı değeri kullanır. */
export function useKagitSayisi(): [number, (n: number) => void] {
  const [params, setParams] = useSearchParams()
  const n = Number(params.get('kagit'))
  const deger = Number.isInteger(n) && n >= 1 && n <= 10 ? n : 1
  return [
    deger,
    (yeni: number) =>
      setParams(
        (p) => {
          if (yeni === 1) p.delete('kagit')
          else p.set('kagit', String(yeni))
          return p
        },
        { replace: true },
      ),
  ]
}

export const useAcikUcluAnalizi = (dersId: string, tur: SinavTuru, etkin = true) =>
  useQuery({
    queryKey: [...sinavAnahtari(dersId, tur), 'acik-uclu-analiz'],
    queryFn: () => apiGet<AcikUcluAnalizi>(`${sinavYolu(dersId, tur)}/acik-uclu/analiz`),
    retry: false,
    enabled: etkin,
  })

export const acikUcluAnalizExcelIndir = (dersId: string, tur: SinavTuru) =>
  apiIndir(`${sinavYolu(dersId, tur)}/acik-uclu/analiz/excel`, 'Acik_Uclu_Analiz.xlsx')
