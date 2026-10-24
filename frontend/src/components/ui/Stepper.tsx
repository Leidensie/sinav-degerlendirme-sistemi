type StepperProps = {
  adimlar: string[]
  /** 1 tabanlı. */
  aktif: number
  tamamlanan: number
  /** Tıklanabilecek son adım (tamamlanmamış adımın sonrasına geçilmez). */
  izinli: number
  /** Henüz hazır olmayan adımlar bu numaradan sonra "Yakında" görünür. */
  hazir?: number
  sec: (adim: number) => void
}

/** Sihirbazın üstündeki adım göstergesi (GEREKSINIMLER §7): tamamlanan yeşil, aktif sarı. */
export function Stepper({ adimlar, aktif, tamamlanan, izinli, hazir = adimlar.length, sec }: StepperProps) {
  return (
    <nav aria-label="Sihirbaz adımları">
      <ol className="flex flex-wrap items-center gap-y-3">
        {adimlar.map((ad, i) => {
          const no = i + 1
          const durum = no === aktif ? 'aktif' : no <= tamamlanan ? 'tamam' : 'bekliyor'
          const tiklanir = no <= izinli && no <= hazir && no !== aktif
          const daire = {
            aktif: 'bg-vurgu-500 text-gray-900 ring-4 ring-vurgu-100',
            tamam: 'bg-green-600 text-white',
            bekliyor: 'bg-gray-200 text-gray-500',
          }[durum]
          return (
            <li key={ad} className="flex items-center">
              {i > 0 && <span aria-hidden className={`mx-2 h-0.5 w-6 sm:w-10 ${no <= tamamlanan + 1 ? 'bg-green-500' : 'bg-gray-200'}`} />}
              <button
                type="button"
                disabled={!tiklanir}
                onClick={() => sec(no)}
                aria-current={durum === 'aktif' ? 'step' : undefined}
                className="group flex items-center gap-2 rounded-md px-1 py-1 text-left disabled:cursor-default"
              >
                <span className={`flex h-8 w-8 shrink-0 items-center justify-center rounded-full text-sm font-semibold ${daire}`}>
                  {durum === 'tamam' ? '✓' : no}
                </span>
                <span className={`text-sm ${durum === 'aktif' ? 'font-semibold' : 'text-gray-600'} ${tiklanir ? 'group-hover:underline' : ''}`}>
                  {ad}
                  {no > hazir && <span className="ml-1 rounded bg-gray-100 px-1 text-[10px] text-gray-400">Yakında</span>}
                </span>
              </button>
            </li>
          )
        })}
      </ol>
    </nav>
  )
}
