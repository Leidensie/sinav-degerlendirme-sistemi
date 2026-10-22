type SpinnerProps = { boyut?: 'kucuk' | 'normal'; className?: string }

export function Spinner({ boyut = 'normal', className = '' }: SpinnerProps) {
  const olcu = boyut === 'kucuk' ? 'h-4 w-4 border-2' : 'h-8 w-8 border-[3px]'
  return (
    <span
      role="status"
      aria-label="Yükleniyor"
      className={`inline-block animate-spin rounded-full border-current border-r-transparent ${olcu} ${className}`}
    />
  )
}

export function SayfaYukleniyor({ metin = 'Yükleniyor...' }: { metin?: string }) {
  return (
    <div className="flex min-h-[40vh] flex-col items-center justify-center gap-3 text-gray-500">
      <Spinner className="text-vurgu-500" />
      <span className="text-sm">{metin}</span>
    </div>
  )
}
