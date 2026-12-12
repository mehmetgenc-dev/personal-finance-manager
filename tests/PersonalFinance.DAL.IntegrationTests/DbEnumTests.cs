using System;
using NUnit.Framework;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Enums;

namespace PersonalFinance.DAL.IntegrationTests
{
    /// <summary>Pure unit tests (no database needed).</summary>
    [TestFixture]
    [Category("Unit")]
    public class DbEnumTests
    {
        [TestCase(AccountType.CreditCard, "CREDIT_CARD")]
        [TestCase(AccountType.Cash, "CASH")]
        public void ToDb_AccountType(AccountType value, string expected)
        {
            Assert.That(DbEnum.ToDb(value), Is.EqualTo(expected));
        }

        [TestCase(TransactionType.TransferIn, "TRANSFER_IN")]
        [TestCase(TransactionType.TransferOut, "TRANSFER_OUT")]
        [TestCase(TransactionType.Opening, "OPENING")]
        public void ToDb_TransactionType(TransactionType value, string expected)
        {
            Assert.That(DbEnum.ToDb(value), Is.EqualTo(expected));
        }

        [Test]
        public void ToDb_NullableNull_ReturnsNull()
        {
            Assert.That(DbEnum.ToDb((TransactionStatus?)null), Is.Null);
        }

        [TestCase("CREDIT_CARD", AccountType.CreditCard)]
        [TestCase("SAVINGS", AccountType.Savings)]
        public void FromDb_AccountType(string dbValue, AccountType expected)
        {
            Assert.That(DbEnum.FromDb<AccountType>(dbValue), Is.EqualTo(expected));
        }

        [Test]
        public void FromDb_BudgetStatusOk()
        {
            Assert.That(DbEnum.FromDb<BudgetStatus>("OK"), Is.EqualTo(BudgetStatus.Ok));
        }

        [TestCase("UNKNOWN")]
        [TestCase("7")]
        [TestCase("")]
        public void FromDb_InvalidValue_Throws(string dbValue)
        {
            Assert.Throws<InvalidOperationException>(() => DbEnum.FromDb<AccountType>(dbValue));
        }
    }
}
