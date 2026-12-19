import { describe, expect, it } from 'vitest'
import { accountSchema, goalSchema, money, registerSchema, transferSchema } from './schemas'
import { today } from './dates'

const messages = (result: { success: boolean; error?: { issues: { message: string }[] } }) =>
  result.error?.issues.map((i) => i.message) ?? []

describe('money', () => {
  const amount = money('Amount')
  it.each([1, 0.01, 1234.56])('accepts %s', (v) => expect(amount.safeParse(v).success).toBe(true))
  it('rejects zero, negatives, three decimals and empty input (NaN)', () => {
    expect(messages(amount.safeParse(0))).toContain('Amount must be greater than zero.')
    expect(amount.safeParse(-5).success).toBe(false)
    expect(messages(amount.safeParse(1.234))).toContain('Amount can have at most two decimals.')
    expect(messages(amount.safeParse(Number.NaN))).toContain('Amount is required.')
  })
})

describe('registerSchema', () => {
  const base = { fullName: 'Ayse', email: 'ayse@example.com', password: 'Secret123', confirmPassword: 'Secret123' }

  it('accepts a valid registration', () => expect(registerSchema.safeParse(base).success).toBe(true))

  it('applies the same password rule as the API', () => {
    expect(registerSchema.safeParse({ ...base, password: 'onlyletters', confirmPassword: 'onlyletters' }).success).toBe(false)
    expect(registerSchema.safeParse({ ...base, password: 'Short1', confirmPassword: 'Short1' }).success).toBe(false)
  })

  it('requires matching passwords', () => {
    expect(messages(registerSchema.safeParse({ ...base, confirmPassword: 'Other1234' }))).toContain('Passwords do not match.')
  })
})

describe('accountSchema', () => {
  it('requires a credit limit only for credit cards', () => {
    const card = { accountName: 'Card', accountType: 'CreditCard', currencyCode: 'TRY', openingBalance: 0 }
    expect(messages(accountSchema.safeParse(card))).toContain('Credit cards need a credit limit.')
    expect(accountSchema.safeParse({ ...card, accountType: 'Bank' }).success).toBe(true)
  })
})

describe('transferSchema', () => {
  it('rejects a transfer to the same account', () => {
    const result = transferSchema.safeParse({ fromAccountId: 1, toAccountId: 1, amount: 10, transactionDate: today() })
    expect(messages(result)).toContain('Source and target accounts must be different.')
  })

  it('rejects a future date', () => {
    const result = transferSchema.safeParse({ fromAccountId: 1, toAccountId: 2, amount: 10, transactionDate: '2999-01-01' })
    expect(messages(result)).toContain('Date cannot be in the future.')
  })
})

describe('goalSchema', () => {
  it('needs the initial amount below the target', () => {
    expect(messages(goalSchema.safeParse({ goalName: 'Car', targetAmount: 100, initialAmount: 100 }))).toContain(
      'Initial amount must be less than the target.',
    )
  })
})
