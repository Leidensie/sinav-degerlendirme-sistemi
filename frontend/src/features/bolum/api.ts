import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { GeciciSifre } from '@/features/admin/api'
import type { AkademikDonemDurumu, Donem, DersGuncelleIstegi, DersOlusturIstegi, DersOzeti, OgretimTuru } from '@/features/dersler/types'
import { useOturum } from '@/features/auth/useOturum'
import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api'

export type BolumKullanicisi = {
  id: string
  adSoyad: string
  eposta: string
  personelNo: string
  unvan: string | null
  ogretimElemani: boolean
  yardimci: boolean
  bolumBaskani: boolean
  aktif: boolean
  mustChangePassword: boolean
  dersSayisi: number
  yardimciDersSayisi: number
}

export type BolumKullaniciEkleIstegi = {
  adSoyad: string
  eposta: string
  personelNo: string
  unvan: string | null
  ogretimElemani: boolean
  yardimci: boolean
}

export type BolumKullaniciEklendi = { kullanici: BolumKullanicisi; geciciSifre: string }

export type BolumKisisi = { id: string; adSoyad: string; aktif: boolean }

export type BolumDersi = {
  id: string
  kod: string
  ad: string
  yil: string
  donem: Donem
  donemDurumu: AkademikDonemDurumu
  ogretimTuru: OgretimTuru | null
  sinif: number | null
  egitmenler: BolumKisisi[]
  yardimcilar: BolumKisisi[]
}

export type AcikDonem = { id: string; yil: string; donem: Donem; durum: AkademikDonemDurumu }

export type BolumDersleri = { yil: string; yillar: string[]; dersler: BolumDersi[]; acikDonemler: AcikDonem[] }

/** Giriş yapan bölüm başkanının bölümü: API tabanı "/bolumler/{bolumId}". */
export function useBolumTabani(): string {
  const { kullanici } = useOturum()
  return `/bolumler/${kullanici?.bolumId ?? ''}`
}

const anahtar = (taban: string) => ['bolum', taban] as const

export function useBolumOzeti() {
  const taban = useBolumTabani()
  return useQuery({ queryKey: [...anahtar(taban), 'ozet'], queryFn: () => apiGet<{ id: string; ad: string; fakulteAdi: string | null }>(taban) })
}

export function useBolumKullanicilari() {
  const taban = useBolumTabani()
  return useQuery({ queryKey: [...anahtar(taban), 'kullanicilar'], queryFn: () => apiGet<BolumKullanicisi[]>(`${taban}/kullanicilar`) })
}

export function useBolumKullaniciEkle() {
  const taban = useBolumTabani()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (istek: BolumKullaniciEkleIstegi) => apiPost<BolumKullaniciEklendi>(`${taban}/kullanicilar`, istek),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: anahtar(taban) }),
  })
}

export type BolumKullaniciIslemi =
  | { tur: 'roller'; id: string; ogretimElemani: boolean; yardimci: boolean }
  | { tur: 'pasiflestir' | 'aktiflestir'; id: string }

export function useBolumKullaniciIslemi() {
  const taban = useBolumTabani()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: BolumKullaniciIslemi) =>
      i.tur === 'roller'
        ? apiPut<BolumKullanicisi>(`${taban}/kullanicilar/${i.id}/roller`, { ogretimElemani: i.ogretimElemani, yardimci: i.yardimci })
        : apiPost<BolumKullanicisi>(`${taban}/kullanicilar/${i.id}/${i.tur}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: anahtar(taban) }),
  })
}

export function useBolumSifreSifirla() {
  const taban = useBolumTabani()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => apiPost<GeciciSifre>(`${taban}/kullanicilar/${id}/sifre-sifirla`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: anahtar(taban) }),
  })
}

export function useBolumDersleri(yil: string | null) {
  const taban = useBolumTabani()
  return useQuery({
    queryKey: [...anahtar(taban), 'dersler', yil ?? ''],
    queryFn: () => apiGet<BolumDersleri>(`${taban}/dersler${yil ? `?yil=${encodeURIComponent(yil)}` : ''}`),
    placeholderData: (onceki) => onceki,
  })
}

export type BolumDersIslemi =
  | { tur: 'ekle'; istek: DersOlusturIstegi }
  | { tur: 'guncelle'; dersId: string; istek: DersGuncelleIstegi }
  | { tur: 'sil'; dersId: string }
  | { tur: 'egitmen-ekle' | 'egitmen-cikar'; dersId: string; kullaniciId: string }

export function useBolumDersIslemi() {
  const taban = useBolumTabani()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (i: BolumDersIslemi): Promise<unknown> => {
      switch (i.tur) {
        case 'ekle':
          return apiPost<DersOzeti>(`${taban}/dersler`, i.istek)
        case 'guncelle':
          return apiPut<DersOzeti>(`${taban}/dersler/${i.dersId}`, i.istek)
        case 'sil':
          return apiDelete(`${taban}/dersler/${i.dersId}`)
        case 'egitmen-ekle':
          return apiPost(`${taban}/dersler/${i.dersId}/egitmenler`, { kullaniciId: i.kullaniciId })
        case 'egitmen-cikar':
          return apiDelete(`${taban}/dersler/${i.dersId}/egitmenler/${i.kullaniciId}`)
      }
    },
    onSuccess: () => Promise.all([queryClient.invalidateQueries({ queryKey: anahtar(taban) }), queryClient.invalidateQueries({ queryKey: ['dersler'] })]),
  })
}
