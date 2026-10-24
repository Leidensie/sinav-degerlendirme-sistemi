import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { SinavTuru } from '@/features/dersler/types'
import { sinavAnahtari, sinavDegisti, sinavYolu } from '@/features/sinav-sihirbazi/api'
import { apiDelete, apiGet, apiPost, apiPut, apiYukle } from '@/lib/api'
import { anahtarIstegi } from './anahtarFormu'
import type { AnahtarFormu, CevapAnahtari, Dosyalar, Eslestirme, EslesmeKaynagi, OptikSatiri } from './types'

type SinavRef = { dersId: string; tur: SinavTuru }

function useSinavSorgusu<T>({ dersId, tur }: SinavRef, ad: string, yol: string) {
  return useQuery({
    queryKey: [...sinavAnahtari(dersId, tur), ad],
    queryFn: () => apiGet<T>(`${sinavYolu(dersId, tur)}/${yol}`),
  })
}

/** Yanıt adımın yeni durumudur: sorgu verisine yazılır, diğer adımlar tazelenir. */
function useSinavIslemi<G, T extends { sinav: Dosyalar['sinav'] }>({ dersId, tur }: SinavRef, ad: string, islem: (yol: string, g: G) => Promise<T>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (g: G) => islem(sinavYolu(dersId, tur), g),
    onSuccess: (veri) => {
      queryClient.setQueryData([...sinavAnahtari(dersId, tur), ad], veri)
      sinavDegisti(queryClient, dersId, tur, veri.sinav)
    },
  })
}

// ---- Adım 1 ----

export const useDosyalar = (s: SinavRef) => useSinavSorgusu<Dosyalar>(s, 'dosyalar', 'dosyalar')

export const useOptikYukle = (s: SinavRef) =>
  useSinavIslemi<File, Dosyalar>(s, 'dosyalar', (yol, dosya) => apiYukle(`${yol}/dosyalar/optik`, dosya))

export const useSinifListesiYukle = (s: SinavRef) =>
  useSinavIslemi<File, Dosyalar>(s, 'dosyalar', (yol, dosya) => apiYukle(`${yol}/dosyalar/sinif-listesi`, dosya))

export const useOptikSil = (s: SinavRef) =>
  useSinavIslemi<void, Dosyalar>(s, 'dosyalar', (yol) => apiDelete<Dosyalar>(`${yol}/dosyalar/optik`))

export const useSinifListesiSil = (s: SinavRef) =>
  useSinavIslemi<number, Dosyalar>(s, 'dosyalar', (yol, sira) => apiDelete<Dosyalar>(`${yol}/dosyalar/sinif-listesi/${sira}`))

export const useDosyalariSifirla = (s: SinavRef) =>
  useSinavIslemi<void, Dosyalar>(s, 'dosyalar', (yol) => apiPost<Dosyalar>(`${yol}/dosyalar/sifirla`))

// ---- Adım 2 ----

export const useCevapAnahtari = (s: SinavRef) => useSinavSorgusu<CevapAnahtari>(s, 'cevap-anahtari', 'cevap-anahtari')

export const useOptikSatirlari = (s: SinavRef) => useSinavSorgusu<OptikSatiri[]>(s, 'optik-satirlari', 'optik-satirlari')

/** Taslak kaydı: yanıt yalnızca uyarı ve hata listeleri için kullanılır, düzenlenen form yerel kalır. */
export function useAnahtarKaydet({ dersId, tur }: SinavRef) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (form: AnahtarFormu) => apiPut<CevapAnahtari>(`${sinavYolu(dersId, tur)}/cevap-anahtari`, anahtarIstegi(form)),
    onSuccess: (veri) => {
      queryClient.setQueryData([...sinavAnahtari(dersId, tur), 'cevap-anahtari'], veri)
      queryClient.setQueryData([...sinavAnahtari(dersId, tur), 'ozet'], veri.sinav)
      void queryClient.invalidateQueries({ queryKey: [...sinavAnahtari(dersId, tur), 'eslestirme'] })
      void queryClient.invalidateQueries({ queryKey: ['dersler', 'detay', dersId] })
    },
  })
}

export const useAnahtarTamamla = (s: SinavRef) =>
  useSinavIslemi<void, CevapAnahtari>(s, 'cevap-anahtari', (yol) => apiPost<CevapAnahtari>(`${yol}/cevap-anahtari/tamamla`))

export const useAnahtarSifirla = (s: SinavRef) =>
  useSinavIslemi<void, CevapAnahtari>(s, 'cevap-anahtari', (yol) => apiPost<CevapAnahtari>(`${yol}/cevap-anahtari/sifirla`))

// ---- Adım 3 ----

export const useEslestirme = (s: SinavRef) => useSinavSorgusu<Eslestirme>(s, 'eslestirme', 'eslestirme')

export type EslestirmeIslemi =
  | { tur: 'eslestir'; kaynak: Exclude<EslesmeKaynagi, 'Otomatik'>; ciftler: { optikId: string; listeId: string }[] }
  | { tur: 'coz'; optikId: string }
  | { tur: 'goz-ardi'; optikIdleri: string[]; listeIdleri: string[]; gozArdi: boolean }
  | { tur: 'kitapcik'; optikId: string; kitapcik: string | null }
  | { tur: 'sifirla' }
  | { tur: 'tamamla' }

export const useEslestirmeIslemi = (s: SinavRef) =>
  useSinavIslemi<EslestirmeIslemi, Eslestirme>(s, 'eslestirme', (yol, { tur, ...govde }) =>
    apiPost<Eslestirme>(`${yol}/eslestirme/${tur}`, govde),
  )
