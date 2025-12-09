using System;
using System.Linq;

namespace QRCodeSvgNET4_6_2.Helpers
{
    public class RandomHelper
    {
        private static Random random = new Random();
        public static string RandomNumber(int length)
        {
            const string chars = "0123456789";
            return new string(Enumerable.Repeat(chars, length)
              .Select(s => s[random.Next(s.Length)]).ToArray());
        }
    }
}
