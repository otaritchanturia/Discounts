using Discounts.Application.Services.Abstractions;

namespace Discounts.Application.Services.Helper
{
    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}
