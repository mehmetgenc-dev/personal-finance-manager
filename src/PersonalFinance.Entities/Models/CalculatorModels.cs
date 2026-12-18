using System.Collections.Generic;

namespace PersonalFinance.Entities.Models
{
    /// <summary>Result of a time deposit calculation.</summary>
    public class TimeDepositResult
    {
        public string CurrencyCode { get; set; }
        public decimal Principal { get; set; }
        public int TermDays { get; set; }
        public int TermCount { get; set; }
        public int TotalDays { get; set; }

        public decimal TotalGrossInterest { get; set; }
        public decimal TotalWithholdingTax { get; set; }
        public decimal TotalNetInterest { get; set; }

        /// <summary>Principal plus all net interest at the final maturity.</summary>
        public decimal MaturityAmount { get; set; }

        /// <summary>Net interest of one term expressed as a simple annual rate (%).</summary>
        public decimal NetAnnualRate { get; set; }

        /// <summary>Annual net yield if every term is rolled over for a full year (%).</summary>
        public decimal EffectiveAnnualNetRate { get; set; }

        /// <summary>Total net interest relative to the principal (%).</summary>
        public decimal TotalReturnPercent { get; set; }

        public IReadOnlyList<DepositTerm> Terms { get; set; }
    }

    /// <summary>One term (vade) of a time deposit.</summary>
    public class DepositTerm
    {
        public int TermNumber { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal GrossInterest { get; set; }
        public decimal WithholdingTax { get; set; }
        public decimal NetInterest { get; set; }
        public decimal ClosingBalance { get; set; }
    }

    /// <summary>Result of a savings plan calculation.</summary>
    public class SavingsPlanResult
    {
        public string CurrencyCode { get; set; }
        public int Months { get; set; }
        public decimal TotalContributed { get; set; }
        public decimal TotalGrossInterest { get; set; }
        public decimal TotalWithholdingTax { get; set; }
        public decimal TotalNetInterest { get; set; }
        public decimal FinalBalance { get; set; }

        /// <summary>First month (1-based) in which the balance reaches the target; null if never.</summary>
        public int? TargetReachedInMonth { get; set; }

        public IReadOnlyList<SavingsPlanMonth> Schedule { get; set; }
    }

    public class SavingsPlanMonth
    {
        public int Month { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal Contribution { get; set; }
        public decimal GrossInterest { get; set; }
        public decimal WithholdingTax { get; set; }
        public decimal NetInterest { get; set; }
        public decimal ClosingBalance { get; set; }
    }
}
