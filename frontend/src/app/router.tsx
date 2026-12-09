import { createBrowserRouter, Navigate } from 'react-router'
import { SifreTalepleriSayfasi } from '@/features/admin/SifreTalepleriSayfasi'
import { KullaniciIslemleriSayfasi } from '@/features/admin/KullaniciIslemleriSayfasi'
import { NotlandirmaSayfasi } from '@/features/admin/NotlandirmaSayfasi'
import { OptikFormSayfasi } from '@/features/admin/OptikFormSayfasi'
import { YonetimLayout } from '@/features/admin/YonetimLayout'
import { GirisSayfasi } from '@/features/auth/GirisSayfasi'
import { SifreDegistirSayfasi } from '@/features/auth/SifreDegistirSayfasi'
import { SifremiUnuttumSayfasi } from '@/features/auth/SifremiUnuttumSayfasi'
import { DersPanosuSayfasi } from '@/features/dersler/DersPanosuSayfasi'
import { DersSayfasi } from '@/features/dersler/DersSayfasi'
import { SinavGirisiSayfasi } from '@/features/dersler/SinavGirisiSayfasi'
import { AnaSayfaYonlendirici, MisafirGerekli, OturumGerekli, RolGerekli } from './korumalar'
import { AnaLayout } from './layout/AnaLayout'

export const router = createBrowserRouter([
  {
    element: <MisafirGerekli />,
    children: [
      { path: '/giris', element: <GirisSayfasi /> },
      { path: '/sifremi-unuttum', element: <SifremiUnuttumSayfasi /> },
    ],
  },
  {
    element: <OturumGerekli />,
    children: [
      { path: '/sifre-degistir', element: <SifreDegistirSayfasi /> },
      {
        element: <AnaLayout />,
        children: [
          { index: true, element: <AnaSayfaYonlendirici /> },
          {
            element: <RolGerekli rol="OgretimUyesi" />,
            children: [
              { path: '/dersler', element: <DersPanosuSayfasi /> },
              { path: '/dersler/:dersId', element: <DersSayfasi /> },
              { path: '/dersler/:dersId/:sinavTuru/yeni', element: <SinavGirisiSayfasi /> },
              // Sihirbaz (5 adım) ayrı parça olarak, ilk açılışta yüklenir.
              {
                path: '/dersler/:dersId/:sinavTuru/sihirbaz',
                lazy: async () => ({ Component: (await import('@/features/sinav-sihirbazi/SihirbazSayfasi')).SihirbazSayfasi }),
              },
              // Dönem değerlendirmesi (Recharts) ayrı parça.
              {
                path: '/dersler/:dersId/donem-degerlendirme',
                lazy: async () => ({ Component: (await import('@/features/donem/DonemDegerlendirmeSayfasi')).DonemDegerlendirmeSayfasi }),
              },
              // Analiz raporu (Recharts) ayrı parça.
              {
                path: '/dersler/:dersId/:sinavTuru/analiz',
                lazy: async () => ({ Component: (await import('@/features/analiz/SinavAnalizSayfasi')).SinavAnalizSayfasi }),
              },
            ],
          },
          {
            path: '/yonetim',
            element: <RolGerekli rol="Admin" />,
            children: [
              {
                element: <YonetimLayout />,
                children: [
                  { index: true, element: <Navigate to="sifre-talepleri" replace /> },
                  { path: 'sifre-talepleri', element: <SifreTalepleriSayfasi /> },
                  { path: 'kullanicilar', element: <KullaniciIslemleriSayfasi /> },
                  { path: 'notlandirma', element: <NotlandirmaSayfasi /> },
                  { path: 'optik-form', element: <OptikFormSayfasi /> },
                ],
              },
            ],
          },
        ],
      },
    ],
  },
  { path: '*', element: <Navigate to="/" replace /> },
])
