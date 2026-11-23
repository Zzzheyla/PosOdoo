import { useEffect, useRef, useState } from 'react'
import { PdfMessages as M } from '../../../resources/messages'
import { useDependencies } from '../../../ioc/DependencyContext'
import ErrorAlert from './ErrorAlert'
import Modal from './Modal'

/**
 * Vista previa del PDF de una venta (generado por la API con los datos de Odoo), con Descargar e Imprimir.
 * Como todos los modales del POS, solo se cierra con sus botones.
 */
export default function SalePdfDialog({ sale, onClose }) {
  const { salesHistory } = useDependencies()
  const [pdf, setPdf] = useState({ status: 'idle', url: null, fileName: null, error: null })
  const frameRef = useRef(null)

  useEffect(() => {
    if (!sale) {
      setPdf({ status: 'idle', url: null, fileName: null, error: null })
      return undefined
    }
    let url = null
    let active = true
    setPdf({ status: 'loading', url: null, fileName: null, error: null })
    salesHistory
      .pdf(sale.id)
      .then(({ blob, fileName }) => {
        url = URL.createObjectURL(blob)
        if (active) setPdf({ status: 'ready', url, fileName, error: null })
      })
      .catch((error) => active && setPdf({ status: 'error', url: null, fileName: null, error }))
    return () => {
      active = false
      if (url) URL.revokeObjectURL(url)
    }
  }, [sale, salesHistory])

  const ready = pdf.status === 'ready' && !!sale
  const title = sale ? M.Title(sale.name) : ''
  const print = () => frameRef.current?.contentWindow?.print()

  return (
    <Modal show={!!sale} size="modal-xl" title={title} onClose={onClose} closeLabel={M.Close}
      footer={
        <>
          <a className={`btn btn-outline-primary ${ready ? '' : 'disabled'}`} href={pdf.url ?? undefined}
            download={pdf.fileName ?? undefined} aria-disabled={!ready}>
            <i className="bi bi-download me-1" />{M.Download}
          </a>
          <button type="button" className="btn btn-outline-primary" disabled={!ready} onClick={print}>
            <i className="bi bi-printer me-1" />{M.Print}
          </button>
          <button type="button" className="btn btn-secondary" onClick={onClose}>{M.Close}</button>
        </>
      }>
      {pdf.status === 'loading' && (
        <div className="text-center text-secondary py-5"><span className="spinner-border spinner-border-sm me-2" />{M.Loading}</div>
      )}
      <ErrorAlert error={pdf.error} />
      {ready && <iframe ref={frameRef} src={pdf.url} title={title} className="w-100 border rounded pdf-frame" />}
    </Modal>
  )
}
