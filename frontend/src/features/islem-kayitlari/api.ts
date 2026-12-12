import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { apiGet, apiIndir } from '@/lib/api'

export type IslemKapsami = 'Fakulte' | 'Bolum' | 'Kendi'

export const ISLEM_TURLERI = [
  ['Giris', 'Giriş'],
  ['Cikis', 'Çıkış'],
  ['SifreDegistirme', 'Şifre değiştirme'],
  ['SifreTalebi', 'Şifre talebi'],
  ['SifreSifirlama', 'Şifre sıfırlama'],
  ['KullaniciIslemi', 'Kullanıcı işlemi'],
  ['RolAtama', 'Rol atama'],
  ['YardimciAtama', 'Yardımcı atama'],
  ['EgitmenAtama', 'Eğitmen atama'],
  ['BolumIslemi', 'Bölüm işlemi'],
  ['DonemIslemi', 'Dönem işlemi'],
  ['DersIslemi', 'Ders işlemi'],
  ['SinavOlusturma', 'Sınav oluşturma'],
  ['SinavSilme', 'Sınav silme'],
  ['SinavGirisi', 'Sınav girişi'],
  ['CevapAnahtari', 'Cevap anahtarı'],
  ['Eslestirme', 'Eşleştirme'],
  ['NotDegisikligi', 'Not değişikliği'],
  ['EkNot', 'Ek not'],
  ['OgrenmeCiktisi', 'Öğrenme çıktısı'],
  ['AdimTamamlama', 'Adım tamamlama'],
  ['RaporGonderme', 'Rapor gönderme'],
  ['RaporRevizyon', 'Rapor revizyonu'],
  ['AyarDegisikligi', 'Ayar değişikliği'],
  ['YapayZeka', 'Yapay zeka'],
  ['DersAktarimi', 'Ders aktarımı'],
] as const

export type IslemTuru = (typeof ISLEM_TURLERI)[number][0]

export type IslemKaydi = {
  id: string
  tarih: string
  kullaniciId: string | null
  kullaniciAdi: string
  rol: string
  tur: IslemTuru
  turAdi: string
  dersId: string | null
  dersEtiketi: string | null
  sinav: string | null
  aciklama: string
  ayrinti: string | null
}

export type Secenek = { id: string; ad: string }

export type IslemKayitlari = {
  kapsam: IslemKapsami
  kayitlar: IslemKaydi[]
  sinirda: boolean
  kullanicilar: Secenek[]
  dersler: Secenek[]
}

export type IslemSuzgeci = { baslangic: string; bitis: string; kullaniciId: string; tur: IslemTuru | ''; dersId: string }

export const BOS_SUZGEC: IslemSuzgeci = { baslangic: '', bitis: '', kullaniciId: '', tur: '', dersId: '' }

/** Boş alanlar sorguya yazılmaz. */
export function sorguMetni(kapsam: IslemKapsami, s: IslemSuzgeci): string {
  const p = new URLSearchParams({ kapsam })
  for (const [k, v] of Object.entries(s)) if (v) p.set(k, v)
  return p.toString()
}

export function useIslemKayitlari(kapsam: IslemKapsami, suzgec: IslemSuzgeci) {
  const sorgu = sorguMetni(kapsam, suzgec)
  return useQuery({
    queryKey: ['islem-kayitlari', sorgu],
    queryFn: () => apiGet<IslemKayitlari>(`/islem-kayitlari?${sorgu}`),
    placeholderData: keepPreviousData,
  })
}

export const islemKayitlariIndir = (kapsam: IslemKapsami, suzgec: IslemSuzgeci) =>
  apiIndir(`/islem-kayitlari/excel?${sorguMetni(kapsam, suzgec)}`, 'Islem_Kayitlari.xlsx')
