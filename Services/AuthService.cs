using System;
using System.Threading.Tasks;
using Npgsql;
using TaxiFleet.Models;

namespace TaxiFleet.Services;

public class AuthService
{
    private readonly ConnectionFactory _factory;

    public AuthService(ConnectionFactory factory) => _factory = factory;

    public async Task<User?> AuthenticateAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return null;

        const string selectSql = @"
            SELECT id, username, password_hash, role
            FROM users
            WHERE username = @username
            LIMIT 1";

        await using var conn = await _factory.CreateAsync();
        await using var cmd = new NpgsqlCommand(selectSql, conn);
        cmd.Parameters.AddWithValue("username", username.Trim());

        int id;
        string dbUsername;
        string storedHash;
        string role;

        await using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync())
                return null;

            id = reader.GetInt32(0);
            dbUsername = reader.GetString(1);
            storedHash = reader.GetString(2);
            role = reader.GetString(3);
        }

        bool isValid = false;
        bool isBcryptHash =
            storedHash.StartsWith("$2a$") ||
            storedHash.StartsWith("$2b$") ||
            storedHash.StartsWith("$2y$");

        if (isBcryptHash)
        {
            try
            {
                isValid = BCrypt.Net.BCrypt.Verify(password, storedHash);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AuthService] BCrypt verify error: {ex.Message}");
                isValid = false;
            }
        }
        else
        {
            
            isValid = string.Equals(storedHash, password, StringComparison.Ordinal);
        }

        if (!isValid)
            return null;

        
        if (!isBcryptHash)
        {
            var newHash = BCrypt.Net.BCrypt.HashPassword(password);
            const string updateSql = "UPDATE users SET password_hash = @hash WHERE id = @id";

            await using var updateCmd = new NpgsqlCommand(updateSql, conn);
            updateCmd.Parameters.AddWithValue("hash", newHash);
            updateCmd.Parameters.AddWithValue("id", id);
            await updateCmd.ExecuteNonQueryAsync();

            storedHash = newHash;
        }

        return new User
        {
            Id = id,
            Username = dbUsername,
            PasswordHash = storedHash,
            Role = role
        };
    }
}