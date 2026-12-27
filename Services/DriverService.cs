using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Npgsql;
using TaxiFleet.Models;

namespace TaxiFleet.Services;

public class DriverService
{
    private readonly ConnectionFactory _factory;

    public DriverService(ConnectionFactory factory) => _factory = factory;

    public async Task<List<Driver>> GetAllAsync(string? search = null)
    {
        const string sql = @"
            SELECT id, full_name, phone, city, employment_type,
                   passport_photo_check, snils_check, driver_license_photo_check,
                   created_at, updated_at
            FROM drivers
            WHERE (@search IS NULL
                   OR phone ILIKE @search
                   OR full_name ILIKE @search
                   OR id ILIKE @search)
            ORDER BY full_name";

        await using var conn = await _factory.CreateAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("search",
            string.IsNullOrWhiteSpace(search) ? (object)DBNull.Value : $"%{search.Trim()}%");

        var result = new List<Driver>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new Driver
            {
                Id = reader.GetString(0),
                FullName = reader.GetString(1),
                Phone = reader.GetString(2),
                City = reader.GetString(3),
                EmploymentType = reader.GetString(4),
                PassportPhotoCheck = reader.GetBoolean(5),
                SnilsCheck = reader.GetBoolean(6),
                DriverLicensePhotoCheck = reader.GetBoolean(7),
                CreatedAt = reader.GetDateTime(8),
                UpdatedAt = reader.GetDateTime(9)
            });
        }

        return result;
    }

    public async Task<Driver> CreateAsync(Driver driver)
    {
        if (string.IsNullOrWhiteSpace(driver.Id))
            driver.Id = IdGenerator.Generate(12);

        const string sql = @"
            INSERT INTO drivers (
                id, full_name, phone, city, employment_type,
                passport_photo_check, snils_check, driver_license_photo_check,
                created_at, updated_at
            )
            VALUES (
                @id, @full_name, @phone, @city, @employment_type,
                @passport, @snils, @license,
                NOW(), NOW()
            )
            RETURNING id, created_at, updated_at";

        await using var conn = await _factory.CreateAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", driver.Id);
        cmd.Parameters.AddWithValue("full_name", driver.FullName.Trim());
        cmd.Parameters.AddWithValue("phone", driver.Phone.Trim());
        cmd.Parameters.AddWithValue("city", driver.City.Trim());
        cmd.Parameters.AddWithValue("employment_type", driver.EmploymentType.Trim());
        cmd.Parameters.AddWithValue("passport", driver.PassportPhotoCheck);
        cmd.Parameters.AddWithValue("snils", driver.SnilsCheck);
        cmd.Parameters.AddWithValue("license", driver.DriverLicensePhotoCheck);

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        driver.Id = reader.GetString(0);
        driver.CreatedAt = reader.GetDateTime(1);
        driver.UpdatedAt = reader.GetDateTime(2);

        return driver;
    }

    public async Task UpdateAsync(Driver d)
    {
        const string sql = @"
            UPDATE drivers SET
                full_name = @full_name,
                phone = @phone,
                city = @city,
                passport_photo_check = @passport,
                snils_check = @snils,
                driver_license_photo_check = @license,
                updated_at = NOW()
            WHERE id = @id";

        await using var conn = await _factory.CreateAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", d.Id);
        cmd.Parameters.AddWithValue("full_name", d.FullName.Trim());
        cmd.Parameters.AddWithValue("phone", d.Phone.Trim());
        cmd.Parameters.AddWithValue("city", d.City.Trim());
        cmd.Parameters.AddWithValue("passport", d.PassportPhotoCheck);
        cmd.Parameters.AddWithValue("snils", d.SnilsCheck);
        cmd.Parameters.AddWithValue("license", d.DriverLicensePhotoCheck);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> DeleteAsync(string id)
{
    await using var conn = await _factory.CreateAsync();
    await using var cmd = new NpgsqlCommand("DELETE FROM drivers WHERE id = @id", conn);
    cmd.Parameters.AddWithValue("id", id.Trim());
    return await cmd.ExecuteNonQueryAsync();
}
}