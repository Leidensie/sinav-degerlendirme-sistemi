import type { ReactNode } from 'react'

type CardProps = {
  children: ReactNode
  className?: string
  /** İçerik kendi dolgusunu yönetiyorsa (sekmeler, tablolar) true. */
  dolgusuz?: boolean
}

export function Card({ children, className = '', dolgusuz = false }: CardProps) {
  return (
    <div className={`rounded-lg border border-gray-200 bg-white shadow-sm ${dolgusuz ? '' : 'p-6'} ${className}`}>
      {children}
    </div>
  )
}
