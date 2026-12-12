import { YanMenuluDuzen } from '@/features/admin/YonetimLayout'
import { useOturum } from '@/features/auth/useOturum'

const menu = [
  { yol: 'dersler', etiket: 'Bölüm Dersleri' },
  { yol: 'kullanicilar', etiket: 'Bölüm Kullanıcıları' },
  { yol: 'sifre-talepleri', etiket: 'Şifre Sıfırlama' },
  { yol: 'raporlar', etiket: 'Raporlar' },
  { yol: 'islem-kayitlari', etiket: 'İşlem Kayıtları' },
]

/** Bölüm başkanı ekranlarının yan menüsü. */
export function BolumLayout() {
  const { kullanici } = useOturum()
  return <YanMenuluDuzen baslik="Bölüm Yönetimi" altBaslik={kullanici?.bolumAdi} menu={menu} />
}
