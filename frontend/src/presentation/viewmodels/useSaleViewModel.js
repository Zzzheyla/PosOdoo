import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Cart } from '../../domain/Cart'
import { IdentificationType, validateIdentification } from '../../domain/identification'
import { cashPayment } from '../../domain/payment'
import { sellableStock, withStock } from '../../domain/stock'
import { ErrorKind, OperationError } from '../../application/OperationError'
import { useDependencies } from '../../ioc/DependencyContext'
import { saleValidator } from '../../validation/validators/saleValidator'
import { useModelValidation } from './useModelValidation'

const emptySearch = { name: '', code: '', barcode: '' }
/** Cada cuántos segundos se consulta el stock de lo que el cajero tiene a la vista (sin spinner ni recargar la lista). */
export const STOCK_REFRESH_MS = 2000

/**
 * ViewModel de la pantalla de venta. Orquesta los casos de uso y expone estado listo para la vista.
 * La lógica de negocio está en Cart (dominio) y checkoutSale (aplicación), no aquí.
 */
export function useSaleViewModel() {
  const { searchProducts, listCategories, refreshStock, loadSaleSetup, createCheckout, findCustomer, pendingSales, saleQuote } = useDependencies()
  const checkout = useMemo(() => createCheckout(), [createCheckout])

  const [setup, setSetup] = useState({ status: 'loading', session: null, discounts: [], error: null })
  const [catalog, setCatalog] = useState({ status: 'idle', products: [], error: null })
  const [search, setSearchFields] = useState(emptySearch)
  const [categoryId, setCategoryId] = useState(null)
  const [categories, setCategories] = useState([])
  const [cart, setCart] = useState(Cart.empty())
  const [paymentMethodId, setPaymentMethodId] = useState(null)
  const [discountCode, setDiscountCode] = useState('NINGUNO')
  const [cashReceived, setCashReceived] = useState('')
  const [customer, setCustomer] = useState(emptyCustomer)
  const [submit, setSubmit] = useState({ status: 'idle', result: null, error: null })
  const [cartError, setCartError] = useState(null)
  // Venta guardada sin cobrar: queda en borrador en Odoo hasta que se cobre o se cancele.
  const [saved, setSaved] = useState({ status: 'idle', result: null, error: null })
  // Texto que el cajero escribe en cada cantidad. Si no es válido (vacío, 0...), se muestra el aviso,
  // el carrito conserva la última cantidad válida y la venta NO se puede guardar hasta corregirlo.
  const [quantityDrafts, setQuantityDrafts] = useState({})
  const [pendingRemoval, setPendingRemoval] = useState(null)
  const [clearOpen, setClearOpen] = useState(false)
  const [clearSearchOpen, setClearSearchOpen] = useState(false)
  const searchSeq = useRef(0)
  const quoteSeq = useRef(0)
  const [quote, setQuote] = useState({ data: null, key: '' })
  const cartRef = useRef(cart)
  cartRef.current = cart
  const lookupSeq = useRef(0)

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

  const runSearch = useCallback(async (fields, category) => {
    const seq = ++searchSeq.current
    setCatalog((c) => ({ ...c, status: 'loading', error: null }))
    try {
      const products = await searchProducts(fields, category)
      if (seq === searchSeq.current) setCatalog({ status: 'ready', products, error: null })
    } catch (error) {
      if (seq === searchSeq.current) setCatalog({ status: 'error', products: [], error })
    }
  }, [searchProducts])

  useEffect(() => {
    reloadSetup()
    listCategories().then(setCategories).catch(() => setCategories([]))
  }, [reloadSetup, listCategories])

  // Búsqueda mientras se escribe (sin botón): espera 300 ms sin teclear para no llamar a la API en cada tecla.
  // Cambiar de categoría filtra al instante.
  useEffect(() => {
    const typing = Object.values(search).some(Boolean)
    const id = setTimeout(() => runSearch(search, categoryId), typing ? 300 : 0)
    return () => clearTimeout(id)
  }, [search, categoryId, runSearch])

  const setSearchField = (field, value) => setSearchFields((s) => ({ ...s, [field]: value }))
  const clearSearch = () => { setSearchFields(emptySearch); setCategoryId(null) }
  // Limpiar la búsqueda pide confirmación (no toca el carrito).
  const requestClearSearch = () => setClearSearchOpen(true)
  const cancelClearSearch = () => setClearSearchOpen(false)
  const confirmClearSearch = () => { clearSearch(); setClearSearchOpen(false) }
  const hasSearch = Object.values(search).some(Boolean) || categoryId !== null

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

  const dropDraft = (productId) =>
    setQuantityDrafts((d) => {
      if (!(productId in d)) return d
      const { [productId]: _removed, ...rest } = d
      return rest
    })

  const addProduct = (product) => {
    dropDraft(product.id)
    applyCart((c) => c.add(product, 1))
  }

  /** Botones + y −: siempre dejan una cantidad entera válida. */
  const changeQuantity = (productId, quantity) => {
    dropDraft(productId)
    applyCart((c) => c.setQuantity(productId, Math.min(Math.max(1, Math.trunc(quantity)), 10000)))
  }

  /** Lo que se escribe en la cantidad: solo dígitos (el filtro ya bloqueó "-", "e", "." y ","). */
  const typeQuantity = (productId, text) => {
    validation.touch(`lines[${cart.lines.findIndex((l) => l.product.id === productId)}].quantity`)
    const value = Number(text)
    if (/^\d+$/.test(text) && value > 0 && value <= 10000) {
      dropDraft(productId)
      applyCart((c) => c.setQuantity(productId, value))
    } else {
      setQuantityDrafts((d) => ({ ...d, [productId]: text }))
    }
  }

  // Eliminar un producto pide confirmación (el cajero pudo equivocarse de producto).
  const requestRemove = (line) => setPendingRemoval(line)
  const cancelRemove = () => setPendingRemoval(null)
  const confirmRemove = () => {
    if (pendingRemoval) {
      dropDraft(pendingRemoval.product.id)
      applyCart((c) => c.remove(pendingRemoval.product.id))
    }
    setPendingRemoval(null)
  }

  // --- Cotización: con un descuento elegido, la API calcula el total exacto (mismas políticas que el cobro).
  // Sin descuento el total del carrito ya es el definitivo y no se consulta nada.
  const quoteKey = `${cart.fingerprint()}#${discountCode}`
  const wantsQuote = !cart.isEmpty && !!discountCode && discountCode !== 'NINGUNO'
  useEffect(() => {
    const seq = ++quoteSeq.current
    if (!wantsQuote) {
      setQuote((q) => (q.data ? { data: null, key: '' } : q))
      return undefined
    }
    const id = setTimeout(async () => {
      try {
        const data = await saleQuote.quote({ cart: cartRef.current, discountCode })
        if (seq === quoteSeq.current) setQuote({ data, key: quoteKey })
      } catch {
        if (seq === quoteSeq.current) setQuote({ data: null, key: '' })
      }
    }, 250)
    return () => clearTimeout(id)
  }, [wantsQuote, quoteKey, discountCode, saleQuote])
  const shownQuote = wantsQuote ? quote.data : null
  const quoteFresh = !!shownQuote && quote.key === quoteKey
  // Total exacto cuando la cotización está al día; si no, el provisional del carrito.
  const totals = quoteFresh ? { subtotal: shownQuote.subtotal, tax: shownQuote.tax, total: shownQuote.total } : cart.totals

  // --- Pago
  const paymentMethod = setup.session?.paymentMethods.find((m) => m.id === paymentMethodId) ?? null
  const paymentType = paymentMethod?.type === 'cash' ? 'cash' : 'bank'
  const cash = cashPayment(totals.total, cashReceived)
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

  // El cliente se verifica solo en cuanto la identificación es válida (sin botón Buscar).
  const lookupCustomer = useCallback(async (type, number) => {
    const seq = ++lookupSeq.current
    setCustomer((c) => ({ ...c, lookup: { status: 'searching', found: null, error: null } }))
    try {
      const found = await findCustomer(type, number)
      if (seq === lookupSeq.current)
        setCustomer((c) => ({ ...c, lookup: { status: found ? 'found' : 'notfound', found, error: null } }))
    } catch (error) {
      if (seq === lookupSeq.current) setCustomer((c) => ({ ...c, lookup: { status: 'error', found: null, error } }))
    }
  }, [findCustomer])

  const numberToLookup = customer.mode === 'identified' && !customerError ? customer.number.trim() : ''
  useEffect(() => {
    if (!numberToLookup) {
      lookupSeq.current++ // descarta una respuesta que llegue tarde
      return
    }
    const id = setTimeout(() => lookupCustomer(customer.type, numberToLookup), 400)
    return () => clearTimeout(id)
  }, [numberToLookup, customer.type, lookupCustomer])

  const searchCustomer = () => numberToLookup && lookupCustomer(customer.type, numberToLookup)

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

  // Modelo que se valida antes de cobrar (mismas reglas que la API; ver src/validation/validators/saleValidator.js).
  const saleModel = useMemo(() => ({
    sessionOpen: !!setup.session,
    lines: cart.lines.map((l) => ({
      productId: l.product.id,
      name: l.product.name,
      quantity: quantityDrafts[l.product.id] ?? String(l.quantity),
      unitPrice: l.product.unitPrice,
      stock: sellableStock(l.product),
    })),
    paymentMethodId,
    paymentType,
    cashReceived,
    total: totals.total,
    hasDiscount: !!hasDiscount && !quoteFresh,
    customer: {
      mode: customer.mode,
      type: customer.type,
      number: customer.number,
      name: customer.name,
      email: customer.email,
      lookupStatus: customer.lookup.status,
    },
  }), [setup.session, cart, quantityDrafts, paymentMethodId, paymentType, cashReceived, hasDiscount, quoteFresh, totals.total, customer])
  const validation = useModelValidation(saleValidator, saleModel)

  const canCharge = validation.isValid && submit.status !== 'submitting'

  // Stock en vivo: si cambia en Odoo, el número se actualiza solo. No cambia la lista, ni las cantidades del carrito,
  // ni muestra spinner; si el stock baja de lo que hay en el carrito, aparece el aviso y la venta no se puede guardar.
  const live = useRef({ products: [], cart, submitting: false, done: false, busy: false })
  live.current.products = catalog.products
  live.current.cart = cart
  live.current.submitting = submit.status === 'submitting'
  live.current.done = submit.status === 'success'
  const touchValidation = validation.touch
  useEffect(() => {
    const tick = async () => {
      const state = live.current
      if (document.hidden || state.busy || state.submitting) return
      const ids = [...state.products.map((p) => p.id), ...state.cart.lines.map((l) => l.product.id)]
      if (ids.length === 0) return
      state.busy = true
      try {
        const byId = new Map((await refreshStock(ids)).map((s) => [s.id, s]))
        setCatalog((c) => {
          const products = c.products.map((p) => withStock(p, byId.get(p.id)))
          return products.every((p, i) => p === c.products[i]) ? c : { ...c, products }
        })
        // Con la venta ya registrada el carrito es solo un comprobante: no se toca ni se avisa de stock.
        const next = live.current.done ? live.current.cart : live.current.cart.withStock(byId)
        if (next !== live.current.cart) {
          setCart((c) => c.withStock(byId))
          next.lines.forEach((l, i) => {
            const stock = sellableStock(l.product)
            if (stock !== null && l.quantity > stock) touchValidation(`lines[${i}].quantity`)
          })
        }
      } catch {
        // Sin conexión o error momentáneo: se conserva lo que hay en pantalla y se reintenta en el siguiente ciclo.
      } finally {
        state.busy = false
      }
    }
    const id = setInterval(tick, STOCK_REFRESH_MS)
    document.addEventListener('visibilitychange', tick)
    window.addEventListener('focus', tick)
    return () => {
      clearInterval(id)
      document.removeEventListener('visibilitychange', tick)
      window.removeEventListener('focus', tick)
    }
  }, [refreshStock, touchValidation])

  const confirmSale = async () => {
    if (submit.status === 'submitting') return // evita doble clic (RN-08)
    if (!validation.validateAll()) return // con errores no se envía nada a la API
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

  const savePending = async () => {
    if (saved.status === 'saving' || submit.status === 'submitting' || cart.isEmpty) return
    if (Object.keys(quantityDrafts).length > 0) {
      setSaved({ status: 'error', result: null, error: new OperationError({ kind: ErrorKind.Validation, message: 'Corrija las cantidades con error antes de guardar la venta.' }) })
      return
    }
    setSaved({ status: 'saving', result: null, error: null })
    try {
      const result = await pendingSales.save({ cart, discountCode, customer: customerPayload() })
      setSaved({ status: 'success', result, error: null })
    } catch (error) {
      setSaved({ status: 'error', result: null, error })
    }
  }

  const resetForm = () => {
    setSaved({ status: 'idle', result: null, error: null })
    checkout.reset()
    setCart(Cart.empty())
    setQuantityDrafts({})
    setCartError(null)
    setDiscountCode('NINGUNO')
    setCashReceived('')
    setCustomer(emptyCustomer)
    setSubmit({ status: 'idle', result: null, error: null })
    validation.reset()
  }

  const newSale = () => {
    resetForm()
    runSearch(search, categoryId)
  }

  // Limpiar la venta en curso también pide confirmación.
  const requestClear = () => setClearOpen(true)
  const cancelClear = () => setClearOpen(false)
  const confirmClear = () => {
    resetForm()
    setClearOpen(false)
  }

  return {
    setup, reloadSetup,
    catalog, search, setSearchField, clearSearch, hasSearch, clearSearchOpen, requestClearSearch, cancelClearSearch, confirmClearSearch, retrySearch: () => runSearch(search, categoryId),
    categories, categoryId, setCategoryId,
    cart, cartError, addProduct, changeQuantity, typeQuantity, quantityDrafts,
    pendingRemoval, requestRemove, cancelRemove, confirmRemove,
    clearOpen, requestClear, cancelClear, confirmClear,
    paymentMethodId, setPaymentMethodId,
    discountCode, setDiscountCode,
    paymentType, cashReceived, cash, hasDiscount,
    setCashReceived: (value) => {
      validation.touch('cashReceived')
      setCashReceived(value)
    },
    customer, setCustomerMode: (mode) => updateCustomer({ mode }), searchCustomer, customerError,
    updateCustomer: (changes) => {
      for (const key of Object.keys(changes)) validation.touch(`customer.${key}`)
      updateCustomer(changes)
    },
    quote: shownQuote, quoteStale: wantsQuote && !quoteFresh, quoteFresh, totals,
    saved, savePending,
    validation,    canCharge,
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
