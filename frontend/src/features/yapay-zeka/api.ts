import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { SinavTuru } from '@/features/dersler/types'
import { sinavAnahtari, sinavYolu } from '@/features/sinav-sihirbazi/api'
import { apiFormGonder, apiGet, apiPost, apiPut } from '@/lib/api'

type SinavRef = { dersId: string; tur: SinavTuru }

/** model: kullanılan model adı; yapılandırılmadıysa null. */
export type YapayZekaDurumu = { yapilandirildi: boolean; model: string | null; mesaj: string }

/** secenekler: şık harfi → metni. okunamadi: model soruyu tam okuyamadı (önizlemede vurgulanır). */
export type SoruMetni = {
  soruNo: number
  metin: string
  secenekler: Record<string, string>
  dogruCevap: string | null
  puan: number | null
  okunamadi: boolean
}

export type KitapcikMetni = { kitapcik: string; sorular: SoruMetni[] }
export type KitapcikOnizlemesi = { kitapcik: string; sorular: SoruMetni[]; uyarilar: string[]; model: string | null }
export type SoruEslemeOnerisi = { kitapcikSoruNo: number; aSoruNo: number | null; sikEslemesi: string | null; gerekce: string | null }
export type SoruCiktiOnerisi = { soruNo: number; birincil: number | null; ikincil: number | null; gerekce: string | null }
export type CiktiMetni = { sira: number; aciklama: string }

/** Servis durumu oturum boyunca değişmez. */
export const useYapayZekaDurumu = () =>
  useQuery({ queryKey: ['yapay-zeka', 'durum'], queryFn: () => apiGet<YapayZekaDurumu>('/yapay-zeka/durum'), staleTime: Infinity })

const metinAnahtari = ({ dersId, tur }: SinavRef) => [...sinavAnahtari(dersId, tur), 'kitapcik-metinleri']

export const useKitapcikMetinleri = (s: SinavRef) =>
  useQuery({
    queryKey: metinAnahtari(s),
    queryFn: async () => (await apiGet<{ kitapciklar: KitapcikMetni[] }>(`${sinavYolu(s.dersId, s.tur)}/kitapcik-metinleri`)).kitapciklar,
  })

/** (a) Soru kitapçığını okur; sonuç önizlemedir, kaydedilmez. */
export const useKitapcikOku = (s: SinavRef) =>
  useMutation({
    mutationFn: ({ dosya, kitapcik }: { dosya: File; kitapcik: string }) =>
      apiFormGonder<KitapcikOnizlemesi>(`${sinavYolu(s.dersId, s.tur)}/yapay-zeka/kitapcik`, dosya, { kitapcik }),
  })

/** Önizlemede düzeltilen soru metinlerini onaylar. */
export const useKitapcikMetniKaydet = (s: SinavRef) => {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (m: KitapcikMetni) => apiPut<{ kitapciklar: KitapcikMetni[] }>(`${sinavYolu(s.dersId, s.tur)}/kitapcik-metinleri`, m),
    onSuccess: (veri) => queryClient.setQueryData(metinAnahtari(s), veri.kitapciklar),
  })
}

/** (b) Kitapçığın A'ya soru ve şık eşlemesi önerisi. */
export const useEslemeOner = (s: SinavRef) =>
  useMutation({
    mutationFn: (kitapcik: string) =>
      apiPost<SoruEslemeOnerisi[]>(`${sinavYolu(s.dersId, s.tur)}/yapay-zeka/kitapcik-esleme?kitapcik=${encodeURIComponent(kitapcik)}`),
  })

/** (c) Soru–öğrenme çıktısı önerisi (ekrandaki çıktılarla). */
export const useCiktiOner = (s: SinavRef) =>
  useMutation({
    mutationFn: (ciktilar: CiktiMetni[]) => apiPost<SoruCiktiOnerisi[]>(`${sinavYolu(s.dersId, s.tur)}/yapay-zeka/cikti-onerisi`, { ciktilar }),
  })

/** (d) Değerlendirme taslağı (kaydedilmez). */
export const useDegerlendirmeOner = (s: SinavRef) =>
  useMutation({ mutationFn: () => apiPost<{ metin: string | null }>(`${sinavYolu(s.dersId, s.tur)}/yapay-zeka/degerlendirme`) })

/** Değerlendirmeyi kaydeder; analiz verisi tazelenir (resmi form da onu kullanır). */
export const useDegerlendirmeKaydet = (s: SinavRef) => {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (metin: string) => apiPut<{ metin: string | null }>(`${sinavYolu(s.dersId, s.tur)}/degerlendirme`, { metin }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: sinavAnahtari(s.dersId, s.tur) }),
  })
}
