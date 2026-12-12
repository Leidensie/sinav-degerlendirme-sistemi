import { NavLink, Outlet } from 'react-router'

const menu = [
  { yol: 'bolumler', etiket: 'Bölümler' },
  { yol: 'donemler', etiket: 'Akademik Dönemler' },
  { yol: 'sifre-talepleri', etiket: 'Şifre Sıfırlama' },
  { yol: 'raporlar', etiket: 'Raporlar' },
  { yol: 'islem-kayitlari', etiket: 'İşlem Kayıtları' },
  { yol: 'notlandirma', etiket: 'Notlandırma Yönetmeliği' },
  { yol: 'optik-form', etiket: 'Optik Form Ayarları' },
]

/** Dekanlık ekranlarının yan menüsü (çalışma alanları arasında geçiş üst çubuktadır). */
export function YonetimLayout() {
  return <YanMenuluDuzen baslik="Dekanlık" menu={menu} />
}

export function YanMenuluDuzen({ baslik, altBaslik, menu }: { baslik: string; altBaslik?: string | null; menu: { yol: string; etiket: string }[] }) {
  return (
    <div className="flex flex-col gap-6 md:flex-row">
      <nav className="shrink-0 md:w-60">
        <div className="rounded-lg border border-gray-200 bg-white p-2 shadow-sm">
          <div className="px-3 pt-2 pb-3">
            <div className="text-xs font-semibold tracking-wide text-gray-500 uppercase">{baslik}</div>
            {altBaslik && <div className="mt-0.5 text-sm text-gray-700">{altBaslik}</div>}
          </div>
          <ul className="space-y-1">
            {menu.map((m) => (
              <li key={m.yol} data-tur={`yan-menu-${m.yol}`}>
                <NavLink
                  to={m.yol}
                  className={({ isActive }) =>
                    `block rounded-md px-3 py-2 text-sm ${isActive ? 'bg-vurgu-100 font-medium text-gray-900' : 'text-gray-700 hover:bg-gray-50'}`
                  }
                >
                  {m.etiket}
                </NavLink>
              </li>
            ))}
          </ul>
        </div>
      </nav>
      <section className="min-w-0 flex-1">
        <Outlet />
      </section>
    </div>
  )
}
