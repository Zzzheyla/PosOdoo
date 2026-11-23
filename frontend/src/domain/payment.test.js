import { describe, expect, it } from 'vitest'
import { cashPayment, quickCashAmounts } from './payment'

describe('Cobro en efectivo', () => {
  it('calcula el cambio', () => {
    expect(cashPayment(28.75, '50')).toMatchObject({ received: 50, change: 21.25, missing: 0, isEnough: true })
  })

  it('indica cuánto falta si no alcanza', () => {
    expect(cashPayment(28.75, 20)).toMatchObject({ change: 0, missing: 8.75, isEnough: false })
  })

  it('sin monto ingresado asume el pago exacto', () => {
    expect(cashPayment(28.75, '')).toMatchObject({ received: 28.75, change: 0, isEnough: true })
  })

  it('ofrece el exacto y billetes que cubren el total', () => {
    expect(quickCashAmounts(28.75)).toEqual([28.75, 50, 100])
    expect(quickCashAmounts(3.45)).toEqual([3.45, 5, 10, 20, 50])
  })
})
