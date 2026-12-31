# Khmer Spell Checker & Proofing Suite for Microsoft Word — Implementation Plan (v5.0)

> **Project**: Unifonts Khmer Proofing, Auto-Complete & Document Toolkit for Microsoft Word (and Office)
> **Tech Stack**: C# (`KhmerProofing.Core` on `.NET 10` + `KhmerWordAddIn` native `.NET 10` COM Add-in with `EnableComHosting=true`, zero VSTO runtime required) + WinForms Task Panes & Badge Popup + Unifonts WinUI 3 Suite Integration + `momentkh` (C# port)
> **Implementation Status**: ✅ **Wave 1 MVP + Core Wave 2 Power Tools scaffolded, compiled (`KhmerWordAddIn.comhost.dll`), and verified (18/18 unit tests passing)**
> **Target**: Microsoft Word 2016 / 2019 / 2021 / Microsoft 365 (32-bit, 64-bit, and ARM64) — with shared core ready for Excel, PowerPoint, Unifonts, and future Office.js (Web/Mac)
> **New in v5.0**:
> - **Release Wave Roadmap (v1.0 MVP → v1.5 → v2.0 → v3.0)** so a shippable Word Add-in lands in 3–4 weeks
> - **Critical VSTO Architecture Fixes**: proper Word COM threading (UI-thread slice + `Task.Run` CPU + `IOleMessageFilter`), accurate `ActiveWindow.GetPoint` + Per-Monitor HiDPI + multi-monitor clamping, safe `UndoRecord` / `TrackRevisions` / `DocumentBeforeSave` & `BeforePrint` guards, and x86/x64/ARM64 native DLL packaging
> - **High-Impact Khmer Power Features**: SymSpell + Khmer-confusion weighted edit distance, Dotted-Circle & Coeng (`្ត`/`្ដ`) canonical auto-fixer, Auto-ZWSP (`\u200B`) word-wrap injector/cleaner, Legacy Limon/ABC → Unicode converter, Numbers-to-Khmer-Words converter, and Official Cambodian Document Header/Date/Tacteing inserter
> - **Unifonts Ecosystem Integration**: reuse bundled Khmer fonts (`fonts/`), `Tacteing.ttf`, `khmermac`, `build.ps1`, and Inno Setup 6 (`install_script.iss`) + clear AppSource vs VSTO distribution strategy + open-license dictionary fallback
> - **Office Dark/Light Theme Sync** & **Split CI/CD Testing**
> **Previous**: v4.1 added Suggestion Badge UI; v4.0 integrated KhmerOS transliteration; v3.0 added full-document scan + review pane; v2.0 added Dictionary Management UI

---

## 1. Project Overview

