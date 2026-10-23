import { Button } from '@/components/ui/Button'

type Props = {
  geri?: () => void
  sifirla?: () => void
  ileri?: { etiket?: string; tikla: () => void; pasif?: boolean; pasifNedeni?: string; yukleniyor?: boolean }
}

/** Her adımın altındaki Geri / Sıfırla / İleri satırı. */
export function SihirbazAltligi({ geri, sifirla, ileri }: Props) {
  return (
    <div className="flex flex-wrap items-center gap-2 border-t border-gray-200 pt-4">
      {geri && (
        <Button varyant="ikincil" onClick={geri}>
          ← Geri
        </Button>
      )}
      {sifirla && (
        <Button varyant="hayalet" className="text-red-600" onClick={sifirla}>
          Sıfırla
        </Button>
      )}
      {ileri && (
        <div className="ml-auto flex items-center gap-3">
          {ileri.pasif && ileri.pasifNedeni && <span className="text-xs text-gray-500">{ileri.pasifNedeni}</span>}
          <Button disabled={ileri.pasif} yukleniyor={ileri.yukleniyor} onClick={ileri.tikla}>
            {ileri.etiket ?? 'İleri'} →
          </Button>
        </div>
      )}
    </div>
  )
}
