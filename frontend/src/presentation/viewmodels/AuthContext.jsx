import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { Roles } from '../../application/usecases/authentication'
import { useDependencies } from '../../ioc/DependencyContext'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const { auth } = useDependencies()
  const [user, setUser] = useState(() => auth.currentUser())
  // Motivo por el que la API cerró la sesión (por ejemplo, la cuenta se bloqueó en Odoo).
  const [notice, setNotice] = useState(null)

  useEffect(() => {
    const onUnauthorized = (event) => {
      setUser(null)
      setNotice(event.detail || 'Su sesión terminó. Vuelva a iniciar sesión.')
    }
    window.addEventListener('posodoo:unauthorized', onUnauthorized)
    return () => window.removeEventListener('posodoo:unauthorized', onUnauthorized)
  }, [])

  const login = useCallback(async (login, password) => {
    setUser(await auth.login(login, password))
    setNotice(null)
  }, [auth])

  const logout = useCallback(() => {
    auth.logout()
    setUser(null)
  }, [auth])

  /** Cierra la sesión y deja un aviso en la pantalla de acceso (por ejemplo, tras cambiar el correo o la contraseña). */
  const logoutWithNotice = useCallback((message) => {
    auth.logout()
    setUser(null)
    setNotice(message)
  }, [auth])

  const value = useMemo(
    () => ({ user, isManager: user?.role === Roles.Manager, login, logout, logoutWithNotice, notice }),
    [user, login, logout, logoutWithNotice, notice],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export const useAuth = () => useContext(AuthContext)
