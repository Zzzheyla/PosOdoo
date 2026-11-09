/** RF-13, RF-14 @param {{ salesGateway: import('../ports/ports').SalesGateway }} deps */
export function createSalesHistory({ salesGateway }) {
  return {
    list: (page = 1, pageSize = 10) => salesGateway.search(page, pageSize),
    detail: (id) => salesGateway.getDetail(id),
  }
}
