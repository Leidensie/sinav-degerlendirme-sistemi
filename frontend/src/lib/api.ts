import { OTURUM_SONA_ERDI_OLAYI, tokenOku } from './oturumDeposu'

export class ApiHatasi extends Error {
  readonly durumKodu: number

  constructor(durumKodu: number, mesaj: string) {
    super(mesaj)
    this.name = 'ApiHatasi'
    this.durumKodu = durumKodu
  }
}

type ProblemDetails = { title?: string; detail?: string }

async function hataMesaji(yanit: Response): Promise<string> {
  try {
    const govde = (await yanit.json()) as ProblemDetails
    if (govde.detail) return govde.detail
    if (govde.title) return govde.title
  } catch {
    // gövde JSON değil
  }
  if (yanit.status === 403) return 'Bu işlem için yetkiniz yok.'
  return `İstek başarısız oldu (${yanit.status})`
}

/** Tüm API çağrıları buradan geçer: token başlığı eklenir, hata yanıtları ApiHatasi'na çevrilir. */
export async function apiIstegi(yol: string, init: RequestInit = {}): Promise<Response> {
  const token = tokenOku()
  const basliklar = new Headers(init.headers)
  if (token) basliklar.set('Authorization', `Bearer ${token}`)

  let yanit: Response
  try {
    yanit = await fetch(`/api${yol}`, { ...init, headers: basliklar })
  } catch {
    throw new ApiHatasi(0, 'Sunucuya ulaşılamıyor. Bağlantınızı kontrol edin.')
  }

  if (!yanit.ok) {
    if (yanit.status === 401 && token) {
      window.dispatchEvent(new Event(OTURUM_SONA_ERDI_OLAYI))
    }
    throw new ApiHatasi(yanit.status, await hataMesaji(yanit))
  }
  return yanit
}

export async function apiGet<T>(yol: string): Promise<T> {
  return (await apiIstegi(yol)).json() as Promise<T>
}

/** JSON gövdeli POST. Yanıt boşsa (204) undefined döner. */
export async function apiPost<T = void>(yol: string, govde?: unknown): Promise<T> {
  const yanit = await apiIstegi(yol, {
    method: 'POST',
    headers: govde === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: govde === undefined ? undefined : JSON.stringify(govde),
  })
  if (yanit.status === 204) return undefined as T
  return yanit.json() as Promise<T>
}
