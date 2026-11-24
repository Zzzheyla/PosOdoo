import { ConfirmMessages as M } from '../../../resources/messages'
import { useSaleViewModel } from '../../viewmodels/useSaleViewModel'
import CartPanel from '../components/CartPanel'
import CheckoutPanel from '../components/CheckoutPanel'
import ConfirmDialog from '../components/ConfirmDialog'
import ProductCatalog from '../components/ProductCatalog'
import SessionBanner from '../components/SessionBanner'

export default function SalePage() {
  const vm = useSaleViewModel()
  const locked = vm.submit.status === 'submitting' || vm.submit.status === 'success'

  return (
    <>
      <SessionBanner setup={vm.setup} onRetry={vm.reloadSetup} />
      <div className="row g-3">
        <div className="col-lg-7">
          <ProductCatalog catalog={vm.catalog} search={vm.search} onSearchField={vm.setSearchField} hasSearch={vm.hasSearch} onClearSearch={vm.requestClearSearch} onAdd={vm.addProduct}
            cart={vm.cart} disabled={locked} onRetry={vm.retrySearch}
            categories={vm.categories} categoryId={vm.categoryId} onCategory={vm.setCategoryId} />
        </div>
        <div className="col-lg-5 d-flex flex-column gap-3">
          <CartPanel vm={vm} disabled={locked} />
          <CheckoutPanel vm={vm} />
        </div>
      </div>

      <ConfirmDialog show={!!vm.pendingRemoval} title={M.RemoveTitle}
        message={vm.pendingRemoval ? M.RemoveMessage(vm.pendingRemoval.product.name) : ''}
        confirmText={M.RemoveButton} onConfirm={vm.confirmRemove} onCancel={vm.cancelRemove} />
      <ConfirmDialog show={vm.clearSearchOpen} title={M.ClearSearchTitle} message={M.ClearSearchMessage}
        confirmText={M.ClearButton} onConfirm={vm.confirmClearSearch} onCancel={vm.cancelClearSearch} />
      <ConfirmDialog show={vm.clearOpen} title={M.ClearTitle} message={M.ClearMessage}
        confirmText={M.ClearButton} onConfirm={vm.confirmClear} onCancel={vm.cancelClear} />
    </>
  )
}
