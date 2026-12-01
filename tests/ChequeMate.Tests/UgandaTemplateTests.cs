using ChequeMate.Core.Enums;
using ChequeMate.Core.Models;
using ChequeMate.Infrastructure.Data;
using ChequeMate.Infrastructure.Printing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ChequeMate.Tests;

public class UgandaTemplateTests
{
    [Fact]
    public async Task Seeder_ExposesOnlySpecimenBackedBanksAndPresets()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        UgandaTemplateSeeder.Seed(db);

        Assert.Equal(29, await db.BankProfiles.CountAsync());
        Assert.Equal(5, await db.BankProfiles.CountAsync(bank => bank.IsSupported));
        Assert.Equal(8, await db.ChequeTemplates.CountAsync(template => template.IsEnabled));

        var templates = await db.ChequeTemplates
            .Include(template => template.Fields)
            .Where(template => template.IsEnabled)
            .ToListAsync();
        Assert.All(templates, template =>
        {
            Assert.Equal(TemplateVerificationStatus.SpecimenCandidate, template.VerificationStatus);
            Assert.False(string.IsNullOrWhiteSpace(template.CurrencyCode));
            Assert.False(string.IsNullOrWhiteSpace(template.SpecimenReference));
            Assert.Equal(5, template.Fields.Count);
            Assert.Equal(2, template.Fields.Count(field =>
                field.FieldType == FieldType.AmountInWords));
            var amount = template.Fields.Single(field =>
                field.FieldType == FieldType.AmountInFigures);
            Assert.Equal("Arial", amount.FontFamily);
            Assert.Equal(10, amount.FontSizePt);
            Assert.True(amount.IsBold);
            Assert.True(UgandaChequeStandardValidator.IsStandardPaperSize(
                template.PaperWidthMm,
                template.PaperHeightMm));
            Assert.Null(UgandaChequeStandardValidator.ValidateProtectedZones(template));
        });
    }

    [Fact]
    public async Task Seeder_IsIdempotentAndRetiresAnOlderGenericLayout()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        UgandaTemplateSeeder.Seed(db);
        var stanbic = await db.BankProfiles.SingleAsync(bank =>
            bank.BankName == "Stanbic Bank Uganda Limited");
        var generic = new ChequeTemplate
        {
            BankProfileId = stanbic.Id,
            TemplateName = "Corporate - 203 x 101.6 mm - TEST ONLY",
            IsEnabled = true,
            PaperWidthMm = 203,
            PaperHeightMm = 101.6,
            VerificationStatus = TemplateVerificationStatus.StandardTestOnly
        };
        db.ChequeTemplates.Add(generic);
        await db.SaveChangesAsync();

        UgandaTemplateSeeder.Seed(db);

        Assert.False((await db.ChequeTemplates.FindAsync(generic.Id))!.IsEnabled);
        Assert.Equal(8, await db.ChequeTemplates.CountAsync(template => template.IsEnabled));
        Assert.Equal(40, await db.TemplateFields.CountAsync(field => field.Template!.IsEnabled));
    }

    [Fact]
    public async Task Seeder_UsesFinalMeasuredLayouts()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        UgandaTemplateSeeder.Seed(db);

        var templates = await db.ChequeTemplates
            .Include(template => template.Fields)
            .Include(template => template.BankProfile)
            .Where(template => template.IsEnabled &&
                               template.PaperWidthMm == 203 &&
                               template.PaperHeightMm == 101.6)
            .ToListAsync();
        Assert.Equal(8, templates.Count);

        foreach (var template in templates)
        {
            Assert.Equal("2026-12-01-final-measurements", template.LayoutRevision);
            Assert.Contains("Cheque_Template_Measurements.docx", template.SpecimenReference);
        }

        var dfcu = templates.Where(template =>
            template.BankProfile!.BankName == "DFCU Bank Limited").ToList();
        Assert.Equal(new[] { "UGX", "USD" },
            dfcu.Select(template => template.CurrencyCode).OrderBy(code => code).ToArray());
        foreach (var template in dfcu)
        {
            AssertLayout(template,
                (11, 37, 121, 10),
                (35, 48, 107, 10),
                (6, 61, 137, 10),
                (163, 30, 35, 10),
                (157, 48, 41, 10));
        }

        var exim = templates.Single(template =>
            template.BankProfile!.BankName == "Exim Bank Uganda Limited");
        AssertLayout(exim,
            (13, 39, 107, 10),
            (25, 49, 115, 10),
            (8, 60, 132, 10),
            (159, 27, 42, 10),
            (155, 47, 47, 10));

        foreach (var template in templates.Where(template =>
                     template.BankProfile!.BankName == "Stanbic Bank Uganda Limited"))
        {
            AssertLayout(template,
                (11, 35, 138, 10),
                (34, 50, 115, 10),
                (5, 60, 145, 10),
                (162, 29, 36, 10),
                (156, 46, 41, 10));
        }

        var boiAndCentenary = templates.Where(template =>
            template.BankProfile!.BankName is "Bank of India (Uganda) Limited" or
                "Centenary Rural Development Bank Limited").ToList();
        Assert.Equal(3, boiAndCentenary.Count);
        foreach (var template in boiAndCentenary)
        {
            AssertLayout(template,
                (10, 37, 133, 10),
                (31, 49, 112, 10),
                (6, 60, 138, 10),
                (161, 27, 36, 10),
                (156, 47, 41, 10));
        }

        Assert.DoesNotContain(templates, template =>
            template.BankProfile!.BankName == "Centenary Rural Development Bank Limited" &&
            template.CurrencyCode == "USD");

        static void AssertLayout(
            ChequeTemplate template,
            (double X, double Y, double W, double H) payee,
            (double X, double Y, double W, double H) wordsA,
            (double X, double Y, double W, double H) wordsB,
            (double X, double Y, double W, double H) date,
            (double X, double Y, double W, double H) amount)
        {
            AssertBox(template, FieldType.Payee, "Payee", payee);
            AssertBox(template, FieldType.AmountInWords, "Amount in words A", wordsA);
            AssertBox(template, FieldType.AmountInWords, "Amount in words B", wordsB);
            AssertBox(template, FieldType.Date, "Date", date);
            AssertBox(template, FieldType.AmountInFigures, "Amount in figures", amount);
        }

        static void AssertBox(
            ChequeTemplate template,
            FieldType type,
            string label,
            (double X, double Y, double W, double H) expected)
        {
            var field = template.Fields.Single(item =>
                item.FieldType == type && item.Label == label);
            Assert.Equal(expected.X, field.PositionXMm, 3);
            Assert.Equal(expected.Y, field.PositionYMm, 3);
            Assert.Equal(expected.W, field.WidthMm, 3);
            Assert.Equal(expected.H, field.HeightMm, 3);
        }
    }

    [Fact]
    public void ProtectedZoneValidator_RejectsNonBouPaperSize()
    {
        var template = new ChequeTemplate
        {
            PaperWidthMm = 200,
            PaperHeightMm = 90
        };

        var error = UgandaChequeStandardValidator.ValidateProtectedZones(template);

        Assert.Contains("BOU", error);
    }

    [Fact]
    public void ProtectedZoneValidator_RejectsFieldInMicrClearBand()
    {
        var template = TemplateWithField(new TemplateField
        {
            FieldType = FieldType.Payee,
            PositionXMm = 10,
            PositionYMm = 60,
            WidthMm = 80,
            HeightMm = 8
        });

        var error = UgandaChequeStandardValidator.ValidateProtectedZones(template);

        Assert.Contains("MICR", error);
    }

    [Fact]
    public void ProtectedZoneValidator_RejectsPayeeInRightRestraintArea()
    {
        var template = TemplateWithField(new TemplateField
        {
            FieldType = FieldType.Payee,
            PositionXMm = 15,
            PositionYMm = 20,
            WidthMm = 120,
            HeightMm = 8
        });

        var error = UgandaChequeStandardValidator.ValidateProtectedZones(template);

        Assert.Contains("restraint", error);
    }

    private static ChequeTemplate TemplateWithField(TemplateField field)
    {
        var template = new ChequeTemplate
        {
            PaperWidthMm = 165,
            PaperHeightMm = 73
        };
        template.Fields.Add(field);
        return template;
    }
}
