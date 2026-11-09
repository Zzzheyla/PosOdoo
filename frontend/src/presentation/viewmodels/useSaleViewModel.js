import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Cart } from '../../domain/Cart'
import { useDependencies } from '../../ioc/DependencyContext'

/**
 * ViewModel de la pantalla de venta. Orquesta los casos de uso y expone estado listo para la vista.
 * La lógica de negocio está en Cart (dominio) y checkoutSale (aplicación), no aquí.
 */
export function useSaleViewModel() {
  const { searchProducts, loadSaleSetup, createCheckout } = useDependencies()
  const checkout = useMemo(() => createCheckout(), [createCheckout])

  const [setup, setSetup] = useState({ status: 'loading', session: null, discounts: [], error: null })
  const [catalog, setCatalog] = useState({ status: 'idle', products: [], error: null })
  const [search, setSearch] = useState('')
  const [cart, setCart] = useState(Cart.empty())
  const [paymentMethodId, setPaymentMethodId] = useState(null)
  const [discountCode, setDiscountCode] = useState('NINGUNO')
  const [submit, setSubmit] = useState({ status: 'idle', result: null, error: null })
  const [cartError, setCartError] = useState(null)
  const searchSeq = useRef(0)

  const reloadSetup = useCallback(async () => {
    setSetup((s) => ({ ...s, status: 'loading', error: null }))
    try {
      const { session, discounts } = await loadSaleSetup()
      setSetup({ status: 'ready', session, discounts, error: null })
      setPaymentMethodId((current) => current ?? session.paymentMethods.find((m) => m.type === 'cash')?.id ?? session.paymentMethods[0]?.id ?? null)
    } catch (error) {
      setSetup({ status: 'error', session: null, discounts: [], error })
    }
  }, [loadSaleSetup])

  const runSearch = useCallback(async (text) => {
    const seq = ++searchSeq.current
    setCatalog((c) => ({ ...c, status: 'loading', error: null }))
    try {
      const products = await searchProducts(text)
      if (seq === searchSeq.current) setCatalog({ status: 'ready', products, error: null })
    } catch (error) {
      if (seq === searchSeq.current) setCatalog({ status: 'error', products: [], error })
    }
  }, [searchProducts])

  useEffect(() => {
    reloadSetup()
    runSearch('')
  }, [reloadSetup, runSearch])

  // Búsqueda con una pequeña espera para no llamar a la API en cada tecla.
  useEffect(() => {
    const id = setTimeout(() => runSearch(search), 300)
    return () => clearTimeout(id)
  }, [search, runSearch])

  // Las reglas del carrito viven en Cart (dominio). Si una regla falla, se muestra el mensaje.
  const applyCart = (change) => {
    try {
      setCart(change(cart))
      setCartError(null)
      if (submit.status === 'error') setSubmit({ status: 'idle', result: null, error: null })
    } catch (error) {
      setCartError(error)
    }
  }

  const addProduct = (product) => applyCart((c) => c.add(product, 1))
  const removeProduct = (productId) => applyCart((c) => c.remove(productId))
  const changeQuantity = (productId, quantity) => applyCart((c) => c.setQuantity(productId, quantity))

  const confirmSale = async () => {
    if (submit.status === 'submitting') return // evita doble clic (RN-08)
    setSubmit({ status: 'submitting', result: null, error: null })
    try {
      const result = await checkout.confirm({ cart, paymentMethodId, discountCode })
      setSubmit({ status: 'success', result, error: null })
    } catch (error) {
      setSubmit({ status: 'error', result: null, error })
    }
  }

  const newSale = () => {
    checkout.reset()
    setCart(Cart.empty())
    setDiscountCode('NINGUNO')
    setSubmit({ status: 'idle', result: null, error: null })
    runSearch(search)
  }

  return {
    setup, reloadSetup,
    catalog, search, setSearch, retrySearch: () => runSearch(search),
    cart, cartError, addProduct, removeProduct, changeQuantity,
    paymentMethodId, setPaymentMethodId,
    discountCode, setDiscountCode,
    submit, confirmSale, newSale,
    pendingKey: checkout.pendingKey,
  }
}
