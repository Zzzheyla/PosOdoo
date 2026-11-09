import { createContext, useContext } from 'react'
import { container } from './container'

const DependencyContext = createContext(container)

export const DependencyProvider = ({ children }) => (
  <DependencyContext.Provider value={container}>{children}</DependencyContext.Provider>
)

export const useDependencies = () => useContext(DependencyContext)
