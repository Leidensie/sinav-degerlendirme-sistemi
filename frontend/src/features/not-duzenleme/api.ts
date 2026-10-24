import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { SinavTuru } from '@/features/dersler/types'
import { sinavAnahtari, sinavDegisti, sinavYolu } from '@/features/sinav-sihirbazi/api'
import { apiDelete, apiFormGonder, apiGet, apiIndir, apiPost, apiPut } from '@/lib/api'
import type { EkNotTuru, EkNotYuklemeSonucu, ElleDuzeltme, NotDuzenleme, PuanAlani, YuklemeHedefi } from './types'

export type SinavRef = { dersId: string; tur: SinavTuru }

const notYolu = ({ dersId, tur }: SinavRef) => `${sinavYolu(dersId, tur)}/not-duzenleme`
const notAnahtari = ({ dersId, tur }: SinavRef) => [...sinavAnahtari(dersId, tur), 'not-duzenleme'] as const

export const useNotDuzenleme = (s: SinavRef) =>
  useQuery({ queryKey: notAnahtari(s), queryFn: () => apiGet<NotDuzenleme>(notYolu(s)) })

export const useDuzeltmeGecmisi = (s: SinavRef, ogrenciNo: string | null) =>
  useQuery({
    queryKey: [...notAnahtari(s), 'gecmis', ogrenciNo],
    queryFn: () => apiGet<ElleDuzeltme[]>(`${notYolu(s)}/gecmis/${encodeURIComponent(ogrenciNo!)}`),
    enabled: ogrenciNo !== null,
  })

export type KalemGirdisi = { ad: string; tur: EkNotTuru; agirlik: number | null }

export type NotIslemi =
  | { tur: 'kalem-ekle'; kalem: KalemGirdisi }
  | { tur: 'kalem-guncelle'; kalemId: string; kalem: KalemGirdisi }
  | { tur: 'kalem-sil'; kalemId: string }
  | { tur: 'degerler'; kalemId: string; degerler: { ogrenciNo: string; deger: number | null }[] }
  | { tur: 'elle-duzelt'; ogrenciNo: string; alan: PuanAlani; yeniPuan: number | null; aciklama: string | null }
  | { tur: 'sifirla' }
  | { tur: 'tamamla' }

function istek(yol: string, i: NotIslemi): Promise<NotDuzenleme> {
  switch (i.tur) {
    case 'kalem-ekle':
      return apiPost(`${yol}/kalemler`, i.kalem)
    case 'kalem-guncelle':
      return apiPut(`${yol}/kalemler/${i.kalemId}`, i.kalem)
    case 'kalem-sil':
      return apiDelete(`${yol}/kalemler/${i.kalemId}`)
    case 'degerler':
      return apiPut(`${yol}/kalemler/${i.kalemId}/degerler`, { degerler: i.degerler })
    case 'elle-duzelt':
      return apiPost(`${yol}/elle-duzeltme`, { ogrenciNo: i.ogrenciNo, alan: i.alan, yeniPuan: i.yeniPuan, aciklama: i.aciklama })
    case 'sifirla':
      return apiPost(`${yol}/sifirla`)
    case 'tamamla':
      return apiPost(`${yol}/tamamla`)
  }
}

/** Yanıt tablonun yeni durumudur: sorgu verisine yazılır, adım göstergesi ve ders kartı tazelenir. */
export function useNotIslemi(s: SinavRef) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: NotIslemi) => istek(notYolu(s), i),
    onSuccess: (veri) => {
      queryClient.setQueryData(notAnahtari(s), veri)
      queryClient.setQueryData([...sinavAnahtari(s.dersId, s.tur), 'ozet'], veri.sinav)
      void queryClient.invalidateQueries({ queryKey: [...notAnahtari(s), 'gecmis'] })
      void queryClient.invalidateQueries({ queryKey: ['dersler', 'detay', s.dersId] })
    },
  })
}

export function useEkNotYukle(s: SinavRef) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ dosya, hedef, degerSutunu }: { dosya: File; hedef: YuklemeHedefi; degerSutunu: number | null }) =>
      apiFormGonder<EkNotYuklemeSonucu>(`${notYolu(s)}/excel-yukle`, dosya, {
        kalemId: hedef.tur === 'mevcut' ? hedef.kalemId : null,
        yeniKalemAdi: hedef.tur === 'yeni' ? hedef.ad : null,
        yeniKalemTuru: hedef.tur === 'yeni' ? hedef.kalemTuru : null,
        yeniKalemAgirligi: hedef.tur === 'yeni' ? hedef.agirlik : null,
        degerSutunu,
      }),
    onSuccess: (sonuc) => {
      if (!sonuc.tablo) return
      queryClient.setQueryData(notAnahtari(s), sonuc.tablo)
      sinavDegisti(queryClient, s.dersId, s.tur, sonuc.tablo.sinav)
    },
  })
}

export const notExcelIndir = (s: SinavRef) => apiIndir(`${notYolu(s)}/excel`, 'Notlar.xlsx')

export const ekNotSablonuIndir = (s: SinavRef) => apiIndir(`${notYolu(s)}/sablon`, 'Ek_Not_Sablonu.xlsx')
