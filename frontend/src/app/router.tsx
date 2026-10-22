import { createBrowserRouter } from 'react-router'
import { AnaLayout } from './layout/AnaLayout'
import { BaslangicSayfasi } from './BaslangicSayfasi'

export const router = createBrowserRouter([
  {
    element: <AnaLayout />,
    children: [{ index: true, element: <BaslangicSayfasi /> }],
  },
])
