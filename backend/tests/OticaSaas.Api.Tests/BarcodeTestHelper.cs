using System;
using System.Threading;

namespace OticaSaas.Api.Tests
{
    public static class BarcodeTestHelper
    {
        private static int _counter = 100000;

        public static string GenerateUniqueValidEan13()
        {
            int current = Interlocked.Increment(ref _counter);
            string body = "789" + current.ToString().PadLeft(9, '0');
            return body + CalculateCheckDigit(body);
        }

        public static string GenerateUniqueValidGtin14()
        {
            int current = Interlocked.Increment(ref _counter);
            string body = "1789" + current.ToString().PadLeft(9, '0');
            return body + CalculateCheckDigit(body);
        }

        public static string GenerateInvalidCheckDigitEan13()
        {
            string valid = GenerateUniqueValidEan13();
            char lastChar = valid[valid.Length - 1];
            char invalidLastChar = lastChar == '9' ? '0' : (char)(lastChar + 1);
            return valid.Substring(0, valid.Length - 1) + invalidLastChar;
        }

        public static int CalculateCheckDigit(string body)
        {
            int sum = 0;
            int multiplier = 3;
            for (int i = body.Length - 1; i >= 0; i--)
            {
                int digit = body[i] - '0';
                sum += digit * multiplier;
                multiplier = multiplier == 3 ? 1 : 3;
            }
            int mod = sum % 10;
            return mod == 0 ? 0 : 10 - mod;
        }
    }
}
