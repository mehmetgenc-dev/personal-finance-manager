namespace PersonalFinance.Entities.Requests
{
    /// <summary>
    /// Input for a time deposit (vadeli mevduat) calculation.
    /// Withholding tax (stopaj) rates depend on term, currency and legislation date,
    /// so the rate is an input instead of a hard-coded table.
    /// </summary>
    public class TimeDepositRequest
    {
        /// <summary>Amount deposited at the start.</summary>
        public decimal Principal { get; set; }

        /// <summary>Gross annual interest rate in percent, e.g. 45 for 45%.</summary>
        public decimal AnnualInterestRate { get; set; }

        /// <summary>Length of one term in days, e.g. 32.</summary>
        public int TermDays { get; set; }

        /// <summary>Withholding tax rate in percent, e.g. 15 for 15%.</summary>
        public decimal WithholdingTaxRate { get; set; }

        /// <summary>Days in a year for the interest formula: 365 (TRY) or 360 (most FX deposits).</summary>
        public int DayCountBasis { get; set; } = 365;

        /// <summary>
        /// Number of consecutive terms. At each maturity the net interest is added
        /// to the principal (automatic rollover). 1 = a single term.
        /// </summary>
        public int TermCount { get; set; } = 1;

        public string CurrencyCode { get; set; } = "TRY";
    }

    /// <summary>
    /// Input for a regular savings plan (birikim): an optional starting amount plus a
    /// fixed monthly contribution, with interest credited monthly after withholding tax.
    /// </summary>
    public class SavingsPlanRequest
    {
        public decimal InitialAmount { get; set; }
        public decimal MonthlyContribution { get; set; }
        public int Months { get; set; }

        /// <summary>Gross annual interest rate in percent.</summary>
        public decimal AnnualInterestRate { get; set; }

        /// <summary>Withholding tax rate in percent.</summary>
        public decimal WithholdingTaxRate { get; set; }

        /// <summary>Optional: the plan reports the first month in which the balance reaches it.</summary>
        public decimal? TargetAmount { get; set; }

        public string CurrencyCode { get; set; } = "TRY";
    }
}
