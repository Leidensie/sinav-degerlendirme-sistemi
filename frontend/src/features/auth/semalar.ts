import { z } from 'zod'

/** Sunucudaki SifreKurali ile aynı kurallar (asıl kontrol sunucuda). */
export const SIFRE_EN_AZ = 8

export const girisSemasi = z.object({
  eposta: z.email('Geçerli bir e-posta adresi giriniz.'),
  sifre: z.string().min(1, 'Şifre giriniz.'),
})

export const sifremiUnuttumSemasi = z.object({
  eposta: z.email('Geçerli bir e-posta adresi giriniz.'),
})

export const sifreDegistirSemasi = z
  .object({
    mevcutSifre: z.string().min(1, 'Mevcut şifrenizi giriniz.'),
    yeniSifre: z
      .string()
      .min(SIFRE_EN_AZ, `Şifre en az ${SIFRE_EN_AZ} karakter olmalıdır.`)
      .regex(/\p{L}/u, 'Şifre en az bir harf içermelidir.')
      .regex(/\d/, 'Şifre en az bir rakam içermelidir.'),
    yeniSifreTekrar: z.string(),
  })
  .refine((d) => d.yeniSifre === d.yeniSifreTekrar, {
    path: ['yeniSifreTekrar'],
    message: 'Şifreler eşleşmiyor.',
  })
  .refine((d) => d.yeniSifre !== d.mevcutSifre, {
    path: ['yeniSifre'],
    message: 'Yeni şifre mevcut şifreyle aynı olamaz.',
  })

export type GirisFormu = z.infer<typeof girisSemasi>
export type SifremiUnuttumFormu = z.infer<typeof sifremiUnuttumSemasi>
export type SifreDegistirFormu = z.infer<typeof sifreDegistirSemasi>
