import { createBrowserRouter, Navigate } from 'react-router'
import { SifreTalepleriSayfasi } from '@/features/admin/SifreTalepleriSayfasi'
import { BolumlerSayfasi } from '@/features/admin/BolumlerSayfasi'
import { DonemlerSayfasi } from '@/features/admin/DonemlerSayfasi'
import { NotlandirmaSayfasi } from '@/features/admin/NotlandirmaSayfasi'
import { OptikFormSayfasi } from '@/features/admin/OptikFormSayfasi'
import { YonetimLayout } from '@/features/admin/YonetimLayout'
import { BolumDersleriSayfasi } from '@/features/bolum/BolumDersleriSayfasi'
import { BolumKullanicilariSayfasi } from '@/features/bolum/BolumKullanicilariSayfasi'
import { BolumLayout } from '@/features/bolum/BolumLayout'
import { BolumSifreTalepleriSayfasi } from '@/features/bolum/BolumSifreTalepleriSayfasi'
import { IslemKayitlariSayfasi } from '@/features/islem-kayitlari/IslemKayitlariSayfasi'
import { GirisSayfasi } from '@/features/auth/GirisSayfasi'
import { SifreDegistirSayfasi } from '@/features/auth/SifreDegistirSayfasi'
import { SifremiUnuttumSayfasi } from '@/features/auth/SifremiUnuttumSayfasi'
import { DersPanosuSayfasi } from '@/features/dersler/DersPanosuSayfasi'
import { DersSayfasi } from '@/features/dersler/DersSayfasi'
import { SinavGirisiSayfasi } from '@/features/dersler/SinavGirisiSayfasi'
import { DERS_ROLLERI } from '@/features/auth/yonlendirme'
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
            element: <RolGerekli roller={DERS_ROLLERI} />,
            children: [
              { path: '/dersler', element: <DersPanosuSayfasi /> },
              { path: '/islem-kayitlari', element: <IslemKayitlariSayfasi kapsam="Kendi" /> },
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
            path: '/bolum',
            element: <RolGerekli roller={['BolumBaskani']} />,
            children: [
              {
                element: <BolumLayout />,
                children: [
                  { index: true, element: <Navigate to="dersler" replace /> },
                  { path: 'dersler', element: <BolumDersleriSayfasi /> },
                  { path: 'kullanicilar', element: <BolumKullanicilariSayfasi /> },
                  { path: 'sifre-talepleri', element: <BolumSifreTalepleriSayfasi /> },
                  { path: 'islem-kayitlari', element: <IslemKayitlariSayfasi kapsam="Bolum" /> },
                ],
              },
            ],
          },
          {
            path: '/yonetim',
            element: <RolGerekli roller={['Dekanlik']} />,
            children: [
              {
                element: <YonetimLayout />,
                children: [
                  { index: true, element: <Navigate to="bolumler" replace /> },
                  { path: 'bolumler', element: <BolumlerSayfasi /> },
                  { path: 'donemler', element: <DonemlerSayfasi /> },
                  {
                    path: 'sifre-talepleri',
                    element: <SifreTalepleriSayfasi taban="/yonetim" bilgiAnahtari="yonetimSifreTalepleri" kimler="bölüm başkanlarının" />,
                  },
                  { path: 'islem-kayitlari', element: <IslemKayitlariSayfasi kapsam="Fakulte" /> },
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
