import { Navigate, Outlet, useLocation } from 'react-router'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import type { Rol } from '@/features/auth/types'
import { useOturum } from '@/features/auth/useOturum'
import { anaSayfaYolu, rollerdenBiriVar } from '@/features/auth/yonlendirme'

type GeriDonusDurumu = { geriDon?: string } | null

/**
 * Giriş yapılmamışsa giriş ekranına; şifre değiştirmesi gerekiyorsa şifre değiştirme ekranına yönlendirir.
 * Oturum kendiliğinden kapandıysa girişten sonra aynı sayfaya dönülür; elle çıkışta dönülmez (aynı sekmede giren
 * başka bir kullanıcı öncekinin sayfasına düşmesin).
 */
export function OturumGerekli() {
  const { kullanici, yukleniyor, elleCikildi } = useOturum()
  const konum = useLocation()

  if (yukleniyor) return <SayfaYukleniyor />
  if (!kullanici) {
    return <Navigate to="/giris" replace state={elleCikildi ? null : { geriDon: konum.pathname + konum.search }} />
  }
  if (kullanici.mustChangePassword && konum.pathname !== '/sifre-degistir') {
    return <Navigate to="/sifre-degistir" replace />
  }
  return <Outlet />
}

/**
 * Rollerden hiçbiri olmayan kullanıcıyı kendi ana sayfasına gönderir. OturumGerekli'nin içinde kullanılır.
 * Yalnız arayüz kolaylığıdır: asıl yetki denetimi sunucudadır.
 */
export function RolGerekli({ roller }: { roller: readonly Rol[] }) {
  const { kullanici } = useOturum()
  if (!kullanici) return null
  if (!rollerdenBiriVar(kullanici, roller)) return <Navigate to={anaSayfaYolu(kullanici)} replace />
  return <Outlet />
}

/** Giriş ekranları: oturum açıksa geldiği sayfaya ya da rolüne göre ana sayfaya yönlendirir. */
export function MisafirGerekli() {
  const { kullanici, yukleniyor } = useOturum()
  const konum = useLocation()

  if (yukleniyor) return <SayfaYukleniyor />
  if (kullanici) {
    const geriDon = (konum.state as GeriDonusDurumu)?.geriDon
    const hedef = kullanici.mustChangePassword ? '/sifre-degistir' : (geriDon ?? anaSayfaYolu(kullanici))
    return <Navigate to={hedef} replace />
  }
  return <Outlet />
}

export function AnaSayfaYonlendirici() {
  const { kullanici } = useOturum()
  return kullanici ? <Navigate to={anaSayfaYolu(kullanici)} replace /> : null
}
