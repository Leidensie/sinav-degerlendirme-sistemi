/** Geçici logo: gerçek üniversite logosu eklenene kadar "S" rozeti. */
export function Logo({ boyut = 'normal' }: { boyut?: 'normal' | 'buyuk' }) {
  const olcu = boyut === 'buyuk' ? 'h-12 w-12 text-xl' : 'h-9 w-9'
  return (
    <div className={`flex shrink-0 items-center justify-center rounded-md bg-gray-900 font-bold text-vurgu-500 ${olcu}`}>
      S
    </div>
  )
}
