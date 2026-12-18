using System;
using System.Collections.Generic;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.BAL.Validation;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.BAL.Calculators
{
    /// <summary>
    /// Time deposit (vadeli mevduat) and savings plan (birikim) calculations.
    ///
    /// Time deposit, per term:
    ///   gross interest   = principal × annual rate × term days / day-count basis
    ///   withholding tax  = gross interest × withholding rate   (stopaj)
    ///   net interest     = gross interest − withholding tax
    /// With several terms the net interest is added to the principal at each maturity,
    /// as banks do with automatic rollover.
    ///
    /// Money values are rounded to 2 decimals at every step (MidpointRounding.AwayFromZero),
    /// the way a bank statement shows them, so totals always add up line by line.
    /// </summary>
    public sealed class DepositCalculator : IDepositCalculator
    {
        public const decimal MaxPrincipal = 1000000000000m;   // 1 trillion
        public const decimal MaxAnnualRate = 500m;            // percent
        public const int MaxTermDays = 3650;                  // 10 years
        public const int MaxTermCount = 120;
        public const int MaxSavingsMonths = 600;              // 50 years

        public TimeDepositResult CalculateTimeDeposit(TimeDepositRequest request)
        {
            if (request == null) throw Guard.Invalid(ErrorCodes.InvalidArgument, "Request body is required.");

            Guard.PositiveAmount(request.Principal, "Principal");
            Guard.Range(request.Principal, 0.01m, MaxPrincipal, "Principal");
            Guard.Range(request.AnnualInterestRate, 0m, MaxAnnualRate, "Annual interest rate");
            Guard.Range(request.TermDays, 1, MaxTermDays, "Term days");
            Guard.Range(request.WithholdingTaxRate, 0m, 100m, "Withholding tax rate");
            Guard.Range(request.TermCount, 1, MaxTermCount, "Term count");

            if (request.DayCountBasis != 365 && request.DayCountBasis != 360)
            {
                throw Guard.Invalid(ErrorCodes.InvalidArgument, "Day count basis must be 365 or 360.");
            }

            var currency = Guard.Currency(request.CurrencyCode);
            var terms = new List<DepositTerm>(request.TermCount);
            var balance = request.Principal;
            decimal totalGross = 0, totalTax = 0;

            for (var i = 1; i <= request.TermCount; i++)
            {
                var gross = Money(balance * request.AnnualInterestRate / 100m * request.TermDays / request.DayCountBasis);
                var tax = Money(gross * request.WithholdingTaxRate / 100m);
                var net = gross - tax;

                terms.Add(new DepositTerm
                {
                    TermNumber = i,
                    OpeningBalance = balance,
                    GrossInterest = gross,
                    WithholdingTax = tax,
                    NetInterest = net,
                    ClosingBalance = balance + net
                });

                totalGross += gross;
                totalTax += tax;
                balance += net;
            }

            var totalNet = totalGross - totalTax;

            // Yields are based on the first term, which has the exact requested principal.
            var periodNetRate = terms[0].NetInterest / request.Principal;
            var termsPerYear = (double)request.DayCountBasis / request.TermDays;

            return new TimeDepositResult
            {
                CurrencyCode = currency,
                Principal = request.Principal,
                TermDays = request.TermDays,
                TermCount = request.TermCount,
                TotalDays = request.TermDays * request.TermCount,
                TotalGrossInterest = totalGross,
                TotalWithholdingTax = totalTax,
                TotalNetInterest = totalNet,
                MaturityAmount = balance,
                NetAnnualRate = Percent(periodNetRate * request.DayCountBasis / request.TermDays),
                EffectiveAnnualNetRate = Percent(CompoundAnnual(periodNetRate, termsPerYear)),
                TotalReturnPercent = Percent(totalNet / request.Principal),
                Terms = terms
            };
        }

        public SavingsPlanResult CalculateSavingsPlan(SavingsPlanRequest request)
        {
            if (request == null) throw Guard.Invalid(ErrorCodes.InvalidArgument, "Request body is required.");

            Guard.NonNegativeAmount(request.InitialAmount, "Initial amount");
            Guard.NonNegativeAmount(request.MonthlyContribution, "Monthly contribution");
            Guard.Range(request.InitialAmount, 0m, MaxPrincipal, "Initial amount");
            Guard.Range(request.MonthlyContribution, 0m, MaxPrincipal, "Monthly contribution");
            Guard.Range(request.Months, 1, MaxSavingsMonths, "Months");
            Guard.Range(request.AnnualInterestRate, 0m, MaxAnnualRate, "Annual interest rate");
            Guard.Range(request.WithholdingTaxRate, 0m, 100m, "Withholding tax rate");

            if (request.InitialAmount == 0 && request.MonthlyContribution == 0)
            {
                throw Guard.Invalid(ErrorCodes.InvalidAmount,
                    "Either an initial amount or a monthly contribution is required.");
            }

            if (request.TargetAmount.HasValue)
            {
                Guard.PositiveAmount(request.TargetAmount.Value, "Target amount");
            }

            var currency = Guard.Currency(request.CurrencyCode);
            var monthlyRate = request.AnnualInterestRate / 100m / 12m;
            var schedule = new List<SavingsPlanMonth>(request.Months);
            var balance = request.InitialAmount;
            decimal totalGross = 0, totalTax = 0;
            int? targetMonth = null;

            for (var month = 1; month <= request.Months; month++)
            {
                // The contribution is paid at the start of the month and earns that month's interest.
                var opening = balance;
                var invested = opening + request.MonthlyContribution;
                var gross = Money(invested * monthlyRate);
                var tax = Money(gross * request.WithholdingTaxRate / 100m);
                var net = gross - tax;
                balance = invested + net;

                schedule.Add(new SavingsPlanMonth
                {
                    Month = month,
                    OpeningBalance = opening,
                    Contribution = request.MonthlyContribution,
                    GrossInterest = gross,
                    WithholdingTax = tax,
                    NetInterest = net,
                    ClosingBalance = balance
                });

                totalGross += gross;
                totalTax += tax;

                if (!targetMonth.HasValue && request.TargetAmount.HasValue && balance >= request.TargetAmount.Value)
                {
                    targetMonth = month;
                }
            }

            return new SavingsPlanResult
            {
                CurrencyCode = currency,
                Months = request.Months,
                TotalContributed = request.InitialAmount + request.MonthlyContribution * request.Months,
                TotalGrossInterest = totalGross,
                TotalWithholdingTax = totalTax,
                TotalNetInterest = totalGross - totalTax,
                FinalBalance = balance,
                TargetReachedInMonth = targetMonth,
                Schedule = schedule
            };
        }

        private static decimal Money(decimal value)
        {
            return decimal.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>0.123456 -> 12.35 (%).</summary>
        private static decimal Percent(decimal ratio)
        {
            return decimal.Round(ratio * 100m, 2, MidpointRounding.AwayFromZero);
        }

        private static decimal CompoundAnnual(decimal periodRate, double periodsPerYear)
        {
            var annual = Math.Pow(1.0 + (double)periodRate, periodsPerYear) - 1.0;
            return (decimal)annual;
        }
    }
}
