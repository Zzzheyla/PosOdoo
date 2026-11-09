import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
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

  const login = useCallback(async (userName, password) => {
    const result = await auth.login(userName, password)
    setUser(result.userName)
  }, [auth])

  const logout = useCallback(() => {
    auth.logout()
    setUser(null)
  }, [auth])

  const value = useMemo(() => ({ user, login, logout }), [user, login, logout])
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export const useAuth = () => useContext(AuthContext)
