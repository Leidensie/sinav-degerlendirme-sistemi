import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { OptikFormatAyari } from '@/features/coktan-secmeli/types'
import type { AkademikDonemDurumu, Donem, SinavTuru } from '@/features/dersler/types'
import type { NotlandirmaYonetmeligi } from '@/features/donem/types'
import type { HarfAraligi, HarfNotuSemasi } from '@/features/not-duzenleme/types'
import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api'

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

/** Onaylanan talebin rastgele geçici şifresi (yalnız bu yanıtta). */
export type SifreTalebiOnayi = { talep: SifreTalebi; geciciSifre: string }

/** Yeni açılan ya da sıfırlanan hesabın geçici şifresi (yalnız bu yanıtta). */
export type GeciciSifre = { kullaniciId: string; adSoyad: string; eposta: string; geciciSifre: string }

const taleplerAnahtari = (taban: string) => ['sifre-talepleri', taban] as const

/** taban: Dekanlık için "/yonetim", bölüm başkanı için "/bolumler/{bolumId}". */
export function useSifreTalepleri(taban: string, durum: TalepDurumu) {
  return useQuery({
    queryKey: [...taleplerAnahtari(taban), durum],
    queryFn: () => apiGet<SifreTalebi[]>(`${taban}/sifre-talepleri?durum=${durum}`),
  })
}

export function useSifreTalebiIsle(taban: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, islem }: { id: string; islem: 'onayla' | 'reddet' }): Promise<SifreTalebiOnayi | SifreTalebi> =>
      islem === 'onayla'
        ? apiPost<SifreTalebiOnayi>(`${taban}/sifre-talepleri/${id}/onayla`)
        : apiPost<SifreTalebi>(`${taban}/sifre-talepleri/${id}/reddet`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: taleplerAnahtari(taban) }),
  })
}

// ---- Dekanlık: fakülte, bölümler, bölüm başkanları, akademik dönemler ----

export type Kisi = { id: string; adSoyad: string; eposta: string; unvan: string | null; aktif: boolean; mustChangePassword: boolean }

export type Bolum = { id: string; ad: string; baskan: Kisi | null; kullaniciSayisi: number; dersSayisi: number }

export type BaskanAtaIstegi =
  | { kullaniciId: string }
  | { adSoyad: string; eposta: string; personelNo: string; unvan: string | null; ogretimElemani: boolean }

export type BaskanAtandi = { bolum: Bolum; geciciSifre: string | null }

export type AkademikDonem = { id: string; yil: string; donem: Donem; durum: AkademikDonemDurumu; dersSayisi: number }

const dekanlikAnahtari = ['yonetim', 'dekanlik'] as const

export const useFakulte = () =>
  useQuery({ queryKey: [...dekanlikAnahtari, 'fakulte'], queryFn: () => apiGet<{ id: string; ad: string }>('/yonetim/fakulte') })

export const useBolumler = () =>
  useQuery({ queryKey: [...dekanlikAnahtari, 'bolumler'], queryFn: () => apiGet<Bolum[]>('/yonetim/bolumler') })

export type DekanlikIslemi =
  | { tur: 'fakulte-adi'; ad: string }
  | { tur: 'bolum-ekle'; ad: string }
  | { tur: 'bolum-adi'; id: string; ad: string }

export function useDekanlikIslemi() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: DekanlikIslemi): Promise<unknown> =>
      i.tur === 'fakulte-adi'
        ? apiPut('/yonetim/fakulte', { ad: i.ad })
        : i.tur === 'bolum-ekle'
          ? apiPost('/yonetim/bolumler', { ad: i.ad })
          : apiPut(`/yonetim/bolumler/${i.id}`, { ad: i.ad }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: dekanlikAnahtari }),
  })
}

export const useBolumKisileri = (bolumId: string | null) =>
  useQuery({
    queryKey: [...dekanlikAnahtari, 'bolum-kisileri', bolumId],
    queryFn: () => apiGet<Kisi[]>(`/yonetim/bolumler/${bolumId}/kullanicilar`),
    enabled: bolumId !== null,
  })

export function useBaskanAta() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ bolumId, istek }: { bolumId: string; istek: BaskanAtaIstegi }) =>
      apiPost<BaskanAtandi>(`/yonetim/bolumler/${bolumId}/baskan`, istek),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: dekanlikAnahtari }),
  })
}

export const useBaskanSifreSifirla = () =>
  useMutation({ mutationFn: (kullaniciId: string) => apiPost<GeciciSifre>(`/yonetim/kullanicilar/${kullaniciId}/sifre-sifirla`) })

export const useAkademikDonemler = () =>
  useQuery({ queryKey: [...dekanlikAnahtari, 'donemler'], queryFn: () => apiGet<AkademikDonem[]>('/yonetim/donemler') })

export function useDonemIslemi() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: { tur: 'ac'; yil: string; donem: Donem } | { tur: 'durum'; id: string; durum: AkademikDonemDurumu }) =>
      i.tur === 'ac'
        ? apiPost<AkademikDonem>('/yonetim/donemler', { yil: i.yil, donem: i.donem })
        : apiPut<AkademikDonem>(`/yonetim/donemler/${i.id}/durum`, { durum: i.durum }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: dekanlikAnahtari }),
  })
}

// ---- Notlandırma Yönetmeliği ----

export type NotlandirmaAyarlari = {
  yonetmelik: NotlandirmaYonetmeligi
  semalar: HarfNotuSemasi[]
  ciktiEsigi: number
  guncellemeTarihi: string | null
}

export type NotlandirmaIstegi = {
  semaAdi: string
  araliklar: HarfAraligi[]
  vizeAgirligi: number
  finalAgirligi: number
  gecmeEsigi: number
  sartliHarfler: string[]
  ganoEsigi: number
  ciktiEsigi: number
}

const notlandirmaAnahtari = ['yonetim', 'notlandirma'] as const

export const useNotlandirmaAyarlari = () =>
  useQuery({ queryKey: notlandirmaAnahtari, queryFn: () => apiGet<NotlandirmaAyarlari>('/yonetim/notlandirma') })

export function useNotlandirmaIslemi() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: { tur: 'kaydet'; istek: NotlandirmaIstegi } | { tur: 'sema-sil'; ad: string }) =>
      i.tur === 'kaydet'
        ? apiPut<NotlandirmaAyarlari>('/yonetim/notlandirma', i.istek)
        : apiDelete<NotlandirmaAyarlari>(`/yonetim/notlandirma/semalar/${encodeURIComponent(i.ad)}`),
    onSuccess: (veri) => queryClient.setQueryData(notlandirmaAnahtari, veri),
  })
}

// ---- Optik Form Ayarları ----

export type SinavTuruKodlari = Record<SinavTuru, string>

export type OptikFormAyarlari = {
  format: OptikFormatAyari
  sinavTuruKodlari: SinavTuruKodlari
  ornekSatirlar: string[]
  guncellemeTarihi: string | null
}

const optikAnahtari = ['yonetim', 'optik-form'] as const

export const useOptikFormAyarlari = () =>
  useQuery({ queryKey: optikAnahtari, queryFn: () => apiGet<OptikFormAyarlari>('/yonetim/optik-form') })

export function useOptikFormKaydet() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (istek: { format: OptikFormatAyari; sinavTuruKodlari: SinavTuruKodlari }) =>
      apiPut<OptikFormAyarlari>('/yonetim/optik-form', istek),
    onSuccess: (veri) => queryClient.setQueryData(optikAnahtari, veri),
  })
}
