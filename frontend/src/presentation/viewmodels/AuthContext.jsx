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

  const value = useMemo(
    () => ({ user, isManager: user?.role === Roles.Manager, login, logout, notice }),
    [user, login, logout, notice],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export const useAuth = () => useContext(AuthContext)
