import { createSaleQuote } from '../application/usecases/saleQuote'
import { createPendingSales } from '../application/usecases/pendingSales'
import { createAdministration } from '../application/usecases/administration'
import { createAuthentication } from '../application/usecases/authentication'
import { createCheckout } from '../application/usecases/checkoutSale'
import { createFindCustomer } from '../application/usecases/customers'
import { createLoadSaleSetup } from '../application/usecases/loadSaleSetup'
import { createSalesHistory } from '../application/usecases/salesHistory'
import { createListCategories, createRefreshStock, createSearchProducts } from '../application/usecases/searchProducts'
import { createProfile } from '../application/usecases/profile'
import { createProfileGateway } from '../infrastructure/gateways/profileGateway'
import { createAdminGateway } from '../infrastructure/gateways/adminGateway'
import { createAuthGateway } from '../infrastructure/gateways/authGateway'
import { createCustomersGateway } from '../infrastructure/gateways/customersGateway'
import { createPosGateway } from '../infrastructure/gateways/posGateway'
import { createProductsGateway } from '../infrastructure/gateways/productsGateway'
import { createSalesGateway } from '../infrastructure/gateways/salesGateway'
import { createUsersGateway } from '../infrastructure/gateways/usersGateway'
import { createHttpClient } from '../infrastructure/http/httpClient'
import { tokenStorage } from '../infrastructure/storage/tokenStorage'

// Composición: el único lugar que une casos de uso con sus implementaciones concretas.
export const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/$/, '')

const http = createHttpClient({
  baseUrl: API_BASE_URL,
  tokenStorage,
  onUnauthorized: (reason) => {
    tokenStorage.clear()
    window.dispatchEvent(new CustomEvent('posodoo:unauthorized', { detail: reason }))
  },
})

const productsGateway = createProductsGateway(http)
const posGateway = createPosGateway(http)
const salesGateway = createSalesGateway(http)
const authGateway = createAuthGateway(http, tokenStorage)
const customersGateway = createCustomersGateway(http)
const usersGateway = createUsersGateway(http)
const adminGateway = createAdminGateway(http)
const profileGateway = createProfileGateway(http)

export const container = Object.freeze({
  auth: createAuthentication({ authGateway }),
  searchProducts: createSearchProducts({ productsGateway }),
  listCategories: createListCategories({ productsGateway }),
  refreshStock: createRefreshStock({ productsGateway }),
  loadSaleSetup: createLoadSaleSetup({ posGateway }),
  salesHistory: createSalesHistory({ salesGateway, usersGateway, adminGateway }),
  findCustomer: createFindCustomer({ customersGateway }),
  administration: createAdministration({ adminGateway }),
  profile: createProfile({ profileGateway }),
  pendingSales: createPendingSales({ salesGateway }),
  saleQuote: createSaleQuote({ salesGateway }),
  /** Una instancia por pantalla de venta: guarda la clave de la operación pendiente. */
  createCheckout: () => createCheckout({ salesGateway, newKey: () => crypto.randomUUID() }),
})
