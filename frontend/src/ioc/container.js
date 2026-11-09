import { createAuthentication } from '../application/usecases/authentication'
import { createCheckout } from '../application/usecases/checkoutSale'
import { createLoadSaleSetup } from '../application/usecases/loadSaleSetup'
import { createSalesHistory } from '../application/usecases/salesHistory'
import { createSearchProducts } from '../application/usecases/searchProducts'
import { createAuthGateway } from '../infrastructure/gateways/authGateway'
import { createPosGateway } from '../infrastructure/gateways/posGateway'
import { createProductsGateway } from '../infrastructure/gateways/productsGateway'
import { createSalesGateway } from '../infrastructure/gateways/salesGateway'
import { createHttpClient } from '../infrastructure/http/httpClient'
import { tokenStorage } from '../infrastructure/storage/tokenStorage'

// Composición: el único lugar que une casos de uso con sus implementaciones concretas.
export const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/$/, '')

const http = createHttpClient({
  baseUrl: API_BASE_URL,
  tokenStorage,
  onUnauthorized: () => {
    tokenStorage.clear()
    window.dispatchEvent(new Event('posodoo:unauthorized'))
  },
})

const productsGateway = createProductsGateway(http)
const posGateway = createPosGateway(http)
const salesGateway = createSalesGateway(http)
const authGateway = createAuthGateway(http, tokenStorage)

export const container = Object.freeze({
  auth: createAuthentication({ authGateway }),
  searchProducts: createSearchProducts({ productsGateway }),
  loadSaleSetup: createLoadSaleSetup({ posGateway }),
  salesHistory: createSalesHistory({ salesGateway }),
  /** Una instancia por pantalla de venta: guarda la clave de la operación pendiente. */
  createCheckout: () => createCheckout({ salesGateway, newKey: () => crypto.randomUUID() }),
})
