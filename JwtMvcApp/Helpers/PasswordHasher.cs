using System.Security.Cryptography;

namespace JwtMvcApp.Helpers;


public static class PasswordHasher
{
    private const int SaltSize = 16;        
    private const int KeySize = 32;        
    private const int Iterations = 100_000;
    private const char Delimiter = ';';
    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, KeySize);

        return string.Join(
            Delimiter,
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash),
            Iterations,
            Algorithm.Name);
    }

    public static bool Verify(string password, string stored)
    {
        string[] parts = stored.Split(Delimiter);
        if (parts.Length != 4)
        {
            return false;
        }

        byte[] salt = Convert.FromBase64String(parts[0]);
        byte[] hash = Convert.FromBase64String(parts[1]);
        int iterations = int.Parse(parts[2]);
        var algorithm = new HashAlgorithmName(parts[3]);

        byte[] candidate = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, algorithm, hash.Length);

        
        return CryptographicOperations.FixedTimeEquals(hash, candidate);
    }
}
