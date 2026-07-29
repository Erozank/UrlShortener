using System.IO.Hashing;
using System.Text;

namespace UrlShortener.Server.Services
{
    public class UrlHasher
    {
        public static string Generate7CharHash(string longUrl)
        {
            byte[] inputBytes = Encoding.UTF8.GetBytes(longUrl);

            ulong hash64 = XxHash64.HashToUInt64(inputBytes);

            ulong mask42Bits = 0x3FFFFFFFFFF; 
            ulong shortHash = hash64 & mask42Bits;

            return Base62Encode(shortHash);
        }

        private static string Base62Encode(ulong value)
        {
            const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
            if (value == 0) return alphabet[0].ToString();

            Span<char> result = stackalloc char[7];
            result.Fill('0');
            int pos = result.Length;

            while (value > 0 && pos > 0)
            {
                result[--pos] = alphabet[(int)(value % 62)];
                value /= 62;
            }

            return new string(result);
        }
    }
}
