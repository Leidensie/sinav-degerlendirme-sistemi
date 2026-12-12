import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { SinavTuru } from '@/features/dersler/types'
import { sinavAnahtari, sinavDegisti, sinavYolu } from '@/features/sinav-sihirbazi/api'
import type { Sinav } from '@/features/sinav-sihirbazi/types'
import { apiGet, apiPost, apiPut } from '@/lib/api'
import type { KaynakCiktisi, KopyaKaynagi, OgrenmeCiktilari, TaslakCikti } from './types'

export type SinavRef = { dersId: string; tur: SinavTuru }

const anahtar = ({ dersId, tur }: SinavRef) => [...sinavAnahtari(dersId, tur), 'ogrenme-ciktilari'] as const

export const useOgrenmeCiktilari = (s: SinavRef) =>
  useQuery({ queryKey: anahtar(s), queryFn: () => apiGet<OgrenmeCiktilari>(`${sinavYolu(s.dersId, s.tur)}/ogrenme-ciktilari`) })

/** Dersin (aynı ders kodunun) önceki sınavlarda kullanılmış çıktıları. */
export const useCiktiKatalogu = (dersId: string) =>
  useQuery({ queryKey: ['dersler', dersId, 'ogrenme-ciktilari'], queryFn: () => apiGet<KaynakCiktisi[]>(`/dersler/${dersId}/ogrenme-ciktilari`) })

export const useKopyaKaynaklari = (s: SinavRef, etkin: boolean) =>
  useQuery({
    queryKey: [...anahtar(s), 'kopya-kaynaklari'],
    queryFn: () => apiGet<KopyaKaynagi[]>(`${sinavYolu(s.dersId, s.tur)}/ogrenme-ciktilari/kopya-kaynaklari`),
    enabled: etkin,
  })

export type CiktiIslemi =
  | { tur: 'esleme-kaydet'; eslemeler: Record<string, number[]>; sikEslemeleri?: Record<string, (string | null)[]> }
  | { tur: 'esleme-sifirla' }
  | { tur: 'kaydet'; ciktilar: TaslakCikti[] }
  | { tur: 'tamamla' }

function istek(yol: string, i: CiktiIslemi): Promise<OgrenmeCiktilari> {
  switch (i.tur) {
    case 'esleme-kaydet':
      return apiPut(`${yol}/kitapcik-eslemesi`, { eslemeler: i.eslemeler, sikEslemeleri: i.sikEslemeleri })
    case 'esleme-sifirla':
      return apiPost(`${yol}/kitapcik-eslemesi/sifirla`)
    case 'kaydet':
      return apiPut(`${yol}/ogrenme-ciktilari`, {
        ciktilar: i.ciktilar.map((c) => ({ ogrenmeCiktisiId: c.ogrenmeCiktisiId, aciklama: c.aciklama, sorular: c.sorular })),
      })
    case 'tamamla':
      return apiPost(`${yol}/ogrenme-ciktilari/tamamla`)
  }
}

/** Yanıt adımın yeni durumudur; sınav özeti, ders kartı ve katalog tazelenir. */
export function useCiktiIslemi(s: SinavRef) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: CiktiIslemi) => istek(sinavYolu(s.dersId, s.tur), i),
    onSuccess: (veri) => {
      queryClient.setQueryData(anahtar(s), veri)
      queryClient.setQueryData([...sinavAnahtari(s.dersId, s.tur), 'ozet'], veri.sinav)
      void queryClient.invalidateQueries({ queryKey: ['dersler', 'detay', s.dersId] })
      void queryClient.invalidateQueries({ queryKey: ['dersler', s.dersId, 'ogrenme-ciktilari'] })
    },
  })
}

/** Tamamlanmış sınavı verileriyle taslağa döndürür. */
export function useDuzenlemeyeAc(s: SinavRef) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => apiPost<Sinav>(`${sinavYolu(s.dersId, s.tur)}/duzenlemeye-ac`),
    onSuccess: (sinav) => sinavDegisti(queryClient, s.dersId, s.tur, sinav),
  })
}
