import { useEffect, useState } from 'react'
import { formatMoney } from '../../../domain/money'
import { cashPayment } from '../../../domain/payment'
import CashSection from './CashSection'
import ErrorAlert from './ErrorAlert'
import Modal from './Modal'

/** Cobra una venta pendiente: método de pago y, si es efectivo, lo recibido. El total es el que ya guardó Odoo. */
export default function PayPendingDialog({ show, total, session, onPay, onClose }) {
  const methods = (session?.paymentMethods ?? []).filter((m) => m.isSupported !== false)
  const [methodId, setMethodId] = useState(null)
  const [cashReceived, setCashReceived] = useState('')
  const [state, setState] = useState({ busy: false, error: null })

  useEffect(() => {
    if (!show) return
    setCashReceived('')
    setState({ busy: false, error: null })
    setMethodId(methods.find((m) => m.type === 'cash')?.id ?? methods[0]?.id ?? null)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [show, session])

  const method = methods.find((m) => m.id === methodId)
  const paymentType = method?.type === 'cash' ? 'cash' : 'bank'
  const cash = cashPayment(total, cashReceived)

  const submit = async () => {
    setState({ busy: true, error: null })
    try {
      await onPay({ paymentMethodId: methodId, paymentType, cashReceived: paymentType === 'cash' ? cashReceived : null, total })
    } catch (error) {
      setState({ busy: false, error })
    }
  }

  return (
    <Modal show={show} title="Cobrar venta pendiente" onClose={onClose} closeLabel="Cancelar"
      footer={
        <>
          <button type="button" className="btn btn-outline-secondary" onClick={onClose} disabled={state.busy}>Cancelar</button>
          <button type="button" className="btn btn-success" onClick={submit} disabled={state.busy || !methodId}>
            {state.busy ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-check2-circle me-1" />}
            Cobrar {formatMoney(total)}
          </button>
        </>
      }>
      <ErrorAlert error={state.error} />
      <div className="mb-3">
        <label htmlFor="pp-method" className="form-label small fw-semibold">Método de pago</label>
        <select id="pp-method" className="form-select" value={methodId ?? ''} disabled={state.busy}
          onChange={(e) => setMethodId(Number(e.target.value))}>
          {methods.map((m) => <option key={m.id} value={m.id}>{m.name}</option>)}
        </select>
      </div>
      {paymentType === 'cash' && (
        <CashSection total={total} cashReceived={cashReceived} setCashReceived={setCashReceived} cash={cash}
          hasDiscount={false} disabled={state.busy} />
      )}
    </Modal>
  )
}
