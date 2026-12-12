/** Sunucudaki rol adları (GEREKSINIMLER-v2 §1). Bir kullanıcı birden fazla rol taşıyabilir. */
export type Rol = 'Dekanlik' | 'OgretimElemani' | 'BolumBaskani' | 'Yardimci'

export type Kullanici = {
  id: string
  adSoyad: string
  eposta: string
  unvan: string | null
  roller: Rol[]
  mustChangePassword: boolean
  /** Dekanlık hesaplarında boş. */
  bolumId?: string | null
  bolumAdi?: string | null
}

export type GirisYaniti = {
  token: string
  bitisZamani: string
  kullanici: Kullanici
}
