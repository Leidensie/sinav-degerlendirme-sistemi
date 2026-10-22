import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from 'react-router'
import { ToastProvider } from '@/components/ui/toast/ToastProvider'
import { OturumProvider } from '@/features/auth/OturumProvider'
import { ApiHatasi } from '@/lib/api'
import { router } from './router'

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      // 4xx yanıtları tekrar denemenin anlamı yok.
      retry: (deneme, hata) => !(hata instanceof ApiHatasi && hata.durumKodu >= 400 && hata.durumKodu < 500) && deneme < 1,
      refetchOnWindowFocus: false,
    },
  },
})

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <ToastProvider>
        <OturumProvider>
          <RouterProvider router={router} />
        </OturumProvider>
      </ToastProvider>
    </QueryClientProvider>
  )
}
