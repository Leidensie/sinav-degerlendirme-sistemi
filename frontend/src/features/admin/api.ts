import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { OptikFormatAyari } from '@/features/coktan-secmeli/types'
import type { Donem, SinavTuru } from '@/features/dersler/types'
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

// ---- Kullanıcı İşlemleri ----

export type YonetimKullanicisi = {
  id: string
  adSoyad: string
  eposta: string
  personelNo: string
  unvan: string | null
  yonetici: boolean
  ogretimUyesi: boolean
  aktif: boolean
  mustChangePassword: boolean
  dersSayisi: number
}

export type KullaniciEkleIstegi = {
  adSoyad: string
  eposta: string
  personelNo: string
  unvan: string | null
  yonetici: boolean
  ogretimUyesi: boolean
}

export type KullaniciEklendi = { kullanici: YonetimKullanicisi; varsayilanSifre: string }

export type YonetimDersi = {
  id: string
  kod: string
  ad: string
  akademikYil: string
  donem: Donem
  egitmenler: { id: string; adSoyad: string; aktif: boolean }[]
}

export type YonetimDersleri = { yil: string; yillar: string[]; dersler: YonetimDersi[] }

const kullanicilarAnahtari = ['yonetim', 'kullanicilar'] as const
const derslerAnahtari = ['yonetim', 'dersler'] as const

export const useYonetimKullanicilari = () =>
  useQuery({ queryKey: kullanicilarAnahtari, queryFn: () => apiGet<YonetimKullanicisi[]>('/yonetim/kullanicilar') })

export function useKullaniciEkle() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (istek: KullaniciEkleIstegi) => apiPost<KullaniciEklendi>('/yonetim/kullanicilar', istek),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: kullanicilarAnahtari }),
  })
}

export type KullaniciIslemi =
  | { tur: 'roller'; id: string; yonetici: boolean; ogretimUyesi: boolean }
  | { tur: 'pasiflestir' | 'aktiflestir'; id: string }

export function useKullaniciIslemi() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: KullaniciIslemi) =>
      i.tur === 'roller'
        ? apiPut<YonetimKullanicisi>(`/yonetim/kullanicilar/${i.id}/roller`, { yonetici: i.yonetici, ogretimUyesi: i.ogretimUyesi })
        : apiPost<YonetimKullanicisi>(`/yonetim/kullanicilar/${i.id}/${i.tur}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['yonetim'] }),
  })
}

export const useYonetimDersleri = (yil: string | null) =>
  useQuery({
    queryKey: [...derslerAnahtari, yil ?? ''],
    queryFn: () => apiGet<YonetimDersleri>(`/yonetim/dersler${yil ? `?yil=${encodeURIComponent(yil)}` : ''}`),
    placeholderData: (onceki) => onceki,
  })

export function useEgitmenIslemi() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ dersId, kullaniciId, ekle }: { dersId: string; kullaniciId: string; ekle: boolean }) =>
      ekle
        ? apiPost<YonetimDersi>(`/yonetim/dersler/${dersId}/egitmenler`, { kullaniciId })
        : apiDelete<YonetimDersi>(`/yonetim/dersler/${dersId}/egitmenler/${kullaniciId}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['yonetim'] }),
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
