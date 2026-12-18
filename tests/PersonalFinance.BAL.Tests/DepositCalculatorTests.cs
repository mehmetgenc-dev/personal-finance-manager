using System.Linq;
using NUnit.Framework;
using PersonalFinance.BAL.Calculators;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.BAL.Tests
{
    /// <summary>
    /// Expected values were computed independently with Python's decimal module
    /// (ROUND_HALF_UP to 2 decimals at every step).
    /// </summary>
    [TestFixture]
    public class DepositCalculatorTests
    {
        private readonly DepositCalculator _calculator = new DepositCalculator();

        private static TimeDepositRequest Deposit() => new TimeDepositRequest
        {
            Principal = 100000m,
            AnnualInterestRate = 45m,
            TermDays = 32,
            WithholdingTaxRate = 15m
        };

        // ---------- Time deposit ----------

        [Test]
        public void TimeDeposit_SingleTerm_GrossTaxAndNet()
        {
            var result = _calculator.CalculateTimeDeposit(Deposit());

            // 100,000 × 45% × 32 / 365 = 3,945.205... -> 3,945.21
            Assert.That(result.TotalGrossInterest, Is.EqualTo(3945.21m));
            Assert.That(result.TotalWithholdingTax, Is.EqualTo(591.78m));
            Assert.That(result.TotalNetInterest, Is.EqualTo(3353.43m));
            Assert.That(result.MaturityAmount, Is.EqualTo(103353.43m));
            Assert.That(result.Terms, Has.Count.EqualTo(1));
            Assert.That(result.TotalDays, Is.EqualTo(32));
        }

        [Test]
        public void TimeDeposit_Yields()
        {
            var result = _calculator.CalculateTimeDeposit(Deposit());

            // Net simple rate = 45% × (1 − 15%) = 38.25%
            Assert.That(result.NetAnnualRate, Is.EqualTo(38.25m));
            Assert.That(result.EffectiveAnnualNetRate, Is.EqualTo(45.68m));
            Assert.That(result.TotalReturnPercent, Is.EqualTo(3.35m));
        }

        [Test]
        public void TimeDeposit_Rollover_CompoundsNetInterest()
        {
            var request = Deposit();
            request.TermCount = 3;

            var result = _calculator.CalculateTimeDeposit(request);

            Assert.That(result.Terms.Select(t => t.NetInterest), Is.EqualTo(new[] { 3353.43m, 3465.88m, 3582.10m }));
            Assert.That(result.Terms[1].OpeningBalance, Is.EqualTo(103353.43m));
            Assert.That(result.TotalGrossInterest, Is.EqualTo(12236.96m));
            Assert.That(result.TotalWithholdingTax, Is.EqualTo(1835.55m));
            Assert.That(result.MaturityAmount, Is.EqualTo(110401.41m));
            Assert.That(result.TotalDays, Is.EqualTo(96));
        }

        [Test]
        public void TimeDeposit_TermsAddUpLineByLine()
        {
            var request = Deposit();
            request.TermCount = 12;

            var result = _calculator.CalculateTimeDeposit(request);

            foreach (var term in result.Terms)
            {
                Assert.That(term.NetInterest, Is.EqualTo(term.GrossInterest - term.WithholdingTax));
                Assert.That(term.ClosingBalance, Is.EqualTo(term.OpeningBalance + term.NetInterest));
            }

            Assert.That(result.MaturityAmount, Is.EqualTo(result.Principal + result.TotalNetInterest));
        }

        [Test]
        public void TimeDeposit_360DayBasis_ForForeignCurrency()
        {
            var result = _calculator.CalculateTimeDeposit(new TimeDepositRequest
            {
                Principal = 10000m,
                AnnualInterestRate = 4m,
                TermDays = 90,
                WithholdingTaxRate = 20m,
                DayCountBasis = 360,
                CurrencyCode = "usd"
            });

            Assert.That(result.TotalGrossInterest, Is.EqualTo(100.00m));
            Assert.That(result.TotalNetInterest, Is.EqualTo(80.00m));
            Assert.That(result.EffectiveAnnualNetRate, Is.EqualTo(3.24m));
            Assert.That(result.CurrencyCode, Is.EqualTo("USD"));
        }

        [Test]
        public void TimeDeposit_ZeroWithholding_NetEqualsGross()
        {
            var request = Deposit();
            request.WithholdingTaxRate = 0m;

            var result = _calculator.CalculateTimeDeposit(request);

            Assert.That(result.TotalNetInterest, Is.EqualTo(result.TotalGrossInterest));
        }

        [Test]
        public void TimeDeposit_ZeroRate_ReturnsPrincipal()
        {
            var request = Deposit();
            request.AnnualInterestRate = 0m;

            var result = _calculator.CalculateTimeDeposit(request);

            Assert.That(result.MaturityAmount, Is.EqualTo(request.Principal));
            Assert.That(result.EffectiveAnnualNetRate, Is.EqualTo(0m));
        }

        [TestCase(0, 45, 32, 15, 365, 1)]        // principal
        [TestCase(-100, 45, 32, 15, 365, 1)]
        [TestCase(100.001, 45, 32, 15, 365, 1)]
        [TestCase(1000, -1, 32, 15, 365, 1)]     // rate
        [TestCase(1000, 501, 32, 15, 365, 1)]
        [TestCase(1000, 45, 0, 15, 365, 1)]      // term days
        [TestCase(1000, 45, 32, 101, 365, 1)]    // withholding
        [TestCase(1000, 45, 32, 15, 366, 1)]     // day count basis
        [TestCase(1000, 45, 32, 15, 365, 0)]     // term count
        public void TimeDeposit_InvalidInput_Throws(
            decimal principal, decimal rate, int days, decimal tax, int basis, int terms)
        {
            Assert.Throws<ValidationException>(() => _calculator.CalculateTimeDeposit(new TimeDepositRequest
            {
                Principal = principal,
                AnnualInterestRate = rate,
                TermDays = days,
                WithholdingTaxRate = tax,
                DayCountBasis = basis,
                TermCount = terms
            }));
        }

        [Test]
        public void TimeDeposit_NullRequest_Throws()
        {
            Assert.Throws<ValidationException>(() => _calculator.CalculateTimeDeposit(null));
        }

        // ---------- Savings plan ----------

        [Test]
        public void SavingsPlan_NoInterest_IsSumOfContributions()
        {
            var result = _calculator.CalculateSavingsPlan(new SavingsPlanRequest
            {
                MonthlyContribution = 1000m,
                Months = 12,
                TargetAmount = 5000m
            });

            Assert.That(result.FinalBalance, Is.EqualTo(12000m));
            Assert.That(result.TotalContributed, Is.EqualTo(12000m));
            Assert.That(result.TotalNetInterest, Is.EqualTo(0m));
            Assert.That(result.TargetReachedInMonth, Is.EqualTo(5));
        }

        [Test]
        public void SavingsPlan_WithInterestAndWithholding()
        {
            var result = _calculator.CalculateSavingsPlan(new SavingsPlanRequest
            {
                InitialAmount = 10000m,
                MonthlyContribution = 2000m,
                Months = 12,
                AnnualInterestRate = 40m,
                WithholdingTaxRate = 15m,
                TargetAmount = 50000m
            });

            Assert.That(result.TotalContributed, Is.EqualTo(34000m));
            Assert.That(result.TotalGrossInterest, Is.EqualTo(10466.63m));
            Assert.That(result.TotalWithholdingTax, Is.EqualTo(1569.99m));
            Assert.That(result.TotalNetInterest, Is.EqualTo(8896.64m));
            Assert.That(result.FinalBalance, Is.EqualTo(42896.64m));
            Assert.That(result.TargetReachedInMonth, Is.Null, "50,000 is not reached in 12 months");
            Assert.That(result.Schedule, Has.Count.EqualTo(12));
            Assert.That(result.FinalBalance, Is.EqualTo(result.TotalContributed + result.TotalNetInterest));
        }

        [Test]
        public void SavingsPlan_NothingToSave_Throws()
        {
            Assert.Throws<ValidationException>(() => _calculator.CalculateSavingsPlan(new SavingsPlanRequest
            {
                Months = 12,
                AnnualInterestRate = 40m
            }));
        }

        [TestCase(0)]
        [TestCase(601)]
        public void SavingsPlan_InvalidMonths_Throws(int months)
        {
            Assert.Throws<ValidationException>(() => _calculator.CalculateSavingsPlan(new SavingsPlanRequest
            {
                MonthlyContribution = 100m,
                Months = months
            }));
        }
    }
}
