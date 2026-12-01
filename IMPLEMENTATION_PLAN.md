# ChequeMate - Cheque Printing System Implementation Plan

## Overview

A Windows desktop application (C# / WPF / .NET 8) that prints variable data (payee, date, amount) onto pre-printed Ugandan bank cheque leaves with precise alignment. Clients choose a supported bank and controlled cheque format; they do not import scans or create arbitrary layouts.

---

## Tech Stack

| Layer | Technology |
|-------|-----------|
| UI Framework | WPF (.NET 8) |
| Architecture | MVVM (CommunityToolkit.Mvvm) |
| Database | SQLite (via EF Core) |
| Printing | System.Drawing.Printing + WPF PrintVisual |
| DI | Microsoft.Extensions.DependencyInjection |
| PDF Export | QuestPDF (optional, for preview/archive) |

---

## Project Structure

```
ChequeMate/
├── ChequeMate.sln
├── src/
│   ├── ChequeMate.Core/              # Domain models, interfaces, services
│   │   ├── Models/
│   │   │   ├── ChequeTemplate.cs     # Template definition (bank, paper size, fields)
│   │   │   ├── TemplateField.cs      # Single field (position, size, font, type)
│   │   │   ├── ChequeEntry.cs        # Data for one cheque (payee, amount, date)
│   │   │   ├── PrintJob.cs           # Batch print job
│   │   │   └── BankProfile.cs        # Bank metadata
│   │   ├── Services/
│   │   │   ├── ITemplateService.cs
│   │   │   ├── IPrintService.cs
│   │   │   ├── IAmountToWordsService.cs
│   │   │   └── IChequeService.cs
│   │   └── Enums/
│   │       ├── FieldType.cs           # Date, Payee, AmountWords, AmountFigures, Custom
│   │       └── PrintStatus.cs
│   │
│   ├── ChequeMate.Infrastructure/     # Implementations
│   │   ├── Data/
│   │   │   ├── AppDbContext.cs
│   │   │   └── Migrations/
│   │   ├── Services/
│   │   │   ├── TemplateService.cs
│   │   │   ├── PrintService.cs
│   │   │   ├── AmountToWordsService.cs
│   │   │   └── ChequeService.cs
│   │   └── Printing/
│   │       ├── ChequePrintEngine.cs   # Core print logic (renders fields at coordinates)
│   │       ├── PaperSizeHelper.cs     # Custom paper size management
│   │       └── AlignmentCalibrator.cs # Offset/DPI calibration
│   │
│   └── ChequeMate.App/               # WPF application
│       ├── App.xaml
│       ├── MainWindow.xaml
│       ├── ViewModels/
│       │   ├── MainViewModel.cs
│       │   ├── ChequeEntryViewModel.cs
│       │   ├── PrintQueueViewModel.cs
│       │   └── SettingsViewModel.cs
│       ├── Views/
│       │   ├── ChequeEntryView.xaml          # Data entry form
│       │   ├── PrintQueueView.xaml           # Batch queue management
│       │   ├── TemplateListView.xaml         # Saved templates browser
│       │   ├── PrintPreviewView.xaml         # Preview before printing
│       │   └── SettingsView.xaml             # Printer/calibration settings
│       ├── Controls/
│       │   ├── DraggableField.xaml           # Draggable/resizable field control
│       │   └── ChequeCanvas.xaml             # Canvas with cheque background
│       ├── Converters/
│       └── Resources/
│           └── Styles/
│
└── tests/
    └── ChequeMate.Tests/
```

---

## Implementation Phases

### Phase 1: Foundation (Core + Database)

**Goal:** Models, database, and basic service layer.

- [ ] Create solution and project structure
- [ ] Define domain models (`ChequeTemplate`, `TemplateField`, `ChequeEntry`, `BankProfile`)
- [ ] `FieldType` enum: Date, Payee, AmountInWords, AmountInFigures, AccountPayee, Custom
- [ ] Set up SQLite + EF Core with migrations
- [ ] Implement `AmountToWordsService` (number → "Five Thousand Only")
- [ ] Implement `TemplateService` (CRUD for templates)
- [ ] Implement `ChequeService` (CRUD for cheque entries)
- [ ] Unit tests for amount-to-words conversion

### Phase 2: Controlled Uganda Bank Templates

**Goal:** Bank-first selection backed by reviewed, versioned layouts.

- [x] Fixed supported-bank selector
- [x] Enforced BOU paper families: 165 × 73, 178 × 76, and 203 × 101.6 mm
- [x] Verification status on every template
- [x] Protected 16 mm MICR clear band and 51 mm restraint area
- [x] No client-side scan/PDF importing or arbitrary template creation
- [x] Specimen-derived test presets for Bank of India, Exim, Stanbic, Centenary, and DFCU
- [x] Four independent measured layouts from `Cheque_Template_Measurements.docx`
- [x] Separate measured A/B amount-in-words flow boxes
- [x] Centenary UGX explicitly reuses Bank of India measurements
- [x] Disable unmeasured Centenary USD instead of guessing coordinates
- [x] Currency and leaf-series selection is controlled by each preset
- [x] Retire generic layouts without deleting historical queue data
- [ ] Promote specimen-derived layouts to verified only after physical overlay approval

### Phase 3: Print Engine

**Goal:** Render only the text fields at exact coordinates onto the physical cheque.

- [x] `ChequePrintEngine` renders text at physical millimetre coordinates
- [x] A4-positioned mode avoids Windows custom-form creation
- [x] Exact-size mode sends application-defined width and height directly
- [x] Long-edge and short-edge feed transforms
- [x] Left, centre and right paper-guide placement
- [x] Per-printer/per-size X/Y calibration with save and clear
- [x] Alignment test grid on the same renderer and placement path as cheque data
- [x] Printer and paper-source selection, including driver default source

### Phase 4: Cheque Entry & Batch Printing

**Goal:** Data entry form and print queue for multiple cheques.

- [ ] Cheque entry form: payee, amount (auto-generates words), date, select template/bank
- [ ] Amount-to-words auto-fill as user types the amount
- [ ] Validation (required fields, amount limits)
- [ ] Print preview: shows the cheque image with rendered field text overlaid (WYSIWYG preview)
- [ ] Single cheque print
- [ ] Batch print queue: add multiple cheques, print sequentially
- [ ] Print status tracking (pending, printed, failed)
- [ ] CSV/Excel import for batch entries (payee, amount, date columns)

### Phase 5: History & Audit

**Goal:** Record keeping and duplicate detection.

- [ ] Print history log (cheque number, payee, amount, date printed, template used, user)
- [ ] Search/filter print history
- [ ] Duplicate detection: warn if same payee+amount printed within configurable window
- [ ] Export history to CSV/PDF

### Phase 6: Polish & Settings

**Goal:** UX refinements and configuration.

- [ ] Settings page: default printer, default template, alignment offsets, currency symbol
- [ ] Multiple currency support for amount-to-words
- [ ] Dark/light theme
- [ ] Template import/export (share templates between machines)
- [ ] Auto-update check (optional)
- [ ] Keyboard shortcuts for common actions

---

## Key Technical Challenges & Solutions

### 1. Precise Alignment (Most Critical)

**Problem:** Field text must land exactly where the bank expects on the physical cheque.

**Solution:**
- Store all positions in millimeters (absolute physical units)
- At print time, convert mm → device units using printer DPI (typically 600 DPI for LaserJet)
- Provide global X/Y offset adjustment to compensate for printer-specific feed variance
- Alignment test page: prints reference marks that user overlays on a real cheque to verify

### 2. Custom Paper Size

**Problem:** Cheques are non-standard paper sizes (e.g., 8.25" × 3.5").

**Solution:**
- Use Windows `DEVMODE` structure or `PrintDocument.DefaultPageSettings.PaperSize` with custom dimensions
- Store paper size per template
- Guide user to also set custom size in HP printer driver (manual feed tray)

### 3. Concurrent Printing

**Problem:** Multiple cheques in queue shouldn't block the UI.

**Solution:**
- Background print queue using `Task.Run` / async pattern
- User feeds one cheque at a time (manual tray) — system waits for "next" confirmation or uses a short delay between jobs
- Print status updates via INotifyPropertyChanged binding

---

## Database Schema (SQLite)

```sql
CREATE TABLE BankProfiles (
    Id INTEGER PRIMARY KEY,
    BankName TEXT NOT NULL,
    Country TEXT,
    CreatedAt TEXT NOT NULL
);

CREATE TABLE ChequeTemplates (
    Id INTEGER PRIMARY KEY,
    BankProfileId INTEGER REFERENCES BankProfiles(Id),
    TemplateName TEXT NOT NULL,
    PaperWidthMm REAL NOT NULL,
    PaperHeightMm REAL NOT NULL,
    OffsetXMm REAL DEFAULT 0,
    OffsetYMm REAL DEFAULT 0,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL
);

CREATE TABLE TemplateFields (
    Id INTEGER PRIMARY KEY,
    TemplateId INTEGER REFERENCES ChequeTemplates(Id) ON DELETE CASCADE,
    FieldType TEXT NOT NULL,
    Label TEXT,
    PositionXMm REAL NOT NULL,
    PositionYMm REAL NOT NULL,
    WidthMm REAL NOT NULL,
    HeightMm REAL NOT NULL,
    FontFamily TEXT DEFAULT 'Arial',
    FontSizePt REAL DEFAULT 10,
    Alignment TEXT DEFAULT 'Left',
    IsBold INTEGER DEFAULT 0
);

CREATE TABLE ChequeEntries (
    Id INTEGER PRIMARY KEY,
    TemplateId INTEGER REFERENCES ChequeTemplates(Id),
    Payee TEXT NOT NULL,
    AmountFigures REAL NOT NULL,
    AmountWords TEXT NOT NULL,
    ChequeDate TEXT NOT NULL,
    ChequeNumber TEXT,
    Memo TEXT,
    PrintStatus TEXT DEFAULT 'Pending',
    PrintedAt TEXT,
    CreatedAt TEXT NOT NULL
);

CREATE TABLE PrintHistory (
    Id INTEGER PRIMARY KEY,
    ChequeEntryId INTEGER REFERENCES ChequeEntries(Id),
    PrintedAt TEXT NOT NULL,
    PrinterName TEXT,
    Success INTEGER NOT NULL,
    ErrorMessage TEXT
);
```

---

## Getting Started (Dev Setup)

```bash
# Prerequisites
# - .NET 8 SDK
# - Visual Studio 2022 or Rider

# Create solution
dotnet new sln -n ChequeMate
dotnet new classlib -n ChequeMate.Core -o src/ChequeMate.Core
dotnet new classlib -n ChequeMate.Infrastructure -o src/ChequeMate.Infrastructure
dotnet new wpf -n ChequeMate.App -o src/ChequeMate.App
dotnet new xunit -n ChequeMate.Tests -o tests/ChequeMate.Tests

# Add projects to solution
dotnet sln add src/ChequeMate.Core
dotnet sln add src/ChequeMate.Infrastructure
dotnet sln add src/ChequeMate.App
dotnet sln add tests/ChequeMate.Tests

# Add references
dotnet add src/ChequeMate.Infrastructure reference src/ChequeMate.Core
dotnet add src/ChequeMate.App reference src/ChequeMate.Core
dotnet add src/ChequeMate.App reference src/ChequeMate.Infrastructure
dotnet add tests/ChequeMate.Tests reference src/ChequeMate.Core
dotnet add tests/ChequeMate.Tests reference src/ChequeMate.Infrastructure

# Key NuGet packages
dotnet add src/ChequeMate.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite
dotnet add src/ChequeMate.Infrastructure package Microsoft.EntityFrameworkCore.Design
dotnet add src/ChequeMate.App package CommunityToolkit.Mvvm
dotnet add src/ChequeMate.App package Microsoft.Extensions.DependencyInjection
```

---

## Notes

- The system prints ONLY variable text onto pre-printed cheque stock — it never prints the cheque background, bank logo, or MICR line
- Each bank has a different cheque layout, hence the need for per-bank templates
- HP LaserJet manual/bypass tray is used to feed individual cheque leaves
- Physical cheque dimensions vary by country (common: ~8.25" × 3.5" or ~200mm × 90mm)
- All positioning is in millimeters for print accuracy regardless of screen resolution
