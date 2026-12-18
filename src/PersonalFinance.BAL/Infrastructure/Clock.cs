using System;

namespace PersonalFinance.BAL.Infrastructure
{
    /// <summary>Abstraction over the system clock so date rules can be unit tested.</summary>
    public interface IClock
    {
        DateTime Today { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime Today => DateTime.Today;
    }
}
