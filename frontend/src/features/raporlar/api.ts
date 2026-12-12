import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiGet, apiPost } from '@/lib/api'
import { useOturum } from '@/features/auth/useOturum'
import { rolVar } from '@/features/auth/yonlendirme'
import { analizYolu, sinavTuruAdi } from '@/features/dersler/etiketler'
import type { SinavFormati, SinavTuru } from '@/features/dersler/types'

export type RaporTuru = 'SinavAnalizi' | 'DonemDegerlendirmesi'
export type RaporDurumu = 'Taslak' | 'Gonderildi' | 'RevizyonIstendi'

export type RaporGecmisi = { tarih: string; kullaniciAdi: string; durum: RaporDurumu; aciklama: string | null }

export type RaporDurumuBilgisi = {
  id: string | null
  tur: RaporTuru
  sinavTuru: SinavTuru | null
  durum: RaporDurumu
  gonderimTarihi: string | null
  revizyonAciklamasi: string | null
  gonderilemezNedeni: string | null
  gecmis: RaporGecmisi[]
}

export type GonderilenRapor = {
  id: string
  dersId: string
  dersKodu: string
  dersAdi: string
  donem: string
  bolumId: string
  tur: RaporTuru
  sinavTuru: SinavTuru | null
  format: SinavFormati | null
  gonderimTarihi: string
  gonderenAdi: string
}

export const raporDurumuAdi: Record<RaporDurumu, string> = {
  Taslak: 'Taslak',
  Gonderildi: 'Gönderildi',
  RevizyonIstendi: 'Revizyon İstendi',
}

const dersAnahtari = (dersId: string) => ['raporlar', 'ders', dersId] as const

export function useDersRaporlari(dersId: string) {
  return useQuery({ queryKey: dersAnahtari(dersId), queryFn: () => apiGet<RaporDurumuBilgisi[]>(`/dersler/${dersId}/raporlar`) })
}

export function useRaporGonder(dersId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (g: { tur: RaporTuru; sinavTuru: SinavTuru | null }) => apiPost<RaporDurumuBilgisi>(`/dersler/${dersId}/raporlar/gonder`, g),
    onSuccess: () => qc.invalidateQueries({ queryKey: dersAnahtari(dersId) }),
  })
}

/** Bölüm başkanı: kendi bölümünün; Dekanlık: tüm fakültenin gönderilmiş raporları. */
export function useGonderilenRaporlar(kapsam: 'bolum' | 'fakulte') {
  const { kullanici } = useOturum()
  const yol = kapsam === 'bolum' ? `/bolumler/${kullanici?.bolumId ?? ''}/raporlar` : '/yonetim/raporlar'
  return useQuery({ queryKey: ['raporlar', kapsam], queryFn: () => apiGet<GonderilenRapor[]>(yol) })
}

export function useRevizyonIste() {
  const { kullanici } = useOturum()
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (g: { raporId: string; aciklama: string }) =>
      apiPost(`/bolumler/${kullanici?.bolumId ?? ''}/raporlar/${g.raporId}/revizyon`, { aciklama: g.aciklama }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['raporlar'] }),
  })
}

/** Raporun ekranı: açık uçlu ve çoktan seçmeli analiz aynı yolda açılır. */
export const raporYolu = (r: { dersId: string; tur: RaporTuru; sinavTuru: SinavTuru | null }) =>
  r.tur === 'DonemDegerlendirmesi' || r.sinavTuru === null ? `/dersler/${r.dersId}/donem-degerlendirme` : analizYolu(r.dersId, r.sinavTuru)

/** "Vize Analizi", "Dönem Değerlendirmesi" */
export const raporAdi = (r: { tur: RaporTuru; sinavTuru: SinavTuru | null }) =>
  r.tur === 'DonemDegerlendirmesi' || r.sinavTuru === null ? 'Dönem Değerlendirmesi' : `${sinavTuruAdi[r.sinavTuru]} Analizi`

/**
 * Rapor ekranlarındaki gezinme: eğitmen/yardımcı derse döner ve sınavı düzenleyebilir; okuyucu (başkan, Dekanlık)
 * rapor listesine döner, düzenleme bağlantıları gizlenir.
 */
export function useRaporGezinme(ders: { id: string; rolum: string }) {
  const { kullanici } = useOturum()
  if (ders.rolum !== 'Okuyucu') return { dersYolu: `/dersler/${ders.id}`, geriEtiketi: 'Derse Geri Dön', duzenlenebilir: true }
  const bolum = kullanici !== null && rolVar(kullanici, 'BolumBaskani')
  return { dersYolu: bolum ? '/bolum/raporlar' : '/yonetim/raporlar', geriEtiketi: 'Raporlara Dön', duzenlenebilir: false }
}
