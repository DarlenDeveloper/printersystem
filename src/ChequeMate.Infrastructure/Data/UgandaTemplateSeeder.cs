using ChequeMate.Core.Enums;
using ChequeMate.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ChequeMate.Infrastructure.Data;

public static class UgandaTemplateSeeder
{
    private const string LayoutRevision = "2026-12-01-final-measurements";
    private const string MeasurementReference = "Cheque_Template_Measurements.docx";

    // Retained as the known institution catalogue. Only banks with specimen-backed
    // presets are marked supported and exposed in the client picker.
    private static readonly string[] KnownBanks =
    [
        "ABC Capital Bank Uganda",
        "Absa Bank Uganda Limited",
        "Bank of Africa Uganda Limited",
        "Bank of Baroda Uganda Limited",
        "Bank of India (Uganda) Limited",
        "BRAC Uganda Bank Limited",
        "Cairo Bank Uganda Limited",
        "Centenary Rural Development Bank Limited",
        "Citibank Uganda Limited",
        "DFCU Bank Limited",
        "Diamond Trust Bank Uganda Limited",
        "Ecobank Uganda Limited",
        "Equity Bank Uganda Limited",
        "Exim Bank Uganda Limited",
        "Finance Trust Bank Uganda Limited",
        "Guaranty Trust Bank Uganda Limited",
        "Housing Finance Bank Limited",
        "I&M Bank Uganda Limited",
        "KCB Bank Uganda Limited",
        "NCBA Bank Uganda Limited",
        "Opportunity Bank Uganda Limited",
        "Pearl Bank Uganda Limited",
        "Pride Bank Limited",
        "Salaam Bank Uganda Limited",
        "Stanbic Bank Uganda Limited",
        "Standard Chartered Bank Uganda Limited",
        "Tropical Bank Limited",
        "United Bank for Africa Uganda Limited",
        "Yako Bank Uganda Limited"
    ];

    private static readonly LayoutDefinition DfcuLayout = new(
        new FieldBox(11, 37, 121, 10),
        new FieldBox(35, 48, 107, 10),
        new FieldBox(6, 61, 137, 10),
        new FieldBox(163, 30, 35, 10),
        new FieldBox(157, 48, 41, 10));

    // The source measured EXIM from the top-right. These are its documented
    // top-left conversions: X left = 205 - X right - field width.
    private static readonly LayoutDefinition EximLayout = new(
        new FieldBox(13, 39, 107, 10),
        new FieldBox(25, 49, 115, 10),
        new FieldBox(8, 60, 132, 10),
        new FieldBox(159, 27, 42, 10),
        new FieldBox(155, 47, 47, 10));

    private static readonly LayoutDefinition StanbicLayout = new(
        new FieldBox(11, 35, 138, 10),
        new FieldBox(34, 50, 115, 10),
        new FieldBox(5, 60, 145, 10),
        new FieldBox(162, 29, 36, 10),
        new FieldBox(156, 46, 41, 10));

    private static readonly LayoutDefinition BoiCentenaryLayout = new(
        new FieldBox(10, 37, 133, 10),
        new FieldBox(31, 49, 112, 10),
        new FieldBox(6, 60, 138, 10),
        new FieldBox(161, 27, 36, 10),
        new FieldBox(156, 47, 41, 10));

    private static readonly PresetDefinition[] Presets =
    [
        new(
            "Bank of India (Uganda) Limited",
            "Corporate 203 x 101.6 mm — UGX — specimen",
            "UGX", "Uganda Shillings", "Cents",
            $"{MeasurementReference}; DOC517.pdf; DOC534.pdf",
            203, 101.6, BoiCentenaryLayout),
        new(
            "Bank of India (Uganda) Limited",
            "Corporate 203 x 101.6 mm — USD — specimen",
            "USD", "US Dollars", "Cents",
            $"{MeasurementReference}; DOC523.pdf; DOC531.pdf",
            203, 101.6, BoiCentenaryLayout),
        new(
            "Exim Bank Uganda Limited",
            "Corporate 203 x 101.6 mm — USD — specimen",
            "USD", "US Dollars", "Cents",
            $"{MeasurementReference}; DOC518.pdf; DOC542.pdf; DOC547.pdf",
            203, 101.6, EximLayout),
        new(
            "Stanbic Bank Uganda Limited",
            "Corporate 203 x 101.6 mm — USD — specimen",
            "USD", "US Dollars", "Cents",
            $"{MeasurementReference}; DOC519.pdf; DOC543.pdf; DOC547.pdf",
            203, 101.6, StanbicLayout),
        new(
            "Stanbic Bank Uganda Limited",
            "Corporate 203 x 101.6 mm — UGX — specimen",
            "UGX", "Uganda Shillings", "Cents",
            $"{MeasurementReference}; DOC520.pdf; DOC545.pdf; DOC546.pdf",
            203, 101.6, StanbicLayout),
        new(
            "Centenary Rural Development Bank Limited",
            "Corporate 203 x 101.6 mm — UGX — specimen",
            "UGX", "Uganda Shillings", "Cents",
            $"{MeasurementReference}; DOC522.pdf; DOC535.pdf; DOC546.pdf",
            203, 101.6, BoiCentenaryLayout),
        new(
            "DFCU Bank Limited",
            "Corporate 203 x 101.6 mm — UGX — specimen",
            "UGX", "Uganda Shillings", "Cents",
            $"{MeasurementReference}; final DFCU layout",
            203, 101.6, DfcuLayout),
        new(
            "DFCU Bank Limited",
            "Corporate 203 x 101.6 mm — USD — specimen",
            "USD", "US Dollars", "Cents",
            $"{MeasurementReference}; DOC530.pdf; DOC544.pdf; DOC546.pdf",
            203, 101.6, DfcuLayout)
    ];

