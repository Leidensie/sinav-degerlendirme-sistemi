import { Outlet } from 'react-router'

export function AnaLayout() {
  return (
    <div className="min-h-screen">
      <header className="border-b border-gray-200 bg-white">
        <div className="mx-auto flex h-16 max-w-7xl items-center gap-3 px-4">
          <div className="flex h-9 w-9 items-center justify-center rounded-md bg-vurgu-500 font-bold text-gray-900">
            S
          </div>
          <div className="leading-tight">
            <div className="font-semibold">Sınav Değerlendirme Sistemi</div>
            <div className="text-xs text-gray-500">Selçuk Üniversitesi</div>
          </div>
        </div>
      </header>
      <main className="mx-auto max-w-7xl px-4 py-6">
        <Outlet />
      </main>
    </div>
  )
}
