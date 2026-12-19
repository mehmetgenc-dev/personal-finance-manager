import type { SavingsPlanResult } from '../api/types'

/** Month rows with the running total of money put in (starting amount + contributions). */
export function planRows(result: SavingsPlanResult) {
  let contributed = result.schedule[0]?.openingBalance ?? 0
  return result.schedule.map((m) => {
    contributed += m.contribution
    return { month: m.month, balance: m.closingBalance, contributed, interest: m.netInterest }
  })
}
