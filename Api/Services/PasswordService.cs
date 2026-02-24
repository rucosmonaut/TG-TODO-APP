using Api.Services.Abstractions;
using System.Security.Cryptography;

namespace Api.Services;

public class PasswordService
    : IPasswordService
{
    public string HashPassword(
        string password)
    {
        var salt = new byte[16];
        
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(salt);
        }

        using var pbkdf2 = new Rfc2898DeriveBytes(
            password: password, 
            salt: salt, 
            iterations: 10000, 
            hashAlgorithm: HashAlgorithmName.SHA256);
        
        var hash = pbkdf2.GetBytes(32);

        var hashBytes = new byte[48];
        
        Array.Copy(
            sourceArray: salt, 
            sourceIndex: 0, 
            destinationArray: hashBytes, 
            destinationIndex: 0, 
            length: 16);
        
        Array
            .Copy(
                sourceArray: hash, 
                sourceIndex: 0, 
                destinationArray: hashBytes, 
                destinationIndex: 16, 
                length: 32);

        return Convert.ToBase64String(hashBytes);
    }

    public bool VerifyPassword(
        string password, 
        string storedHash)
    {
        var hashBytes = Convert.FromBase64String(storedHash);

        var salt = new byte[16];
        
        Array.Copy(
            sourceArray: hashBytes, 
            sourceIndex: 0, 
            destinationArray: salt, 
            destinationIndex: 0, 
            length: 16);

        using var pbkdf2 = new Rfc2898DeriveBytes(
            password: password, 
            salt: salt, 
            iterations: 10000, 
            hashAlgorithm: HashAlgorithmName.SHA256);
        
        var hash = pbkdf2.GetBytes(32);
        
        for (var i = 0; i < 32; i++)
        {
            if (hashBytes[i + 16] != hash[i])
                return false;
        }

        return true;
    }
}