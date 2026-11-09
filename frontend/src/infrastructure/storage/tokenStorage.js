// Token del operador en sessionStorage: se borra al cerrar la pestaña.
const KEY = 'posodoo.session'

function read() {
  try {
    const raw = sessionStorage.getItem(KEY)
    const session = raw ? JSON.parse(raw) : null
    if (session && new Date(session.expiresAtUtc) <= new Date()) {
      sessionStorage.removeItem(KEY)
      return null
    }
    return session
  } catch {
    return null
  }
}

export const tokenStorage = {
  getToken: () => read()?.accessToken ?? null,
  getUser: () => read()?.userName ?? null,
  save(session) {
    try {
      sessionStorage.setItem(KEY, JSON.stringify(session))
    } catch {
      /* almacenamiento no disponible */
    }
  },
  clear() {
    try {
      sessionStorage.removeItem(KEY)
    } catch {
      /* almacenamiento no disponible */
    }
  },
}
