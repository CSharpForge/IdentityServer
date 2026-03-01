using System;
using System.Security.Cryptography;
using System.Text;

namespace SecretHasher
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.Write("Enter your plaintext secret: ");
            string secret = Console.ReadLine();

            string hashed = Sha256(secret);

            Console.WriteLine("\nHashed secret (Sha256):");
            Console.WriteLine(hashed);
        }

        public static string Sha256(string input)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                byte[] hash = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hash);  // IdentityServer uses base64 for secrets
            }
        }
    }
}
