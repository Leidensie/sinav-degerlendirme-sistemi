export type Rol = 'Admin' | 'OgretimUyesi'

export type Kullanici = {
  id: string
  adSoyad: string
  eposta: string
  unvan: string | null
  roller: Rol[]
  mustChangePassword: boolean
}

export type GirisYaniti = {
  token: string
  bitisZamani: string
  kullanici: Kullanici
}
