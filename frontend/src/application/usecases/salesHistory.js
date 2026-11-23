/** RF-13, RF-14 @param {{ salesGateway: import('../ports/ports').SalesGateway, usersGateway: object }} deps */
export function createSalesHistory({ salesGateway, usersGateway }) {
  return {
    /** El cajero recibe solo sus ventas (lo impone la API); el administrador puede filtrar por cajero. */
    list: (page = 1, pageSize = 10, cashierId = null) => salesGateway.search(page, pageSize, cashierId),
    detail: (id) => salesGateway.getDetail(id),
    cashiers: () => usersGateway.cashiers(),
  }
}
