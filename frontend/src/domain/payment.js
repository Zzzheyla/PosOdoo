import { roundMoney } from './money'

/**
 * Cobro en efectivo: cuánto entrega el cliente y cuánto se le devuelve.
 * received vacío o null = monto exacto.
 */
export function cashPayment(total, received) {
  const amount = received === null || received === undefined || received === '' ? total : Number(received)
  if (!Number.isFinite(amount) || amount < 0) {
    return { received: 0, change: 0, missing: total, isEnough: false, isValid: false }
  }
  const diff = roundMoney(amount - total)
  return {
    received: roundMoney(amount),
    change: diff > 0 ? diff : 0,
    missing: diff < 0 ? -diff : 0,
    isEnough: diff >= 0,
    isValid: true,
  }
}

/** Montos rápidos para el cajero: el exacto y los billetes comunes que cubren el total. */
export function quickCashAmounts(total) {
  const bills = [5, 10, 20, 50, 100].filter((b) => b > total)
  return [roundMoney(total), ...bills.slice(0, 4)]
}
