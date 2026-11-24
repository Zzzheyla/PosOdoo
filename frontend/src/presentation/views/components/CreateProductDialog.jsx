import { useEffect, useState } from 'react'
import { Limits } from '../../../validation/textRules'
import { productValidator } from '../../../validation/validators/productValidator'
import { filtered } from '../../inputFilters'
import { useModelValidation } from '../../viewmodels/useModelValidation'
import ErrorAlert from './ErrorAlert'
import FieldError from './FieldError'
import Modal from './Modal'

const empty = { name: '', code: '', barcode: '', price: '', categoryId: '', initialStock: '' }

const formOf = (p) => (p ? { name: p.name, code: p.code ?? '', barcode: p.barcode ?? '', price: String(p.price), categoryId: p.categoryId ? String(p.categoryId) : '', initialStock: '' } : empty)

/**
 * Alta o edición de un producto (con `product` es edición; el stock se ajusta aparte en la lista).
 * Se vende con IVA 15 % y puede nacer con stock. La ventana solo se cierra con sus botones.
 */
export default function CreateProductDialog({ show, product = null, categories, onCreate, onClose }) {
  const editing = !!product
  const [form, setForm] = useState(() => formOf(product))
  const [state, setState] = useState({ busy: false, error: null })
  const validation = useModelValidation(productValidator, form)

  const change = (field) => (value) => {
    validation.touch(field)
    setForm((f) => ({ ...f, [field]: value }))
  }
  // Al abrir otro producto se vuelve a llenar el formulario.
  useEffect(() => { if (show) setForm(formOf(product)) }, [show, product])
  const close = () => {
    setForm(empty)
    setState({ busy: false, error: null })
    validation.reset()
    onClose()
  }
  const submit = async (e) => {
    e?.preventDefault()
    if (!validation.validateAll()) return
    setState({ busy: true, error: null })
    try {
      await onCreate(form)
      close()
    } catch (error) {
      setState({ busy: false, error })
    }
  }
  const invalid = (field) => (validation.errorsFor(field).length ? 'is-invalid' : '')

  return (
    <Modal show={show} title={editing ? 'Editar producto' : 'Nuevo producto'} onClose={close} closeLabel="Cancelar"
      footer={
        <>
          <button type="button" className="btn btn-outline-secondary" onClick={close} disabled={state.busy}>Cancelar</button>
          <button type="button" className="btn btn-primary" onClick={submit} disabled={state.busy}>
            {state.busy ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-box-seam me-1" />}
            {editing ? 'Guardar cambios' : 'Crear producto'}
          </button>
        </>
      }>
      <form onSubmit={submit} noValidate>
        <ErrorAlert error={state.error} />
        <div className="mb-3">
          <label htmlFor="np-name" className="form-label">Nombre</label>
          <input id="np-name" className={`form-control ${invalid('name')}`} value={form.name} maxLength={Limits.productNameMax}
            autoComplete="off" onChange={filtered('letters', Limits.productNameMax, change('name'))} />
          <FieldError messages={validation.errorsFor('name')} />
        </div>
        <div className="row g-3 mb-3">
          <div className="col-sm-5">
            <label htmlFor="np-code" className="form-label">Código</label>
            <input id="np-code" className={`form-control ${invalid('code')}`} value={form.code} maxLength={Limits.productCodeMax}
              autoComplete="off" onChange={filtered('code', Limits.productCodeMax, (v) => change('code')(v.toUpperCase()))} />
            <FieldError messages={validation.errorsFor('code')} />
          </div>
          <div className="col-sm-7">
            <label htmlFor="np-barcode" className="form-label">Código de barras <span className="text-secondary">(opcional)</span></label>
            <input id="np-barcode" inputMode="numeric" className={`form-control ${invalid('barcode')}`} value={form.barcode}
              maxLength={Limits.barcodeMax} autoComplete="off" onChange={filtered('digits', Limits.barcodeMax, change('barcode'))} />
            <FieldError messages={validation.errorsFor('barcode')} />
          </div>
        </div>
        <div className="row g-3 mb-3">
          <div className="col-sm-6">
            <label htmlFor="np-price" className="form-label">Precio sin IVA</label>
            <div className="input-group">
              <span className="input-group-text">$</span>
              <input id="np-price" inputMode="decimal" className={`form-control ${invalid('price')}`} value={form.price} maxLength={9}
                autoComplete="off" onChange={filtered('money', 9, change('price'))} />
            </div>
            <FieldError messages={validation.errorsFor('price')} />
          </div>
          {!editing && <div className="col-sm-6">
            <label htmlFor="np-stock" className="form-label">Stock inicial <span className="text-secondary">(opcional)</span></label>
            <input id="np-stock" inputMode="numeric" className={`form-control ${invalid('initialStock')}`} value={form.initialStock}
              maxLength={6} autoComplete="off" onChange={filtered('digits', 6, change('initialStock'))} />
            <FieldError messages={validation.errorsFor('initialStock')} />
          </div>}
        </div>
        <div>
          <label htmlFor="np-cat" className="form-label">Categoría</label>
          <select id="np-cat" className="form-select" value={form.categoryId} onChange={(e) => change('categoryId')(e.target.value)}>
            <option value="">Sin categoría</option>
            {categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
          <div className="form-text">Se vende con IVA 15 %.</div>
        </div>
      </form>
    </Modal>
  )
}
