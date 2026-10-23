import { useRef, useState, type DragEvent } from 'react'
import { Button } from '@/components/ui/Button'

type Props = {
  kabul: string
  etiket: string
  aciklama: string
  sec: (dosya: File) => void
  yukleniyor?: boolean
  pasif?: boolean
}

/** Tıklayarak ya da sürükleyip bırakarak tek dosya seçimi. */
export function DosyaSecici({ kabul, etiket, aciklama, sec, yukleniyor, pasif }: Props) {
  const girdi = useRef<HTMLInputElement>(null)
  const [uzerinde, setUzerinde] = useState(false)

  const birak = (e: DragEvent) => {
    e.preventDefault()
    setUzerinde(false)
    const dosya = e.dataTransfer.files[0]
    if (dosya && !pasif) sec(dosya)
  }

  return (
    <div
      onDragOver={(e) => {
        e.preventDefault()
        if (!pasif) setUzerinde(true)
      }}
      onDragLeave={() => setUzerinde(false)}
      onDrop={birak}
      className={`flex flex-col items-center gap-2 rounded-lg border-2 border-dashed px-4 py-5 text-center transition-colors ${
        uzerinde ? 'border-vurgu-500 bg-vurgu-50' : 'border-gray-300'
      } ${pasif ? 'opacity-60' : ''}`}
    >
      <Button varyant="ikincil" disabled={pasif} yukleniyor={yukleniyor} onClick={() => girdi.current?.click()}>
        {etiket}
      </Button>
      <p className="text-xs text-gray-500">{aciklama}</p>
      <input
        ref={girdi}
        type="file"
        accept={kabul}
        className="hidden"
        onChange={(e) => {
          const dosya = e.target.files?.[0]
          e.target.value = ''
          if (dosya) sec(dosya)
        }}
      />
    </div>
  )
}