### 1.1 Goal
Build a fast, offline-first Microsoft Word Add-in (integrated with the **Unifonts** ecosystem) that:
- Detects Khmer Unicode text input in real-time and shows **horizontal autocomplete suggestion badges directly above the cursor** (click or keyboard insert, never steals focus)
- Performs **Khmer spelling validation & correction** using grapheme-cluster **SymSpell + Khmer phonetic/visual confusion edit distance** + bigram/adaptive ranking
- ✨ **Auto-fixes Khmer Unicode ordering bugs**: dotted circles (`◌`), swapped vowels/subscripts, split vs precomposed vowels, and visually identical `្ត` (`Coeng Ta`) vs `្ដ` (`Coeng Da`)
- ✨ **Fixes Khmer Word-Wrap**: one-click **Auto-ZWSP (`\u200B`) word-break injector & cleaner** so Word never breaks Khmer words mid-syllable at line ends
- ✨ **Converts Legacy Khmer Fonts → Unicode**: in-place conversion of old **Limon / ABC / Baidok** `.docx` text runs to Khmer Unicode while preserving formatting, tables, and styles
- Provides **Khmer Lunar Calendar** (`momentkh` C# port), ✨ **One-Click Official Cambodian Date & Letter Header Inserter** (using Unifonts' bundled `Khmer OS Muol Light` + `Tacteing.ttf`), and ✨ **Numbers ↔ Khmer Numerals ↔ Khmer Words** conversion (for contracts/invoices)
- Provides a **Dictionary Management Task Pane** — browse, search, add, edit, delete, import, export, and manage per-document & global dictionaries (synced cleanly with the Unifonts app)
- Scans the **entire document** (all pages, all stories, headers/footers, tables, footnotes, comments, text boxes) with a **Review Task Pane** (supporting both **non-destructive navigation** and **save/print-safe highlighting**)
- Provides **real-time wavy underline** (red for spelling, orange for grammar) with right-click context menu fixes and full `UndoRecord` / `TrackRevisions` / `BeforeSave` / `BeforePrint` protection
- Learns from user behavior (**adaptive dictionary** + **bigram context ranking**)
- Provides **Khmer grammar & style checks** beyond spelling
- Supports **KhmerOS romanized transliteration** input mode
- Syncs Office **Dark / Light / High-Contrast themes** and **Per-Monitor HiDPI** scaling seamlessly
- Supports **OneDrive cross-device sync**, **PDF/HTML review reports**, **opt-in local-first telemetry**, **multi-language UI (Khmer / English / French)**, and **Khmer OCR** (later waves)
- Distributes cleanly via **Unifonts Inno Setup 6 Universal Installer**, **ClickOnce**, and **Enterprise MSI** (with `KhmerProofing.Core` architected for a future **Office.js / AppSource** Web & Mac release)

### 1.2 Core Challenges & Engineering Mitigations

| Challenge | Description | Mitigation |
|-----------|-------------|------------|
| **No word spacing** | Khmer has no spaces between words | Viterbi segmentation + OOV recovery + ✨ Auto-ZWSP word-wrap injector |
| **Typo correction ≠ prefix search** | Typos in middle/start of word (e.g., `ស្ដ្រី` vs `ស្ត្រី`) fail prefix lookup | ✨ **SymSpell + Khmer-aware weighted edit distance** on grapheme clusters with Khmer confusion matrix |
| **Unicode & Coeng order bugs** | Wrong vowel/Coeng order produces dotted circles (`◌`) or missed lookups | ✨ **SIL Khmer canonical normalizer** (`KhmerNormalizer`) + 1-click document fixer |
| **Word COM STA threading trap** | Calling Word COM from a separate STA thread marshals every call back to Word's UI thread (slow + `RPC_E_CALL_REJECTED`) | ✨ **Time-sliced UI-thread text extraction (< 15 ms/slice)** + **`Task.Run` pure-C# analysis** + **`IOleMessageFilter`** retry handler |
| **Document corruption / Undo pollution** | Direct `Range.Font.Underline` or `HighlightColorIndex` dirties `.docx`, breaks Undo, triggers Track Changes, and leaks into saved/printed docs | ✨ Wrap batch edits in **`Application.UndoRecord`**, guard `TrackRevisions`, offer **Non-Destructive Review Mode**, and strip temporary markers in **`DocumentBeforeSave` / `DocumentBeforePrint` / `DocumentBeforeClose`** |
| **Badge positioning & HiDPI** | Must appear above cursor without stealing focus across 100%–200% DPI and multi-monitor setups | ✨ Use **`ActiveWindow.GetPoint(out l, out t, out w, out h, range)`** (not `Selection.GetPoint`), `WS_EX_NOACTIVATE` + `ShowWithoutActivation`, `GetDpiForWindow`, and **`Screen.FromPoint(...).WorkingArea`** |
| **32-bit vs 64-bit vs ARM64 Office** | VSTO `AnyCPU` loads into 32-bit or 64-bit `WINWORD.EXE`; wrong native SQLite/Tesseract DLL crashes add-in | ✨ Ship runtime-specific native binaries (`win-x86`, `win-x64`, `win-arm64`) with explicit DLL resolver in `ThisAddIn_Startup` |
| **Dataset license (legal blocker)** | RAC Khmer Dictionary 2022 (`seanghay/khmer-dictionary-44k`) is **research-only** | ✨ **Dual-dictionary strategy**: ship open-licensed base dictionary (Khmer Hunspell / Wiktionary / Wikimedia corpus) by default for commercial/public distribution; support user-importable RAC CSV or bundle RAC only after formal Royal Academy of Cambodia written permission |
| **AppSource vs VSTO distribution** | Microsoft AppSource **does not accept VSTO COM add-ins** (Office.js Web Add-ins only) | ✨ Distribute VSTO via **Unifonts Inno Setup 6**, ClickOnce, and Enterprise MSI; isolate all NLP/proofing logic in **`KhmerProofing.Core` (`netstandard2.0`)** to power a future Office.js + AppSource release |
| **Office Dark Mode & theming** | Hardcoded white popups/panes look broken in Word Dark/Black theme | ✨ Read Office UI Theme registry + Windows high-contrast state; dynamically theme WinForms popup & WPF task panes |
| **Font rendering & packaging** | Default Windows Khmer font (`Leelawadee UI`) is limited | ✨ Reuse **Unifonts' bundled Khmer fonts** (`Khmer OS System`, `Khmer OS Siemreap`, `Khmer OS Battambang`, `Khmer OS Muol Light`, `AgentosUI`, `Tacteing.ttf`) with `Noto Sans Khmer` fallback |
| **Lunar calendar port** | `momentkh` is JavaScript/TypeScript; need exact C# port | Port core JDN/lunar algorithms into `KhmerProofing.Core`; cross-validate with `Netnet78/KhmerCalendar` + 1,500+ test vectors |
| **Large documents (500+ pages)** | Synchronous full scan freezes Word | Chunked extraction (2k–5k chars), background `Task.Run` analysis, progress dialog + `CancellationToken` |
| **Performance budget** | Startup < 1.5 s, keystroke < 50 ms, badge < 100 ms, 100-page scan < 20 s, memory < 200 MB | Lazy-load heavy models on background thread after `Startup`; BenchmarkDotNet + CI budgets |

---

## 2. Recommended Release Waves (Ship Early, Iterate Fast)

Instead of waiting 4–5 months to finish all 22 phases sequentially, structure delivery into **4 shippable waves**:

| Wave | Scope | Est. Duration (1 Dev) | Value Delivered |
|------|-------|-----------------------|-----------------|
| **Wave 1 — v1.0 MVP** | Phases 0–4, 5, 7, 8, 13 (Unifonts installer) | **3–4 weeks** | Working Word Add-in: live Suggestion Badge Popup (HiDPI + Dark Mode), SymSpell + Viterbi Khmer spell check, Full-doc scan + non-destructive Review Pane, Official Khmer Lunar Date insert, bundled inside Unifonts installer |
| **Wave 2 — v1.5 Khmer Power Tools** | Phases 6, 9, 11, ✨ **Khmer Utilities (Phase 11B)** | **2–3 weeks** | Dictionary Management Task Pane (CRUD + Doc Dict), Safe Real-Time Wavy Underline, **Auto-ZWSP Word-Wrap Fixer**, **Dotted-Circle & Coeng Auto-Fixer**, **Legacy Limon/ABC → Unicode Converter**, **Numbers → Khmer Words**, **Official Header/Tacteing Templates** |
| **Wave 3 — v2.0 Intelligence & Polish** | Phases 10, 12, 14, 17, 21 | **3–4 weeks** | Adaptive learning + Bigram ranking, Khmer Grammar/Style Checker (10+ rules), KhmerOS Transliteration mode, Full Accessibility (NVDA + High Contrast), PDF/HTML Report Export, Onboarding Wizard + Bilingual Docs |
| **Wave 4 — v3.0 Ecosystem & Scale** | Phases 15, 16, 18, 19, 20, 22 | **4–6 weeks** | OneDrive sync, Opt-in Telemetry, Multi-language (KH/EN/FR), Khmer OCR, Unifonts WinUI 3 shared dictionary UI, and Office.js bridge for Word Web / macOS / AppSource |

---

## 3. Architecture

### 3.1 Multi-Project Solution Architecture (✨ Recommended in v5.0)

Separating pure C# logic from Word COM code unlocks **fast CI unit tests (no Office needed)**, **code sharing with Unifonts WinUI 3 (.NET 10)**, and a **clean path to Office.js (Web/Mac)**:

```
┌────────────────────────────────────────────────────────────────────────────┐
│                           Host Applications                                │
├─────────────────────────────┬──────────────────────┬───────────────────────┤
│  KhmerWordAddIn (VSTO)      │ Unifonts (WinUI 3)   │ Future: Office.js /   │
│  .NET Framework 4.8         │ .NET 10 (Existing)   │ Local Bridge / WASM   │
│  Word 2016–365 (x86/x64/ARM)│ Dictionary & Date UI │ Word Web + macOS      │
└──────────────┬──────────────┴──────────┬───────────┴───────────┬───────────┘
               │                         │                       │
               └─────────────────────────┼───────────────────────┘
                                         ▼
┌────────────────────────────────────────────────────────────────────────────┐
│                  KhmerProofing.Core (.NET Standard 2.0)                    │
│                  Zero Office / WinForms / WPF Dependencies                 │
│  ├─ Normalization: KhmerNormalizer (SIL canonical order + Coeng fixer)     │
│  ├─ Segmentation:  KhmerSegmenter (Viterbi + OOV + ZWSP injector/cleaner)  │
│  ├─ Spelling:      SymSpellIndex + KhmerConfusionDistance + SpellingChecker│
│  ├─ Ranking:       SuggestionEngine (prefix + edit dist + bigram + adapt.) │
│  ├─ Grammar:       GrammarChecker (10+ Khmer orthography & style rules)    │
│  ├─ Conversion:    LegacyFontConverter (Limon/ABC/Baidok → Unicode)        │
│  │                 NumberNormalizer (Arabic ↔ Khmer ↔ Khmer Words)         │
│  │                 Transliterator (KhmerOS romanized → Khmer)              │
│  ├─ Calendar:      KhmerLunarCalendar (momentkh C# port + header presets)  │
│  └─ Data Layer:    DictionaryRepository, SQLite Stores (WAL mode), Bigrams │
└────────────────────────────────────────────────────────────────────────────┘
```

### 3.2 Word VSTO Runtime Pipeline (Safe COM + Threading)

```
┌──────────────────────────────────────────────────────────┐
│                 Microsoft Word (UI STA)                  │
└───────────────────────────┬──────────────────────────────┘
                            │ VSTO + IOleMessageFilter (COM retry)
┌───────────────────────────▼──────────────────────────────┐
│  ThisAddIn (Lifecycle, Ribbon, Theme Sync, Save/Print)   │
│  • WindowSelectionChange / WindowActivate / Deactivate   │
│  • WindowBeforeRightClick (context menu fixes)           │
│  • DocumentBeforeSave / BeforePrint / BeforeClose guard  │
│  • Shortcuts (Ctrl+Shift+K, F7, Alt+Down, Ctrl+Shift+D)  │
└──────┬──────────────────────┬────────────────────┬───────┘
       │                      │                    │
┌──────▼───────────┐  ┌───────▼──────────┐  ┌──────▼──────────────┐
│ KhmerInputMonitor│  │ DocumentScanner  │  │ Task Panes & Popups │
│ • UI slice read  │  │ • StoryRanges    │  │ • SuggestionBadge   │
│ • 150ms debounce │  │ • UI chunk read  │  │   (WinForms HiDPI   │
│ • Task.Run check │  │   (<15ms/chunk)  │  │    WS_EX_NOACTIVATE)│
│ • ActiveWindow   │  │ • Task.Run NLP   │  │ • ReviewTaskPane    │
│   .GetPoint()    │  │   (pure C#)      │  │ • DictionaryPane    │
│ • Safe Underline │  │ • UndoRecord fix │  │ • Office Theme Sync │
└──────────────────┘  └──────────────────┘  └─────────────────────┘
```

### 3.3 Project Structure (Inside the Unifonts Repository)

```
Unifonts/
├── Window11FontChanger/              # Existing WinUI 3 app (.NET 10)
├── fonts/                            # Existing 70+ Khmer & AgentOS fonts + Tacteing.ttf
├── khmermac/                         # Existing Khmer keyboard layout installer
├── build.ps1                         # Extended to build Core + AddIn + Unifonts
├── install_script.iss                # Extended with optional Word Add-in component
│
├── KhmerProofing.Core/               # ✨ .NET Standard 2.0 (100% testable without Word)
│   ├── KhmerProofing.Core.csproj
│   ├── Normalization/
│   │   ├── KhmerNormalizer.cs        # SIL canonical order, NFC, dotted-circle repair
│   │   └── KhmerGraphemeCluster.cs   # Syllable/cluster tokenizer
│   ├── Dictionary/
│   │   ├── DictEntry.cs
│   │   ├── KhmerDictionary.cs        # Base dictionary loader (open-license + optional RAC CSV)
│   │   ├── DictionaryRepository.cs   # Merged base + user + doc overrides + live events
│   │   ├── UserDictionaryStore.cs    # SQLite (WAL mode)
│   │   ├── IgnoreListStore.cs        # Per-document + global ignore list
│   │   ├── DocumentDictionaryStore.cs
│   │   └── AdaptiveDictionary.cs     # Acceptance/ignore frequency learning
│   ├── Proofing/
│   │   ├── KhmerSegmenter.cs         # Viterbi + bigram + OOV + ZWSP injector/cleaner
│   │   ├── SymSpellIndex.cs          # ✨ Sub-ms candidate generation
│   │   ├── KhmerConfusionMatrix.cs   # ✨ Weighted edit distance (្ត↔្ដ, vowels, aspirates)
│   │   ├── SuggestionEngine.cs       # Combined prefix + SymSpell + bigram + adaptive score
│   │   ├── BigramModel.cs            # Compact binary bigram/trigram table
│   │   ├── SpellingChecker.cs
│   │   └── GrammarChecker.cs         # 10+ Khmer grammar & orthography rules
│   ├── Conversion/
│   │   ├── LegacyFontConverter.cs    # ✨ Limon / ABC / Baidok → Khmer Unicode
│   │   ├── NumberNormalizer.cs       # Arabic ↔ Khmer digits + ✨ Numbers → Khmer Words
│   │   └── Transliterator.cs         # KhmerOS romanization → Khmer Unicode
│   ├── Calendar/
│   │   ├── KhmerLunarCalendar.cs     # momentkh C# port
│   │   └── OfficialHeaderBuilder.cs  # ✨ Cambodian formal date & letter header presets
│   └── Telemetry/
│       ├── TelemetryService.cs       # Opt-in local-first JSONL
│       └── TelemetryEvent.cs
│
├── KhmerWordAddIn/                   # Word VSTO Add-in (.NET Framework 4.8)
│   ├── KhmerWordAddIn.csproj
│   ├── ThisAddIn.cs
│   ├── Ribbon.xml / Ribbon.cs        # Bilingual Khmer/English ribbon
│   ├── Interop/
│   │   ├── ComMessageFilter.cs       # ✨ IOleMessageFilter for RPC_E_CALL_REJECTED
│   │   ├── NativeDllResolver.cs      # ✨ x86/x64/ARM64 SQLite & Tesseract resolver
│   │   ├── UndoScope.cs              # ✨ Safe UndoRecord + TrackRevisions guard
│   │   ├── DocumentSafetyGuard.cs    # ✨ BeforeSave / BeforePrint marker stripper
│   │   └── OfficeThemeService.cs     # ✨ Dark/Light/High-Contrast sync
│   ├── Monitoring/
│   │   ├── KhmerInputMonitor.cs
│   │   ├── RealTimeUnderline.cs
│   │   ├── CaretPositionResolver.cs  # ✨ ActiveWindow.GetPoint + DPI + multi-monitor
│   │   └── KeyboardHook.cs           # Low-level hook / IMessageFilter
│   ├── Scanning/
│   │   ├── DocumentScanner.cs        # UI-sliced COM read + Task.Run CPU scan
│   │   ├── StoryEnumerator.cs
│   │   ├── TextExtractor.cs          # Field-code & table-cell-safe mapping
│   │   ├── Misspelling.cs
│   │   └── ScanProgress.cs
│   ├── UI/
│   │   ├── SuggestionBadgePopup.cs   # WinForms horizontal badges above cursor
│   │   ├── BadgeControl.cs           # DPI-aware, themed rounded badge
│   │   ├── DictionaryTaskPane.xaml(.cs) + DictionaryViewModel.cs
│   │   ├── ReviewTaskPane.xaml(.cs) + ReviewViewModel.cs
│   │   ├── EntryEditorDialog.xaml
│   │   ├── ImportExportDialog.xaml
│   │   ├── ScanProgressDialog.xaml
│   │   ├── LegacyConvertDialog.xaml  # ✨ Preview & convert Limon/ABC runs
│   │   ├── KhmerDateDialog.xaml      # ✨ Lunar date picker & official header inserter
│   │   ├── BatchReplaceDialog.xaml
│   │   ├── ReportExportDialog.xaml
│   │   ├── OnboardingWizard.xaml
│   │   └── TelemetryConsentDialog.xaml
│   └── Resources/
│       ├── Strings.km.resx / Strings.en.resx / Strings.fr.resx
│       ├── Dictionaries/             # Open-license base dictionary (+ optional RAC import)
│       ├── romanization_table.tsv
│       └── bigram_model.bin
│
└── Tests/
    ├── KhmerProofing.Core.Tests/     # ✨ Runs on GitHub Actions CI without Word!
    │   ├── KhmerNormalizerTests.cs
    │   ├── KhmerDictionaryTests.cs
    │   ├── KhmerSegmenterTests.cs
    │   ├── SymSpellConfusionTests.cs
    │   ├── KhmerLunarCalendarTests.cs
    │   ├── LegacyFontConverterTests.cs
    │   ├── NumberToKhmerWordsTests.cs
    │   ├── GrammarCheckerTests.cs
    │   ├── TransliteratorTests.cs
    │   └── AdaptiveDictionaryTests.cs
    └── KhmerWordAddIn.IntegrationTests/  # Local Word COM + UI tests
        ├── SuggestionBadgePopupTests.cs
        ├── DocumentScannerTests.cs
        └── Fixtures/*.docx
```

---

## 4. Phase-by-Phase Implementation Plan

### Phase 0 — Environment, Solution Setup & Legal Baseline (1 day)

**Tasks**
- [ ] Install Visual Studio 2022 with **Office/SharePoint development** workload + **.NET Framework 4.8** targeting pack
- [ ] Create multi-project solution: `KhmerProofing.Core` (`netstandard2.0`), `KhmerWordAddIn` (VSTO `.NET 4.8`), `KhmerProofing.Core.Tests` (`net8.0`/`net10.0` xUnit), and `KhmerWordAddIn.IntegrationTests`
- [ ] Add NuGet packages:
  - Core: `CsvHelper`, `Microsoft.Data.Sqlite`, `SQLitePCLRaw.bundle_e_sqlite3`, `System.Text.Json` (or `Newtonsoft.Json`), `BenchmarkDotNet` (perf tests)
  - Add-in: `CommunityToolkit.Mvvm`, `xUnit`, `Netnet78.KhmerCalendar` (test cross-validation only)
- [ ] **✨ Dictionary licensing setup**:
  - Prepare an **open-licensed base dictionary** (e.g., Khmer Hunspell `km_KH` / Khmer Wiktionary / Wikimedia CC-BY-SA word list) as the legally safe default bundled dataset
  - Add an optional CSV importer for `seanghay/khmer-dictionary-44k` (`RAC-Khmer-Dict-2022.csv`) for personal/research use, and initiate formal licensing inquiry with the Royal Academy of Cambodia if bundling RAC commercially
- [ ] **✨ Native runtime setup**: configure `runtimes/win-x86`, `runtimes/win-x64`, and `runtimes/win-arm64` native `e_sqlite3.dll` deployment + `NativeDllResolver.cs`
- [ ] Prepare `romanization_table.tsv` and compact `bigram_model.bin` (binary prefix-coded trie/hash for < 100 ms load time)
- [ ] Reuse Unifonts' bundled Khmer fonts (`fonts/KhmerOSSystem.ttf`, `fonts/KhmerOSSiemreap.ttf`, `fonts/KhmerOSMuolLight.ttf`, `fonts/AgentosUI.ttf`, `fonts/Tacteing.ttf`) + optional `NotoSansKhmer-Regular.ttf` fallback

**Deliverable**: Buildable multi-project solution, CI-ready Core test project, verified 32/64-bit SQLite loading, and legally safe dictionary pipeline.

---

### Phase 1 — Dictionary Service, SymSpell Index & Data Layer (3–4 days)

**Tasks**
- [ ] Implement `DictEntry` (`Word`, `NormalizedWord`, `Pos`, `Pronunciation`, `Definition`, `Frequency`, `Source`, `IsUserAdded`, `IsDeleted`, `ModifiedAt`)
- [ ] Implement `KhmerDictionary.LoadFromCsv(string path)` (streaming `CsvHelper`, < 400 ms for 44k entries, lazy async warm-up on startup)
- [ ] Build dual in-memory indices:
  - **Prefix index**: sorted array / radix trie for instant autocomplete (`FindByPrefix`)
  - **✨ `SymSpellIndex` + `KhmerConfusionMatrix`**: symmetric delete index operating on **Khmer grapheme clusters** with weighted edit costs (e.g., `្ត`↔`្ដ` = 0.2, `ន`↔`ណ` = 0.3, `ស`↔`ឝ`↔`ឞ` = 0.2, `ិ`↔`ី` = 0.3, `ុ`↔`ូ` = 0.3, `េ+ា`↔`ោ` = 0.1) so real misspellings rank #1 in < 2 ms!
- [ ] Implement SQLite stores with **WAL journal mode** (`PRAGMA journal_mode=WAL; PRAGMA busy_timeout=3000;`) to prevent file-lock crashes:
  - `UserDictionaryStore` (`user_entries`, `deleted_words`)
  - `IgnoreListStore` (`ignored_words` scoped by `DocumentId` or global)
  - `DocumentDictionaryStore` (`document_entries` per-document custom terms)
  - `AdaptiveDictionary` (`word_frequency`: `Word`, `AcceptedCount`, `IgnoredCount`, `LastUsedUtc`)
- [ ] Implement `BigramModel` (`bigram_model.bin`, memory-mapped or flat array; `Score(previousWord, candidate)`)
- [ ] Implement `DictionaryRepository` — immutable snapshot swap on `DictionaryChanged` (lock-free readers while editing!)
- [ ] Unit tests + BenchmarkDotNet checks: CSV load < 400 ms, prefix lookup < 1 ms, SymSpell typo lookup < 2 ms, WAL concurrent read/write safety

**Deliverable**: Fast, thread-safe `KhmerProofing.Core` dictionary + SymSpell + SQLite data layer with 100% CI unit tests.

---

### Phase 2 — Khmer Unicode Normalizer & Word Segmentation (3–4 days)

**Tasks**
- [ ] **✨ Implement `KhmerNormalizer` (SIL Khmer Canonical Ordering)**:
  - Reorder out-of-order clusters: `Base` → `Robat`/`Shifter` (`៉`/`៊`) → `Coeng + Subscript` (max 2) → `Dependent Vowel` → `Sign/Diacritic`
  - Combine split vowels (`េ`+`ា` → `ោ`, `េ`+`ី` → `ើ`, `េ`+`ៀ` → `ៀ`, `ា`+`ំ` → `ាំ`, `ុ`+`ំ` → `ុំ`)
  - Detect invalid/unrenderable sequences that cause **dotted circles (`◌`)**
  - Strip invisible junk (`\u200B` ZWSP, `\u200C`, `\u200D`, `\uFEFF`) for lookup while preserving original index map for Word range replacement!
- [ ] Implement `KhmerSegmenter`:
  - Baseline: max-prefix matching
  - Production: **Viterbi dynamic programming** with unigram + bigram log-probabilities
  - OOV (unknown word) recovery using syllable/cluster n-grams so proper names don't shatter into single consonants
  - Compound word handling (configurable split vs compound)
  - **✨ `InsertWordBreakZwsp(string text)` & `CleanZwsp(string text)`**: insert `\u200B` at real word boundaries and remove broken stray ZWSP inside syllables
- [ ] Public API: `GetCurrentWord(string textBeforeCursor)`, `SegmentWithSpans(string text)` (returns `(Word, StartOffset, Length)` mapped back to original un-normalized indices!)
- [ ] Subscribe to `DictionaryRepository.DictionaryChanged`
- [ ] Unit tests: 500+ Khmer sentences, mixed Khmer/Latin/numbers, ZWSP round-trips, dotted-circle repair, `្ត`/`្ដ` normalization, OOV proper nouns

**Deliverable**: `KhmerNormalizer` + `KhmerSegmenter` with exact original-offset mapping and ZWSP utilities.

---

### Phase 3 — VSTO Add-in Skeleton, Safe COM & Event Hooking (2 days)

**Tasks**
- [ ] `ThisAddIn.cs`:
  - Register **`NativeDllResolver`** first (handles x86/x64/ARM64 `e_sqlite3.dll`)
  - Register **`ComMessageFilter`** (`IOleMessageFilter`) on startup to automatically retry transient `RPC_E_CALL_REJECTED` / `RPC_E_SERVERCALL_RETRYLATER` COM errors
  - **Lazy background warm-up**: return from `ThisAddIn_Startup` in < 200 ms; load 44k dictionary & bigram model asynchronously so Word startup is never delayed (and Word never auto-disables the add-in for > 1,000 ms load time!)
  - Hook `WindowSelectionChange`, `WindowActivate`, `WindowDeactivate`, `WindowBeforeRightClick`
  - **✨ Register `DocumentSafetyGuard`**: hook `DocumentBeforeSave`, `DocumentBeforePrint`, `DocumentBeforeClose` to cleanly remove temporary spellcheck underlines/highlights before save/print and optionally restore after
  - Implement **`UndoScope`** wrapper (`Application.UndoRecord.StartCustomRecord` / `EndCustomRecord`) + `TrackRevisions` detector
  - Implement **`OfficeThemeService`**: read Office UI theme (`Colorful`, `Dark Gray`, `Black`, `White`, `Use System`) and high-contrast flags; broadcast theme changes to popup & task panes
- [ ] `KhmerInputMonitor`: read last ~60 chars on UI thread (`Selection.Range`), debounce 150–250 ms, run segmentation + suggestion lookup via `Task.Run`, skip non-Khmer / non-IP selections / read-only protected views
- [ ] `IInputSource` abstraction for unit testing without Word
- [ ] Register keyboard shortcuts + bilingual Ribbon (`Ribbon.xml` + `Ribbon.cs`):
  - `Ctrl+Shift+K` / `Alt+Down` → open suggestion badge popup at cursor
  - `F7` → run full-document Khmer spell check
  - `Ctrl+Shift+D` → toggle Dictionary task pane
  - `Ctrl+Shift+T` → toggle KhmerOS transliteration mode
  - `Ctrl+Shift+W` → ✨ Insert/Clean ZWSP word-wrap on selection
  - `Escape` → dismiss popup

**Deliverable**: Fast-booting (< 200 ms startup), crash-resilient VSTO add-in with COM retry filter, theme sync, and save/print safety guards.

---

### Phase 4 — Suggestion Badge Popup UI (3–5 days)

> **Core UX**: Horizontal badge row appears **directly above the cursor text** with ranked Khmer suggestions. Click or `Enter` inserts; `Tab`/`→` navigates; `Escape` dismisses. **Never steals focus** from Word and adapts to **Office Dark/Light Theme** and **Per-Monitor HiDPI**.

#### 4.0 Visual Layout

```
         ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐
         │កកូរ │ │កករ  │ │កកូរ៉ │ │កកូរ៍ │ │កកូរ័ │   ← badge row (above cursor)
         └──────┘ └──────┘ └──────┘ └──────┘ └──────┘
              ▲
              │ 8 px gap (DPI-scaled)
         ┌────────────────┐
         │ កកូរ│           ← text user is typing (cursor at end)
         └────────────────┘
```

#### 4.1 Badge Popup Tasks
- [ ] Implement `SuggestionBadgePopup : Form` (WinForms):
  - Borderless, `TopMost`, `ShowInTaskbar = false`, subtle drop shadow (`CS_DROPSHADOW`), DPI-scaled padding
  - `FlowLayoutPanel` (horizontal, `WrapContents = false`, `AutoSize = true`)
  - Override `ShowWithoutActivation => true`
  - Override `CreateParams` to set `WS_EX_NOACTIVATE` (`0x08000000`) + `WS_EX_TOOLWINDOW` (`0x00000080`)
  - **✨ Dynamic Office Theme support**: Light (`#FFFFFF` bg, `#202020` text, `#E3F2FD` hover, `#0067C0` selected) & Dark (`#2B2B2B` bg, `#F3F3F3` text, `#3A3A3A` hover, `#4CC2FF` selected) + High Contrast (`SystemColors`)
- [ ] Implement `BadgeControl : Control`:
  - Double-buffered custom painting, DPI-scaled 6 px rounded corners (`GraphicsPath`), optional small frequency/number hint (`1`–`7`)
  - Font: `Khmer OS System` / `AgentosUI` / `Noto Sans Khmer` (11 pt, generous vertical padding so Khmer subscripts & upper vowels never clip!)
  - `Selected` property + hover tracking + `MouseDown` → `BadgeClicked`

#### 4.2 Positioning & Lifecycle Tasks (✨ Fixed in v5.0)
- [ ] Implement `CaretPositionResolver`:
  - **Primary**: `Application.ActiveWindow.GetPoint(out int left, out int top, out int width, out int height, selection.Range)` (handles Word zoom %, tables, headers/footers, multi-column layouts!)
  - **Catch `COMException`** (when range is scrolled off-screen) → hide popup or fall back to Win32 `GetGUIThreadInfo` caret rect mapped via `ClientToScreen`
  - **Per-Monitor HiDPI**: query `GetDpiForWindow(wordHwnd)` to scale gaps & badge sizes accurately on 125%/150%/200% displays
  - **Multi-Monitor Clamping**: clamp to **`Screen.FromPoint(new Point(left, top)).WorkingArea`** (never `Screen.PrimaryScreen`!)
- [ ] Position **above cursor**: `y = top - popupHeight - scaledGap`
- [ ] **Fallback below cursor** if `y < workingArea.Top`: `y = top + height + scaledGap`
- [ ] Hide immediately on: selection change, scroll, window move/resize, document switch, `Escape`, Word window deactivation, empty suggestions, or word insertion

#### 4.3 Keyboard Navigation Tasks
- [ ] Capture navigation keys cleanly without stealing focus (only active while popup is visible!):
  - `Tab` / `→` → select next badge (wrap around)
  - `Shift+Tab` / `←` → select previous badge (wrap around)
  - `Enter` → insert selected badge
  - ✨ `1`–`7` (optional with `Alt+1..7` or number quick-pick toggle) → instant insert
  - `Escape` → dismiss popup
- [ ] Use process-local thread hook (`WH_KEYBOARD` on Word's UI thread — safer & cleaner than global `WH_KEYBOARD_LL`, avoids antivirus false positives!) and swallow handled nav keys only while popup is visible

#### 4.4 Insertion Logic & Suggestion Engine Integration
- [ ] `KhmerInputMonitor.InsertSuggestion(string word)`:
  - Wrap in `UndoScope("Khmer Suggestion")` so `Ctrl+Z` cleanly reverts to what the user typed
  - Replace exact segmented range via `Range.Text = word` (safer than `TypeText` + Backspace because Khmer clusters have variable UTF-16 lengths!)
  - Record acceptance in `AdaptiveDictionary.RecordAccepted(word)`
  - Hide popup
- [ ] Pass `previousWord` to `SuggestionEngine` for combined score: `prefix/SymSpell score × bigram probability × adaptive frequency boost`
- [ ] Max 5–7 visible badges + optional `‹`/`›` overflow buttons

#### 4.5 Unit & UI Tests
- [ ] `SuggestionBadgePopupTests`: layout, above/below flip, multi-monitor clamp, DPI scaling, `WS_EX_NOACTIVATE` flag, Dark/Light theme painting, keyboard nav, click insert, Escape dismiss

**Deliverable**: HiDPI, Dark-Mode-aware horizontal suggestion badges above cursor with zero focus stealing and clean `Ctrl+Z` undo.

---

### Phase 5 — Khmer Lunar Calendar Port & Official Date Inserter (3–4 days)

**Tasks**
- [ ] Port `momentkh` v3.0.3 core algorithms into `KhmerProofing.Core/Calendar/KhmerLunarCalendar.cs`:
  - Constants & enums (`MoonPhase`, `KhmerMonth`, `AnimalYear`, `Sak`, `KhmerDayOfWeek`)
  - `ToJdn`, `FromGregorian`, `FromKhmer`, `GetKhmerNewYear`, `Format`
  - Leap month (`បឋមាសាឍ` / `ទុតិយាសាឍ`) and leap day (`អធិកវារៈ`)
- [ ] Cross-validate against `Netnet78/KhmerCalendar` + 1,500+ official `momentkh` test vectors (covering years 1900–2100)
- [ ] **✨ `OfficialHeaderBuilder` + `KhmerDateDialog.xaml`**:
  - Ribbon button **"Insert Khmer Date"** → insert today's or picked date in official Cambodian format (`ថ្ងៃព្រហស្បតិ៍ ៧រោច ខែបុស្ស ឆ្នាំមមី អដ្ឋស័ក ព.ស.២៥៧០` + `ត្រូវនឹងថ្ងៃទី... ខែ... ឆ្នាំ...`)
  - **✨ One-Click Official Cambodian Document Header**: insert centered formal header (`ព្រះរាជាណាចក្រកម្ពុជា` / `ជាតិ សាសនា ព្រះមហាក្សត្រ` + centered **`Tacteing.ttf`** ornament) formatted with `Khmer OS Muol Light` (already bundled in Unifonts!)

**Deliverable**: Verified `KhmerLunarCalendar` + one-click formal Khmer date & official document header tools.

---

### Phase 6 — Dictionary Management UI (3–5 days)

**Tasks**
- [ ] Ribbon button **"Khmer Dictionary"** toggles WPF Custom Task Pane (`ElementHost`, themed via `OfficeThemeService`)
- [ ] Virtualized `DataGrid` (`VirtualizingPanel.IsVirtualizing="True"`, `VirtualizationMode="Recycling"`) — smooth 60 fps scroll over 44k+ rows
- [ ] `DictionaryViewModel` (MVVM via `CommunityToolkit.Mvvm`): debounced live search (< 150 ms), filter by source (Base / User / Document / Ignored / Deleted), add/edit/delete, reset overrides
- [ ] `EntryEditorDialog`: Khmer canonical order validation preview (warns if user types invalid Coeng order!), duplicate warning, POS & definition fields
- [ ] Import/Export CSV (UTF-8 BOM, supports RAC 2022 CSV schema + plain word-per-line `.txt`)
- [ ] **Document Dictionary tab**: toggle "Use document dictionary", add/remove terms isolated to current document (e.g., legal/medical/project proper nouns)
- [ ] **Adaptive frequency column**: view accepted/ignored counts and reset learned stats
- [ ] Live sync: `DictionaryChanged` atomically refreshes `SuggestionEngine`, `KhmerSegmenter`, and `RealTimeUnderline`

**Deliverable**: Full CRUD Dictionary Task Pane inside Word with document-level isolation and live engine sync.

---

### Phase 7 — Full-Document Spell Check Scan (4–5 days)

**Tasks**
- [ ] **7.1 Story Enumeration (`StoryEnumerator`)**:
  - Walk all Word stories: `wdMainTextStory`, `wdFootnotesStory`, `wdEndnotesStory`, `wdCommentsStory`, `wdTextFrameStory`, `wdPrimaryHeaderStory`, `wdFirstPageHeaderStory`, `wdEvenPagesHeaderStory`, `wdPrimaryFooterStory`, `wdFirstPageFooterStory`, `wdEvenPagesFooterStory`
  - Follow `NextStoryRange` with visited-range guard
  - Handle password-protected / read-only / protected-view documents gracefully
- [ ] **7.2 Safe Chunked Extraction (`TextExtractor`)**:
  - Extract chunks of 2,000–5,000 chars on Word's UI thread in **< 15 ms time slices** (never call Word COM from a worker STA thread!)
  - Skip Word field codes (`wdFieldType` — TOC, page numbers, hyperlinks, citations) so field syntax never creates false misspellings
  - Treat table cell markers (`\u0007`), `\r`, `\v`, `\f` as hard word boundaries
  - Preserve exact `normalizedIndex → wordRangeOffset` map
  - Pre-filter chunks containing Khmer Unicode (`U+1780–U+17FF`, `U+19E0–U+19FF`)
- [ ] **7.3 Parallel Pure-C# Analysis**:
  - Send extracted text chunks to **`Task.Run`** thread pool for `KhmerNormalizer` + `KhmerSegmenter` + `SpellingChecker` + `SymSpellIndex` suggestions + optional `GrammarChecker`
  - Support `CancellationToken` and report progress (`IProgress<ScanProgress>`) to `ScanProgressDialog` (WPF)
- [ ] **7.4 Non-Destructive Default + Optional Safe Highlighting**:
  - **Default**: populate `ReviewTaskPane` with `Misspelling` entries (`Word`, `RangeStart`, `RangeEnd`, `StoryType`, `PageNumber`, `Suggestions`, `Context`, `IssueKind`) **without mutating the document**!
  - **Optional "Highlight All in Document"**: stores original highlight colors, wraps in `UndoScope`, and registers with `DocumentSafetyGuard` so `Ctrl+S` / `Ctrl+P` strips temporary highlights automatically

**Deliverable**: Fast (< 20 s for 100 pages), non-freezing full-document scanner covering all stories without corrupting `.docx` files.

---

### Phase 8 — Review Task Pane & Fix Workflow (3–4 days)

**Tasks**
- [ ] `ReviewTaskPane.xaml` (WPF, themed for Office Dark/Light):
  - Summary header: issue counts (Spelling / Orthography / Grammar), scanned pages, **Re-scan**, **Clear Highlights**, **Batch Replace**, **Export Report**
  - Filterable list: Word, Issue Type, Page/Story, Context snippet, Top Suggestions
  - Action bar: **Go To**, **Replace**, **Replace All**, **Add to Dictionary**, **Add to Doc Dict**, **Ignore**, **Ignore All**
- [ ] **Range Drift Safety**: before replacing any `Misspelling`, verify the current text at `(StoryType, RangeStart, RangeEnd)` still matches `Misspelling.Word` (if the user edited earlier text, dynamically re-locate nearby or prompt re-scan so wrong text is never overwritten!)
- [ ] Wrap **Replace All** and **Batch Replace** in a single `UndoScope` (one `Ctrl+Z` undoes the entire batch!)
- [ ] Keyboard navigation (`F3` / `Shift+F3` for Next/Previous issue) + live `AdaptiveDictionary` feedback

**Deliverable**: Safe, drift-proof Review Task Pane with single-click fixes, batch replace, and single-step undo.

---

### Phase 9 — Safe Real-Time Wavy Underline & Context Menu (3–5 days)

**Tasks**
- [ ] **Word Built-In Proofing Coordination**:
  - Offer on first-run to disable Word's built-in spelling check on Khmer text (or set `Range.NoProofing = 1` for Khmer runs) with user consent and an easy toggle to revert
- [ ] **Safe Real-Time Underline (`RealTimeUnderline`)**:
  - Debounced 400–500 ms after cursor moves past a completed Khmer word/clause
  - Run `SpellingChecker` + `GrammarChecker` on background `Task.Run`
  - Only apply `Range.Font.Underline = wdUnderlineWavy` (`wdColorRed` spelling / `wdColorOrange` grammar) when `Document.TrackRevisions == false` (when Track Changes is ON, show issues cleanly in the Review Pane instead of creating fake tracked formatting revisions!)
  - Track applied ranges + original underline states in memory; **`DocumentSafetyGuard`** strips all temporary underlines cleanly before `Save`, `Print`, or `Close` (and restores after `Save`/`Print`)
- [ ] **Right-Click Context Menu (`WindowBeforeRightClick`)**:
  - When user right-clicks an underlined Khmer word, show top suggestions + **"Fix Unicode/Coeng Order"** + **"Add to Dictionary"** + **"Add to Document Dictionary"** + **"Ignore"**

**Deliverable**: Native-feeling red/orange wavy underline with context menu fixes and zero risk of leaking underlines into saved or printed documents.

---

### Phase 10 — Khmer Grammar, Orthography & Style Checker (5–7 days)

**Tasks**
- [ ] Build rule-based `GrammarChecker` in `KhmerProofing.Core` with 10+ practical Cambodian writing rules:
  1. **Duplicate consecutive words**: e.g. `ខ្ញុំ ខ្ញុំ`, `និង និង`
  2. **✨ Invalid Coeng / Dotted-Circle sequences**: wrong vowel/subscript order, double vowels, `្ត` vs `្ដ` mismatch against dictionary
  3. **✨ Split vs Precomposed vowel errors**: e.g. `េ` + `ា` typed separately instead of `ោ` (`U+17C4`)
  4. **Mixed numerals in same paragraph**: Arabic `123` mixed with Khmer `១២៣`
  5. **Mixed script inside single token**: accidental Latin character glued to Khmer word
  6. **Repeated Khmer punctuation**: `។។`, `ៗៗ`, `៕៕`
  7. **Spacing around `ៗ` (Lek To) and `។` (Khan)**: inconsistent spaces before/after repetition sign and full stop
  8. **✨ Unbroken long Khmer runs (> 40 chars without space/ZWSP)**: warns that Word will wrap awkwardly and offers 1-click ZWSP insertion
  9. **Commonly confused formal Khmer word pairs** (configurable confusion list, e.g., `និង` vs `នឹង`, `ដែរ` vs `ដែល`, `បាន` vs `បាទ`)
  10. **Inconsistent Khmer font family** within body paragraphs (optional style check)
- [ ] Integrate into **Grammar tab** in `ReviewTaskPane` with one-click fix & "Fix All Orthography Issues" button

**Deliverable**: Practical Khmer orthography + grammar checker catching the exact issues Cambodian Word users hit daily.

---

### Phase 11 — Khmer Number, Date & ✨ Everyday Khmer Power Utilities (4–5 days)

#### 11A — Number & Date Normalization
- [ ] `NumberNormalizer.ToKhmerDigits(string)` (`123` → `១២៣`) & `ToArabicDigits(string)` (`១២៣` → `123`)
- [ ] **✨ `NumberNormalizer.ToKhmerWords(decimal amount, string currency = null)`**:
  - Converts numbers to formal Khmer text for contracts, receipts, and government letters (e.g., `12,500` → `មួយម៉ឺនពីរពាន់ប្រាំរយ`, `$150.50` → `មួយរយហាសិបដុល្លារ និងហាសិបសេន`)
  - Ribbon button **"Number → Khmer Words"** on selected number!
- [ ] Date pattern scanner: detect `YYYY-MM-DD` / `DD/MM/YYYY` and offer conversion to Khmer solar or lunar format via `KhmerLunarCalendar`

#### 11B — ✨ High-Impact Khmer Word Utilities (Recommended in v5.0)
- [ ] **Auto-ZWSP Word-Wrap Fixer (`Ribbon → Fix Word Wrap`)**:
  - Segments selection or whole document via `KhmerSegmenter` and inserts invisible `\u200B` (ZWSP) at valid word boundaries (with **Clean Stray ZWSP** option to remove broken ZWSP inside syllables)
  - Wrapped in single `UndoScope`
- [ ] **Dotted-Circle & Unicode Order Repair (`Ribbon → Fix Khmer Unicode`)**:
  - Scans document with `KhmerNormalizer` and repairs all out-of-order vowels/Coengs/split-vowels in one click with summary report
- [ ] **Legacy Font → Khmer Unicode Converter (`LegacyFontConverter` + `LegacyConvertDialog`)**:
  - Detects runs formatted with legacy non-Unicode Khmer fonts (`Limon*`, `ABC*`, `Baidok*`, `Fk*`)
  - Converts character codes to canonical Khmer Unicode and remaps font to user's chosen Unifonts font (`Khmer OS Siemreap`, `Khmer OS Battambang`, `Khmer OS Muol Light`, `AgentosUI`) while preserving bold, italic, size, color, and table layout
- [ ] **✨ Unifonts Font Quick-Styles Ribbon Group**:
  - 1-click official Cambodian typography presets using Unifonts' bundled fonts (Heading: `Khmer OS Muol Light 12–14pt`, Body: `Khmer OS Siemreap / Battambang 11pt`, Line Spacing `1.35×–1.5×` so stacked Coeng subscripts never clip!)

**Deliverable**: A killer Cambodian productivity toolkit inside Word — valuable even when users aren't actively running spell check.

---

### Phase 12 — KhmerOS Transliteration Mode (5–7 days)

**Tasks**
- [ ] Bundle `romanization_table.tsv` (~5k+ entries mapped to Khmer Unicode with priority weights)
- [ ] Implement `Transliterator` in `KhmerProofing.Core`: phonetic syllable parser + table lookup + `AdaptiveDictionary` preference ranking
- [ ] Toggle via Ribbon button **"KhmerOS Mode"** or `Ctrl+Shift+T` (with visual status indicator in Word status bar)
- [ ] When enabled, typing Latin text (`soksabay`, `korkor`) displays live Khmer candidates in the **Suggestion Badge Popup** (Phase 4); `Space`/`Tab`/`Enter` commits, `Escape` keeps raw Latin

**Deliverable**: Toggleable romanized-to-Khmer input mode powered by the same badge popup UI.

---

### Phase 13 — Offline-First Bundling & Unifonts Installer Integration (2–3 days)

**Tasks**
- [ ] Bundle compressed base dictionary + `bigram_model.bin` + `romanization_table.tsv` locally (zero internet required)
- [ ] **✨ Integrate into existing Unifonts pipeline**:
  - Extend [`build.ps1`](file:///C:/Users/agent/Desktop/Unifonts/build.ps1) to build `KhmerProofing.Core` + `KhmerWordAddIn` alongside `Window11FontChanger`
  - Extend [`install_script.iss`](file:///C:/Users/agent/Desktop/Unifonts/install_script.iss) with an optional Inno Setup `[Components]` checkbox: **"Khmer Spell Checker & Toolkit for Microsoft Word"** (auto-checks if Word is installed, registers VSTO manifest under `HKCU\Software\Microsoft\Office\Word\Addins\Unifonts.KhmerWordAddIn` with `LoadBehavior=3`, and cleanly unregisters on uninstall!)
  - Bundle VSTO Runtime prerequisite check (`vstor_redist.exe` if missing)
- [ ] Optional silent version check against GitHub Releases (respects offline mode)

**Deliverable**: Seamless one-click installation via Unifonts Universal Installer — fonts + keyboard layout + WinUI 3 font manager + Word Add-in in one package.

---

### Phase 14 — Keyboard Shortcuts & Accessibility (1–2 days)

**Tasks**
- [ ] Verify all shortcuts (`Ctrl+Shift+K`, `Alt+Down`, `F7`, `Ctrl+Shift+D`, `Ctrl+Shift+T`, `Ctrl+Shift+W`, `F3`/`Shift+F3`, `Escape`)
- [ ] Full UI Automation (`AutomationProperties.Name`, `AutomationProperties.HelpText`, `LiveSetting` announcements for badge count & scan results)
- [ ] Test keyboard-only workflow and screen reader announcements with **NVDA**
- [ ] Verify **Windows High Contrast** themes + **200% DPI scaling** in badge popup & task panes

**Deliverable**: Accessible, keyboard-first, HiDPI-clean UI.

---

### Phase 15 — OneDrive / Cross-Device Sync & Unifonts Shared Store (2–3 days)

**Tasks**
- [ ] Store user SQLite databases in `%LOCALAPPDATA%\Unifonts\KhmerProofing\` by default (shared cleanly with the **Unifonts WinUI 3 app**!)
- [ ] Optional OneDrive sync: detect `%OneDrive%`, export/sync lightweight **JSON delta log** (never sync raw open SQLite `.db` files directly via OneDrive — syncing live SQLite files causes `SQLITE_CORRUPT` conflicts! Instead, sync append-only `user_dict_sync.json` with `ModifiedAt` timestamps and merge into local SQLite!)
- [ ] Conflict dialog when two machines edit the same word simultaneously
- [ ] Manual Backup / Restore (single `.json` bundle: user words + ignore list + adaptive stats)

**Deliverable**: Corruption-free OneDrive sync + shared local store between Word Add-in and Unifonts app.

---

### Phase 16 — Opt-In Telemetry (2–3 days)

**Tasks**
- [ ] `TelemetryConsentDialog` (strictly **opt-in**, default OFF, clear Khmer + English explanation)
- [ ] Local-first JSONL store (`telemetry_local.jsonl`); no document text, no filenames, no PII — only anonymous counts (acceptance rate, rule hit counts, crash stack hashes)
- [ ] Personal stats card in settings ("Accepted 87% of suggestions • Fixed 342 Coeng errors")

**Deliverable**: Privacy-respecting opt-in telemetry + local personal productivity stats.

---

### Phase 17 — Export Review Report (1–2 days)

**Tasks**
- [ ] `ReportExportDialog`: export **HTML** (self-contained with embedded CSS + Khmer font fallback, zero external dependencies) and **PDF** (via Word's own `Document.ExportAsFixedFormat` or `QuestPDF` / `PdfSharp` — **tip**: Word itself has native Khmer-shaping PDF export, whereas `PdfSharp` lacks OpenType Khmer HarfBuzz shaping and will render Khmer broken! Use **HTML-to-Word-PDF** or **WebView2/Chromium print-to-PDF** or **QuestPDF (Skia/HarfBuzz)** so Khmer subscripts render 100% accurately!)
- [ ] Report includes: summary KPIs, spelling issues, orthography/Coeng fixes, grammar issues, and page/context table

**Deliverable**: Properly shaped Khmer PDF & HTML review reports.

---

### Phase 18 — Multi-Language Support (5–7 days)

**Tasks**
- [ ] Per-paragraph script/language detection (Khmer / English / French)
- [ ] Skip English/French paragraphs for Khmer rules (let Word's native English/French proofing handle them cleanly!)
- [ ] Full UI localization via `.resx` resource files: **Khmer (default)**, **English**, **French** (matching Unifonts' instant bilingual switch)

**Deliverable**: Mixed-language document awareness + trilingual UI.

---

### Phase 19 — Khmer OCR Integration (7–10 days)

**Tasks**
- [ ] Bundle/download optional **Tesseract 5 LSTM** with `khm.traineddata` (keep optional/on-demand download so base installer stays lean!)
- [ ] Ribbon button **"OCR Image → Khmer Text"**: select image file or embedded Word inline picture → preprocess (deskew/binarize) → Tesseract OCR → run `KhmerNormalizer` + `SpellingChecker` → show confidence preview & insert cleanly into Word
- [ ] Batch OCR for scanned multi-page documents

**Deliverable**: Offline Khmer OCR pipeline with post-OCR spell-check cleanup.

---

### Phase 20 — Distribution Channels & Future Office.js / AppSource Bridge (3–4 days)

**Tasks**
- [ ] **VSTO Channels (Windows Desktop Word)**:
  - **Unifonts Universal Installer** (Inno Setup 6 — primary channel)
  - **Standalone ClickOnce** (per-user auto-updating)
  - **Enterprise MSI** (WiX Toolset, silent `/qn` install + GPO templates for ministries/universities/enterprises)
  - **Code signing** (EV / Trusted Signing certificate so SmartScreen & Office Trust Center trust the add-in without warnings)
- [ ] **✨ Future Microsoft AppSource Channel (Office.js Web + macOS)**:
  - Because AppSource only accepts **Office Web Add-ins (Office.js)** and NOT VSTO, plan a thin Office.js Task Pane shell backed by `KhmerProofing.Core` (compiled to WebAssembly via `.NET WASM` or lightweight cloud API) in v3.0
- [ ] Complete formal license clearance for RAC dictionary before any commercial bundling; publish Khmer + English Privacy Policy & EULA

**Deliverable**: Trusted, signed VSTO distribution (Inno Setup + ClickOnce + MSI) + clear architectural runway to AppSource/Mac/Web.

---

### Phase 21 — Onboarding, Templates & Documentation (2–3 days)

**Tasks**
- [ ] First-run 3-step **Onboarding Wizard** (Khmer + English): (1) Enable/configure Khmer proofing, (2) Try live Suggestion Badges, (3) Choose default Khmer document font (`Khmer OS Siemreap` / `Battambang` / `AgentosUI`)
- [ ] Ribbon tooltips + F1 help pane + 2-minute Khmer/English walkthrough videos
- [ ] Built-in Khmer typing reference link (already bundled in Unifonts: `How_to_type_Khmer_Unicode.ver1.1km.pdf` & `khmermackey.png`!)

**Deliverable**: Frictionless onboarding for Cambodian non-technical office users.

---

### Phase 22 — Testing, Performance Benchmarks & CI/CD (4–5 days)

**Tasks**
- [ ] **Automated GitHub Actions CI**:
  - Build `KhmerProofing.Core` + run all unit & `BenchmarkDotNet` regression tests on every PR (zero Office dependency)
  - Build `KhmerWordAddIn` on `windows-latest` runner and attach artifacts to releases alongside Unifonts
- [ ] **Performance Budgets (enforced via benchmarks)**:
  - `ThisAddIn_Startup` blocking time: **< 200 ms** (async warm-up < 1.5 s)
  - Keystroke segmentation + suggestion lookup: **< 25 ms** (after 150 ms debounce)
  - Badge popup show/hide: **< 50 ms**
  - 100-page Khmer doc scan: **< 20 s**
  - Peak added memory: **< 150 MB**
  - DataGrid 44k rows: **60 fps**, search filter **< 150 ms**
- [ ] **Critical Edge-Case Verification Matrix**:
  - Word 2016 / 2019 / 365 on **32-bit, 64-bit, and ARM64 Windows**
  - Multi-monitor with mixed DPI (e.g., 150% laptop + 100% external monitor)
  - Office Dark Mode / Black Theme / Windows High Contrast
  - Track Changes ON + Comments + Tables with merged cells + Footnotes + Text boxes + Field codes (TOC/Citations)
  - `Ctrl+S` / `Ctrl+P` while temporary highlights or wavy underlines are active (verify saved `.docx` & printed PDF have **zero** leaked red underlines or yellow highlights!)
  - `Ctrl+Z` after suggestion insert, Replace All, Auto-ZWSP, and Limon→Unicode conversion
  - Protected View / Read-Only / Password-Protected documents
  - SQLite busy/corruption recovery & OneDrive JSON conflict merge

**Deliverable**: Verified, benchmarked release build + automated CI/CD + sign-off test report.

---

## 5. Key Technical Decisions & Rationale (Updated v5.0)

| Decision | Choice | Rationale |
|----------|--------|-----------|
| **✨ Solution split** | `KhmerProofing.Core` (`netstandard2.0`) + `KhmerWordAddIn` (`.NET 4.8`) | Enables Office-free CI unit tests, code sharing with Unifonts WinUI 3 (`.NET 10`), and future Office.js/WASM |
| **✨ Spelling lookup** | Prefix Trie + **SymSpell + Khmer Confusion Matrix** on grapheme clusters | Prefix search fails mid-word/Coeng typos; SymSpell + Khmer confusion matrix fixes `្ត`/`្ដ` and vowel typos in < 2 ms |
| **✨ COM threading** | UI-thread text slice (< 15 ms) + `Task.Run` CPU + `IOleMessageFilter` | Word COM is single-threaded STA; secondary STA threads cause slower cross-apartment marshaling & `RPC_E_CALL_REJECTED` |
| **✨ Cursor coordinates** | `ActiveWindow.GetPoint(...)` + `GetDpiForWindow` + `Screen.FromPoint` | Works accurately with Word zoom, headers/footers, tables, HiDPI scaling, and multi-monitor setups |
| **✨ Document safety** | Non-destructive Review Mode default + `UndoRecord` + `BeforeSave`/`BeforePrint` guard | Prevents dirty `.docx` files, Undo stack pollution, fake Track Changes, and leaked underlines in PDFs |
| **✨ PDF report engine** | HTML → Word `ExportAsFixedFormat` or QuestPDF (HarfBuzz) — **NOT PdfSharp** | `PdfSharp` does not perform OpenType Khmer shaping (subscripts/vowels render broken); HarfBuzz/Word renders Khmer cleanly |
| **✨ OneDrive sync** | Sync append-only JSON deltas, merge into local SQLite (WAL) | Directly syncing open SQLite files in OneDrive causes database corruption & conflicted copies |
| **✨ Dictionary license** | Open-licensed base dictionary default + optional RAC CSV import | Eliminates legal blocker from RAC 2022 research-only license while preserving user flexibility |
| **✨ Distribution** | Unifonts Inno Setup 6 + ClickOnce + MSI (VSTO); Office.js later for AppSource | AppSource rejects VSTO; Unifonts already has a universal Inno Setup installer & CI pipeline |
| **✨ Keyboard hook** | Process-local `WH_KEYBOARD` (active only while popup visible) | Avoids system-wide `WH_KEYBOARD_LL` latency and antivirus false-positive flags |
| **✨ Theming** | Dynamic Office UI Theme + High Contrast sync | Matches Word Dark/Black/Colorful themes instead of jarring hardcoded white |

---

## 6. High-Impact Recommendations Added in v5.0 (Summary)

If you want this add-in to stand out immediately for Cambodian Word users, prioritize these **7 high-ROI additions**:

1. **Auto-ZWSP (`\u200B`) Word-Wrap Fixer** — Solves the #1 daily frustration of typing Khmer in Word (words breaking mid-syllable at line ends). Reuses the Viterbi segmenter you're already building!
2. **Dotted-Circle & Coeng (`្ត`/`្ដ`) Auto-Fixer** — Automatically repairs visually identical `Coeng Ta` vs `Coeng Da` typos and out-of-order vowels/subscripts across a whole document in one click.
3. **Legacy Limon / ABC / Baidok → Unicode Converter** — Instant value for ministries, schools, and offices migrating older Cambodian Word documents, preserving tables and formatting.
4. **Official Khmer Date + Header Inserter (`Tacteing.ttf` + `Khmer OS Muol Light`)** — Leverages your `momentkh` port and the fonts Unifonts *already* bundles to generate formal Cambodian letterheads in 1 click.
5. **Numbers → Khmer Words Converter** — Huge time-saver for contracts, invoices, and official financial documents (`12,500` → `មួយម៉ឺនពីរពាន់ប្រាំរយ`).
6. **Deep Unifonts Suite Integration** — Bundle the Word Add-in inside `install_script.iss` (optional checkbox), share the `%LOCALAPPDATA%\Unifonts\KhmerProofing\` user dictionary with the WinUI 3 app, and reuse the 70+ fonts + keyboard guide already in this repo.
7. **Non-Destructive Document Safety + Real COM/HiDPI Engineering** — `ActiveWindow.GetPoint`, `IOleMessageFilter`, `UndoRecord`, `BeforeSave`/`BeforePrint` marker cleanup, and HarfBuzz/Word-based PDF export prevent the top 5 bugs that kill real-world VSTO add-ins.

---

## 7. Open Questions to Confirm Before Phase 0

1. **Target Office scope for v1.0**: Focus on **Microsoft Word only** for v1.0 (recommended), then add Excel/PowerPoint later?
2. **Base dictionary for v1.0**: Ship an **open-licensed Khmer dictionary** out of the box + allow one-click **RAC 2022 CSV import**, or are you obtaining a commercial license from RAC first?
3. **Packaging with Unifonts**: Bundle the Word Add-in directly into **`Unifonts` v6.0 (`install_script.iss`)** as an optional component, or ship it as a standalone installer first (or both)?
4. **Real-time underline default**: Start with **Non-Destructive Review Pane + Live Suggestion Badges** by default and make **Real-Time Wavy Underline** an opt-in toggle (safest for Track Changes & large docs), or enable underline by default?
5. **Wave 1 MVP priority**: Would you like to include **Auto-ZWSP Word-Wrap Fixer** and **Dotted-Circle/Coeng Auto-Fixer** in Wave 1 (adds ~2 days, huge immediate user value)?
6. **Monetization / Licensing**: Free & open-source (part of Unifonts), freemium, or commercial?

---

*Last updated: 2026-12-31*
*Version: 5.0 (Release Waves, VSTO COM/HiDPI/Safety Fixes, Khmer Power Utilities & Unifonts Suite Integration)*
