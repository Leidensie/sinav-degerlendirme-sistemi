import { Link, NavLink, Outlet } from 'react-router'
import { Logo } from '@/components/ui/Logo'
import { useOturum } from '@/features/auth/useOturum'
import { calismaAlanlari } from '@/features/auth/yonlendirme'
import { TurYoneticisi } from '@/features/tur/TurYoneticisi'
import { KullaniciMenusu } from './KullaniciMenusu'

/** Üst çubuk: birden çok rolü olan kullanıcı için çalışma alanları arasında geçiş (birleşik menü, GEREKSINIMLER-v2 §1). */
export function AnaLayout() {
  const { kullanici } = useOturum()
  const alanlar = kullanici ? calismaAlanlari(kullanici) : []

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
          {alanlar.length > 1 && (
            <nav aria-label="Çalışma alanları" data-tur="calisma-alanlari" className="ml-4 hidden gap-1 md:flex">
              {alanlar.map((a) => (
                <NavLink
                  key={a.yol}
                  to={a.yol}
                  className={({ isActive }) =>
                    `rounded-md px-3 py-1.5 text-sm ${isActive ? 'bg-vurgu-100 font-medium text-gray-900' : 'text-gray-600 hover:bg-gray-100'}`
                  }
                >
                  {a.etiket}
                </NavLink>
              ))}
            </nav>
          )}
          <div className="ml-auto flex items-center gap-3">
            <KullaniciMenusu />
          </div>
        </div>
      </header>
      <main className="mx-auto max-w-7xl px-4 py-6 print:max-w-none print:p-0">
        <Outlet />
      </main>
      <TurYoneticisi />
    </div>
  )
}
