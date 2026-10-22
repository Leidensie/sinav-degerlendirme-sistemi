import { Link, NavLink, Outlet } from 'react-router'
import { useOturum } from '@/features/auth/useOturum'
import { rolVar } from '@/features/auth/yonlendirme'

const menu = [
  { yol: 'sifre-talepleri', etiket: 'Şifre Sıfırlama' },
  { yol: 'kullanicilar', etiket: 'Kullanıcı İşlemleri' },
  { yol: 'notlandirma', etiket: 'Notlandırma Yönetmeliği' },
  { yol: 'optik-form', etiket: 'Optik Form Ayarları' },
]

export function YonetimLayout() {
  const { kullanici } = useOturum()
  const ogretimUyesi = kullanici !== null && rolVar(kullanici, 'OgretimUyesi')

  return (
    <div className="flex flex-col gap-6 md:flex-row">
      <nav className="shrink-0 md:w-60">
        <div className="rounded-lg border border-gray-200 bg-white p-2 shadow-sm">
          <div className="px-3 pt-2 pb-3 text-xs font-semibold tracking-wide text-gray-500 uppercase">Yönetim Paneli</div>
          <ul className="space-y-1">
            {menu.map((m) => (
              <li key={m.yol}>
                <NavLink
                  to={m.yol}
                  className={({ isActive }) =>
                    `block rounded-md px-3 py-2 text-sm ${
                      isActive ? 'bg-vurgu-100 font-medium text-gray-900' : 'text-gray-700 hover:bg-gray-50'
                    }`
                  }
                >
                  {m.etiket}
                </NavLink>
              </li>
            ))}
          </ul>
          {ogretimUyesi && (
            <Link to="/dersler" className="mt-2 block border-t border-gray-100 px-3 pt-3 pb-1 text-sm text-gray-600 hover:underline">
              ← Geri Dön
            </Link>
          )}
        </div>
      </nav>
      <section className="min-w-0 flex-1">
        <Outlet />
      </section>
    </div>
  )
}
