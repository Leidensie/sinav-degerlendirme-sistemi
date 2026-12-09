import type { ReactNode } from 'react'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Logo } from '@/components/ui/Logo'
import type { BilgiAnahtari } from '@/lib/bilgiMetinleri'

/** Giriş ekranı düzeni (GEREKSINIMLER §13): solda logo ve sarı-siyah degrade panel, sağda form. */
export function GirisCercevesi({
  baslik,
  aciklama,
  bilgi,
  children,
}: {
  baslik: string
  aciklama?: string
  bilgi?: BilgiAnahtari
  children: ReactNode
}) {
  return (
    <div className="flex min-h-screen bg-white">
      <aside className="relative hidden w-5/12 flex-col justify-between overflow-hidden bg-linear-to-br from-vurgu-400 via-vurgu-600 to-gray-950 p-10 text-white lg:flex">
        <div className="flex items-center gap-3">
          <Logo boyut="buyuk" />
          <div className="leading-tight">
            <div className="text-lg font-semibold text-gray-900">Selçuk Üniversitesi</div>
            <div className="text-sm text-gray-800">Teknoloji Fakültesi</div>
          </div>
        </div>
        <div>
          <h2 className="text-3xl font-bold">Sınav Değerlendirme Sistemi</h2>
          <p className="mt-3 max-w-sm text-sm text-gray-200">
            Optik okuyucu çıktısından not, harf notu, öğrenme çıktısı analizi ve resmi raporlar.
          </p>
        </div>
        <span />
      </aside>

      <div className="flex flex-1 flex-col">
        <main className="flex flex-1 items-center justify-center px-6 py-12">
          <div className="w-full max-w-sm">
            <div className="mb-8 flex items-center gap-3 lg:hidden">
              <Logo />
              <div className="leading-tight">
                <div className="font-semibold">Sınav Değerlendirme Sistemi</div>
                <div className="text-xs text-gray-500">Selçuk Üniversitesi</div>
              </div>
            </div>
            {bilgi ? (
              <BilgiliBaslik baslik={baslik} aciklama={aciklama} bilgi={bilgi} />
            ) : (
              <>
                <h1 className="text-2xl font-semibold text-gray-900">{baslik}</h1>
                {aciklama && <p className="mt-2 text-sm text-gray-600">{aciklama}</p>}
              </>
            )}
            <div className="mt-6">{children}</div>
          </div>
        </main>
        <footer className="py-4 text-center text-xs text-gray-500">
          © Selçuk Üniversitesi. Tüm hakları saklıdır.
        </footer>
      </div>
    </div>
  )
}

function BilgiliBaslik({ baslik, aciklama, bilgi }: { baslik: string; aciklama?: string; bilgi: BilgiAnahtari }) {
  const b = useBilgiKutusu(bilgi)
  return (
    <>
      <div className="flex items-center gap-3">
        <h1 className="text-2xl font-semibold text-gray-900">{baslik}</h1>
        <BilgiDugmesi bilgi={b} />
      </div>
      {aciklama && <p className="mt-2 text-sm text-gray-600">{aciklama}</p>}
      <div className="mt-3 empty:hidden">
        <BilgiKutusu bilgi={b} />
      </div>
    </>
  )
}
