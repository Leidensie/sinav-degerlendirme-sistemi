import { forwardRef, useId, type InputHTMLAttributes } from 'react'

type FormAlaniProps = InputHTMLAttributes<HTMLInputElement> & {
  etiket: string
  hata?: string
}

/** Etiketli metin girişi; react-hook-form'un register() çıktısıyla doğrudan kullanılabilir. */
export const FormAlani = forwardRef<HTMLInputElement, FormAlaniProps>(function FormAlani(
  { etiket, hata, id, className = '', ...props },
  ref,
) {
  const otomatikId = useId()
  const alanId = id ?? otomatikId
  const hataId = `${alanId}-hata`
  return (
    <div className={className}>
      <label htmlFor={alanId} className="mb-1 block text-sm font-medium text-gray-700">
        {etiket}
      </label>
      <input
        ref={ref}
        id={alanId}
        aria-invalid={hata ? true : undefined}
        aria-describedby={hata ? hataId : undefined}
        className={`block w-full rounded-md border bg-white px-3 py-2 text-sm shadow-xs outline-none transition-colors placeholder:text-gray-400 focus:ring-2 ${
          hata
            ? 'border-red-400 focus:border-red-500 focus:ring-red-100'
            : 'border-gray-300 focus:border-vurgu-500 focus:ring-vurgu-100'
        }`}
        {...props}
      />
      {hata && (
        <p id={hataId} className="mt-1 text-xs text-red-600">
          {hata}
        </p>
      )}
    </div>
  )
})
