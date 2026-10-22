export class ApiHatasi extends Error {
  readonly durumKodu: number

  constructor(durumKodu: number, mesaj: string) {
    super(mesaj)
    this.name = 'ApiHatasi'
    this.durumKodu = durumKodu
  }
}

/** Tüm API çağrıları buradan geçer; kimlik doğrulama başlığı Aşama 1'de eklenecek. */
export async function apiIstegi(yol: string, init?: RequestInit): Promise<Response> {
  const yanit = await fetch(`/api${yol}`, init)
  if (!yanit.ok) {
    throw new ApiHatasi(yanit.status, `İstek başarısız oldu (${yanit.status})`)
  }
  return yanit
}
