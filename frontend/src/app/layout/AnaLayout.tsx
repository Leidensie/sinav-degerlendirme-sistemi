import { Link, Outlet, useLocation } from 'react-router'
import { Logo } from '@/components/ui/Logo'
import { useOturum } from '@/features/auth/useOturum'
import { rolVar } from '@/features/auth/yonlendirme'
import { KullaniciMenusu } from './KullaniciMenusu'

export function AnaLayout() {
  const { kullanici } = useOturum()
  const { pathname } = useLocation()
  const yonetimde = pathname.startsWith('/yonetim')
  // "Admin Yönetimi" düğmesi yalnız Admin + Öğretim Üyesi için (yalnız admin zaten panelde yaşar).
  const yonetimDugmesi =
    kullanici && rolVar(kullanici, 'Admin') && rolVar(kullanici, 'OgretimUyesi') && !yonetimde

  return (
    <div className="min-h-screen">
      <header className="border-b border-gray-200 bg-white print:hidden">
        <div className="mx-auto flex h-16 max-w-7xl items-center gap-3 px-4">
          <Link to="/" className="flex items-center gap-3">
            <Logo />
            <div className="leading-tight">
              <div className="font-semibold">Sınav Değerlendirme Sistemi</div>
              <div className="text-xs text-gray-500">Selçuk Üniversitesi</div>
            </div>
          </Link>
          <div className="ml-auto flex items-center gap-3">
            {yonetimDugmesi && (
              <Link
                to="/yonetim"
                className="rounded-md border border-vurgu-500 px-3 py-1.5 text-sm font-medium text-gray-800 hover:bg-vurgu-50"
              >
                Admin Yönetimi
              </Link>
            )}
            <KullaniciMenusu />
          </div>
        </div>
      </header>
      <main className="mx-auto max-w-7xl px-4 py-6 print:max-w-none print:p-0">
        <Outlet />
      </main>
    </div>
  )
}
