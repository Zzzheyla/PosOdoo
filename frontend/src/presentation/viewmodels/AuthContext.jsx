import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { Roles } from '../../application/usecases/authentication'
import { useDependencies } from '../../ioc/DependencyContext'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const { auth } = useDependencies()
  const [user, setUser] = useState(() => auth.currentUser())

  useEffect(() => {
    const onUnauthorized = () => setUser(null)
    window.addEventListener('posodoo:unauthorized', onUnauthorized)
    return () => window.removeEventListener('posodoo:unauthorized', onUnauthorized)
  }, [])

  const login = useCallback(async (login, password) => {
    setUser(await auth.login(login, password))
  }, [auth])

  const logout = useCallback(() => {
    auth.logout()
    setUser(null)
  }, [auth])

  const value = useMemo(
    () => ({ user, isManager: user?.role === Roles.Manager, login, logout }),
    [user, login, logout],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export const useAuth = () => useContext(AuthContext)
