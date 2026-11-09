/**
 * Puertos de salida del frontend (contratos). Los casos de uso dependen de estas formas,
 * no de fetch ni de React. La implementación HTTP vive en src/infrastructure/gateways.
 *
 * @typedef {{ id:number, name:string, code?:string, unitPrice:number, taxRatePercent:number,
 *             unitPriceWithTax:number, quantityAvailable?:number }} Product
 *
 * @typedef {Object} ProductsGateway
 * @property {(search?: string) => Promise<Product[]>} search
 *
 * @typedef {Object} PosGateway
 * @property {() => Promise<{id:number,name:string,state:string,configName:string,
 *            paymentMethods:{id:number,name:string,type:string}[]}>} getActiveSession
 * @property {() => Promise<{code:string, description:string}[]>} getDiscountPolicies
 *
 * @typedef {Object} SalesGateway
 * @property {(sale: {lines:object[], paymentMethodId:number, discountCode?:string},
 *             idempotencyKey: string) => Promise<object>} register
 * @property {(page:number, pageSize:number) => Promise<{items:object[], page:number, pageSize:number, totalCount:number}>} search
 * @property {(id:number) => Promise<object>} getDetail
 *
 * @typedef {Object} AuthGateway
 * @property {(userName:string, password:string) => Promise<{userName:string}>} login
 * @property {() => void} logout
 * @property {() => string|null} currentUser
 *
 * @typedef {() => string} KeyGenerator  Genera un UUID para la clave de idempotencia.
 */
export {}
