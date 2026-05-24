using System.Security.Cryptography;
using Discounts.Application.Services.Abstractions;

namespace Discounts.Application.Services.Helper
{
    public sealed class CouponCodeGenerator : ICouponCodeGenerator
    {
        private const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        private const int Length = 10;
        public string Generate()
        {
            var bytes = new byte[Length];
            var result = new char[Length];

            RandomNumberGenerator.Fill(bytes);

            for (var i = 0; i < bytes.Length; i++)
            {
                result[i] = Chars[bytes[i] % Chars.Length];
            }

            return new string(result);
        }
    }
}
