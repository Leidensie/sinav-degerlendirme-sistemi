import type { ButtonHTMLAttributes } from 'react'
import { Spinner } from './Spinner'

type Varyant = 'birincil' | 'ikincil' | 'tehlike' | 'basari' | 'hayalet'

const varyantSiniflari: Record<Varyant, string> = {
  birincil: 'bg-vurgu-500 text-gray-900 hover:bg-vurgu-600 focus-visible:outline-vurgu-600',
  ikincil: 'border border-gray-300 bg-white text-gray-700 hover:bg-gray-50 focus-visible:outline-gray-400',
  tehlike: 'bg-red-600 text-white hover:bg-red-700 focus-visible:outline-red-700',
  basari: 'bg-green-600 text-white hover:bg-green-700 focus-visible:outline-green-700',
  hayalet: 'text-gray-600 hover:bg-gray-100 focus-visible:outline-gray-400',
}

type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  varyant?: Varyant
  boyut?: 'kucuk' | 'normal'
  yukleniyor?: boolean
}

export function Button({
  varyant = 'birincil',
  boyut = 'normal',
  yukleniyor = false,
  disabled,
  className = '',
  children,
  type = 'button',
  ...props
}: ButtonProps) {
  const boyutSinifi = boyut === 'kucuk' ? 'px-2.5 py-1 text-xs' : 'px-4 py-2 text-sm'
  return (
    <button
      type={type}
      disabled={disabled || yukleniyor}
      className={`inline-flex items-center justify-center gap-2 rounded-md font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 disabled:cursor-not-allowed disabled:opacity-60 ${boyutSinifi} ${varyantSiniflari[varyant]} ${className}`}
      {...props}
    >
      {yukleniyor && <Spinner boyut="kucuk" />}
      {children}
    </button>
  )
}
