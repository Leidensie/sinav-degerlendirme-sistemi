const ANAHTAR = 'sds.token'

/** JWT'yi tarayıcıda saklar. Depolama erişilemezse (gizli pencere vb.) oturum yalnızca bellekte yaşar. */
let bellektekiToken: string | null = null

export function tokenOku(): string | null {
  try {
    return localStorage.getItem(ANAHTAR) ?? bellektekiToken
  } catch {
    return bellektekiToken
  }
}

export function tokenYaz(token: string) {
  bellektekiToken = token
  try {
    localStorage.setItem(ANAHTAR, token)
  } catch {
    // depolama yoksa bellekteki kopya kullanılır
  }
}

export function tokenSil() {
  bellektekiToken = null
  try {
    localStorage.removeItem(ANAHTAR)
  } catch {
    // yok say
  }
}

/** Token sunucu tarafından reddedildiğinde (401) yayınlanır; oturum sağlayıcısı dinler ve çıkış yapar. */
export const OTURUM_SONA_ERDI_OLAYI = 'sds:oturum-sona-erdi'
