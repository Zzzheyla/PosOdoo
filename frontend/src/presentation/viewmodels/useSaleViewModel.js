import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Cart } from '../../domain/Cart'
import { IdentificationType, validateIdentification } from '../../domain/identification'
import { cashPayment } from '../../domain/payment'
import { useDependencies } from '../../ioc/DependencyContext'

/**
 * ViewModel de la pantalla de venta. Orquesta los casos de uso y expone estado listo para la vista.
 * La lógica de negocio está en Cart (dominio) y checkoutSale (aplicación), no aquí.
 */
export function useSaleViewModel() {
  const { searchProducts, loadSaleSetup, createCheckout, findCustomer } = useDependencies()
  const checkout = useMemo(() => createCheckout(), [createCheckout])

  const [setup, setSetup] = useState({ status: 'loading', session: null, discounts: [], error: null })
  const [catalog, setCatalog] = useState({ status: 'idle', products: [], error: null })
  const [search, setSearch] = useState('')
  const [cart, setCart] = useState(Cart.empty())
  const [paymentMethodId, setPaymentMethodId] = useState(null)
  const [discountCode, setDiscountCode] = useState('NINGUNO')
  const [cashReceived, setCashReceived] = useState('')
  const [customer, setCustomer] = useState(emptyCustomer)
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

  // --- Pago
  const paymentMethod = setup.session?.paymentMethods.find((m) => m.id === paymentMethodId) ?? null
  const paymentType = paymentMethod?.type === 'cash' ? 'cash' : 'bank'
  const cash = cashPayment(cart.totals.total, cashReceived)
  const hasDiscount = discountCode && discountCode !== 'NINGUNO'

  // --- Cliente: Consumidor Final o identificado con cédula, RUC o pasaporte
  const customerError =
    customer.mode === 'identified' && customer.number.trim()
      ? validateIdentification(customer.type, customer.number)
      : null

  const updateCustomer = (changes) =>
    setCustomer((c) => {
      const next = { ...c, ...changes }
      if ('number' in changes || 'type' in changes) next.lookup = { status: 'idle', found: null, error: null }
      return next
    })

  const searchCustomer = async () => {
    if (customerError || !customer.number.trim()) return
    setCustomer((c) => ({ ...c, lookup: { status: 'searching', found: null, error: null } }))
    try {
      const found = await findCustomer(customer.type, customer.number)
      setCustomer((c) => ({ ...c, lookup: { status: found ? 'found' : 'notfound', found, error: null } }))
    } catch (error) {
      setCustomer((c) => ({ ...c, lookup: { status: 'error', found: null, error } }))
    }
  }

  const customerPayload = () => {
    if (customer.mode !== 'identified') return null
    const found = customer.lookup.found
    return {
      identificationType: customer.type,
      identification: customer.number.trim().toUpperCase(),
      name: found?.name ?? customer.name.trim(),
      email: found ? undefined : customer.email.trim() || undefined,
    }
  }

  const customerReady =
    customer.mode === 'final' ||
    (!customerError && customer.number.trim() !== '' &&
      (customer.lookup.status === 'found' || (customer.lookup.status === 'notfound' && customer.name.trim().length >= 3)))

  const cashReady = paymentType !== 'cash' || cashReceived === '' || hasDiscount || cash.isEnough

  const canCharge =
    !cart.isEmpty && !!setup.session && !!paymentMethodId && customerReady && cashReady && submit.status !== 'submitting'

  const confirmSale = async () => {
    if (submit.status === 'submitting') return // evita doble clic (RN-08)
    setSubmit({ status: 'submitting', result: null, error: null })
    try {
      const result = await checkout.confirm({
        cart,
        paymentMethodId,
        paymentType,
        cashReceived: paymentType === 'cash' ? cashReceived : null,
        discountCode,
        customer: customerPayload(),
      })
      setSubmit({ status: 'success', result, error: null })
    } catch (error) {
      setSubmit({ status: 'error', result: null, error })
    }
  }

  const newSale = () => {
    checkout.reset()
    setCart(Cart.empty())
    setDiscountCode('NINGUNO')
    setCashReceived('')
    setCustomer(emptyCustomer)
    setSubmit({ status: 'idle', result: null, error: null })
    runSearch(search)
  }

  return {
    setup, reloadSetup,
    catalog, search, setSearch, retrySearch: () => runSearch(search),
    cart, cartError, addProduct, removeProduct, changeQuantity,
    paymentMethodId, setPaymentMethodId,
    discountCode, setDiscountCode,
    paymentType, cashReceived, setCashReceived, cash, hasDiscount,
    customer, setCustomerMode: (mode) => updateCustomer({ mode }), updateCustomer, searchCustomer, customerError,
    canCharge,
    submit, confirmSale, newSale,
    pendingKey: checkout.pendingKey,
  }
}

const emptyCustomer = {
  mode: 'final', // 'final' = Consumidor Final, 'identified' = con cédula, RUC o pasaporte
  type: IdentificationType.Cedula,
  number: '',
  name: '',
  email: '',
  lookup: { status: 'idle', found: null, error: null },
}