    public static void Seed(AppDbContext db)
    {
        var banks = db.BankProfiles
            .Include(bank => bank.Templates)
            .ThenInclude(template => template.Fields)
            .ToList();

        foreach (var bank in banks)
            bank.IsSupported = false;

        foreach (var bankName in KnownBanks)
        {
            var bank = banks.FirstOrDefault(item =>
                string.Equals(item.BankName, bankName, StringComparison.OrdinalIgnoreCase));

            if (bank == null)
            {
                bank = new BankProfile { BankName = bankName };
                db.BankProfiles.Add(bank);
                banks.Add(bank);
            }

            bank.Country = "Uganda";
            bank.IsSupported = Presets.Any(preset =>
                string.Equals(preset.BankName, bankName, StringComparison.OrdinalIgnoreCase));

            // Generic layouts from earlier releases are retained for audit/history,
            // but they can no longer be selected or printed.
            foreach (var template in bank.Templates)
                template.IsEnabled = false;
        }

        foreach (var preset in Presets)
        {
            var bank = banks.Single(item =>
                string.Equals(item.BankName, preset.BankName, StringComparison.OrdinalIgnoreCase));
            UpsertPreset(db, bank, preset);
        }

        db.SaveChanges();
    }

    private static void UpsertPreset(
        AppDbContext db,
        BankProfile bank,
        PresetDefinition preset)
    {
        var template = bank.Templates.FirstOrDefault(item =>
            string.Equals(item.TemplateName, preset.TemplateName, StringComparison.OrdinalIgnoreCase));
        var isNew = template == null;
        template ??= new ChequeTemplate();

        template.TemplateName = preset.TemplateName;
        template.IsEnabled = true;
        template.CurrencyCode = preset.CurrencyCode;
        template.CurrencyName = preset.CurrencyName;
        template.FractionalUnitName = preset.FractionalUnitName;
        template.IncludeCurrencyInWords = false;
        template.SpecimenReference = preset.SpecimenReference;
        template.LayoutRevision = LayoutRevision;
        template.PaperWidthMm = preset.PaperWidthMm;
        template.PaperHeightMm = preset.PaperHeightMm;
        template.OffsetXMm = 0;
        template.OffsetYMm = 0;
        template.VerificationStatus = TemplateVerificationStatus.SpecimenCandidate;
        template.UpdatedAt = DateTime.UtcNow;

        if (!isNew)
        {
            db.TemplateFields.RemoveRange(template.Fields);
            template.Fields.Clear();
        }

        AddFields(template, preset);

        if (isNew)
            bank.Templates.Add(template);
    }

    private static void AddFields(ChequeTemplate template, PresetDefinition preset)
    {
        var layout = preset.Layout;
        template.Fields.Add(CreateField(
            FieldType.Payee,
            "Payee",
            layout.Payee,
            10));
        template.Fields.Add(CreateField(
            FieldType.AmountInWords,
            "Amount in words A",
            layout.AmountWordsA,
            9));
        template.Fields.Add(CreateField(
            FieldType.AmountInWords,
            "Amount in words B",
            layout.AmountWordsB,
            9));
        template.Fields.Add(CreateField(
            FieldType.Date,
            "Date",
            layout.Date,
            10,
            TextAlignment.Right));
        template.Fields.Add(CreateField(
            FieldType.AmountInFigures,
            "Amount in figures",
            layout.AmountFigures,
            10,
            TextAlignment.Left,
            true));
    }

    private static TemplateField CreateField(
        FieldType type,
        string label,
        FieldBox box,
        double fontSize,
        TextAlignment alignment = TextAlignment.Left,
        bool bold = false) => new()
        {
            FieldType = type,
            Label = label,
            PositionXMm = box.X,
            PositionYMm = box.Y,
            WidthMm = box.Width,
            HeightMm = box.Height,
            FontFamily = "Arial",
            FontSizePt = fontSize,
            Alignment = alignment,
            IsBold = bold
        };

    private sealed record PresetDefinition(
        string BankName,
        string TemplateName,
        string CurrencyCode,
        string CurrencyName,
        string FractionalUnitName,
        string SpecimenReference,
        double PaperWidthMm,
        double PaperHeightMm,
        LayoutDefinition Layout);

    private sealed record LayoutDefinition(
        FieldBox Payee,
        FieldBox AmountWordsA,
        FieldBox AmountWordsB,
        FieldBox Date,
        FieldBox AmountFigures);

    private readonly record struct FieldBox(double X, double Y, double Width, double Height);
}
