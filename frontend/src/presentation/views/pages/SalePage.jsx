import { useSaleViewModel } from '../../viewmodels/useSaleViewModel'
import CartPanel from '../components/CartPanel'
import CheckoutPanel from '../components/CheckoutPanel'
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
          <ProductCatalog catalog={vm.catalog} search={vm.search} onSearch={vm.setSearch} onAdd={vm.addProduct}
            cart={vm.cart} disabled={locked} onRetry={vm.retrySearch} />
        </div>
        <div className="col-lg-5 d-flex flex-column gap-3">
          <CartPanel cart={vm.cart} cartError={vm.cartError} onQuantity={vm.changeQuantity} onRemove={vm.removeProduct} disabled={locked} />
          <CheckoutPanel vm={vm} />
        </div>
      </div>
    </>
  )
}
