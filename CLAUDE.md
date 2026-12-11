# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

CS-Movimiento de Granos is a grain movement management system for a grain-conditioning / oil-crushing plant in Argentina (entries, exits, 1116 A/B/RT forms, contracts, settlements, MinAgri reports). Code, identifiers, comments and UI text are in Spanish; keep new code in Spanish to match.

The repo holds several loosely related parts that share one SQL Server database (`CSMovimientoGranos`):

- **`VB Project/`**: the main desktop application, VB6 (`CSMovimientoGranos.vbp`). Uses ADO, Crystal Reports 11.5, ComponentOne TrueDBGrid and other ActiveX controls. It can only be built and run in the VB6 IDE on Windows, so it cannot be built from the CLI here. DB connection and report path come from `CSMovimientoGranos.ini`.
- **`Importador de cartas de porte/`**: a C# WinForms tool (.NET Framework 4.8, `packages.config`) that imports electronic waybills (CPE, "cartas de porte electrónicas") from AFIP PDFs into the `Movimiento_Cereal` table.
- **`SQL Scripts/`**: schema (`Database.sql`, UTF-16), stored procedures (`usp_*`), functions and ad-hoc queries. The other scripts are ISO-8859-1 with CRLF line endings, so keep that encoding when editing them.
- **`Reports/`**: Crystal Reports `.rpt` files (binary) used by the VB6 app. `@SEL` / `@KEY` suffixes in names are a convention of the VB6 report framework.
- **`Documents/Cartas de porte/`**: sample CPE PDFs, named by the parser version that handles them. Use them as reference input when changing a parser.

## External dependencies outside the repo

Both projects compile shared framework code from **sibling repositories**, which must be checked out next to this repo (`c:\Data\Cardoner Sistemas\`):
- C# importer: links files from `..\..\framework-csharp\` (namespace `CardonerSistemas`: `Database.Ado.SqlServer`, `Encrypt.StringCipher`, `My`, etc.).
- VB6 app: references `..\..\framework-vb6\` (`CSM_*` modules, `CSC_*` classes, `CSF_*` forms).

Changes to those shared files affect other Cardoner Sistemas projects.

## Building the C# importer

There are no automated tests and no linter. Build from a VS Developer prompt:

```
nuget restore "Importador de cartas de porte\CS-Importador de cartas de porte.csproj" -PackagesDirectory "Importador de cartas de porte\packages"
msbuild "Importador de cartas de porte\CS-Importador de cartas de porte.csproj" /p:Configuration=Debug
```

The solution file is `CS-Importador de cartas de porte.slnx`. New `.cs` files must be added explicitly to the `.csproj` (old-style, non-SDK project).

Runtime config lives in `App.config` `applicationSettings`: DB server and credentials (the password is encrypted with `StringCipher`; the key is in `Program.cs`), the local consignee CUIT and entity ID, the importing user ID, and the two plant numbers (`NumeroPlantaAceitera`, `NumeroPlantaAcondicionador`).

## Importer architecture

The flow for each PDF (`cpe-?????-???????*.pdf`; a `*anulada.pdf` suffix marks a cancelled CPE) is:

1. **`CartaDePorteProcesador.Procesar`** reads only the **first page** with iTextSharp (`LocationTextExtractionStrategy`).
2. **Format detection** (`ProcesarTexto`) picks a parser by testing marker strings from `Sistema/Constantes.cs` against the extracted text. AFIP has changed the CPE PDF layout several times, so there is one parser per layout: `Parsers/ParserV1`…`ParserV7`, all implementing `IParser`. The detection is a nested `if` tree in which the order matters (for example, V7 is detected inside the V4 branch by `"Grano / especie: Tipo:"`).
3. **The parser** fills a `CartaDePorte` DTO by locating label prefixes (constants at the top of each parser) and slicing text with the helpers in `CommonFunctions` (`ObtenerValor`, `ObtenerTextoEntreDelimitadores`, …). It also decides `EsEntrada` / `EsSalida` by comparing the origin and destination plant numbers with the configured plants. A single CPE can be both.
4. **Conversion** (`ConvertirDatosAObjetoDestino*`, per PDF section A–G) maps the DTO into `Database.MovimientoCereal`, resolving or creating `Entidad` records by CUIT, looking up `Cereal`, `Cosecha` and `Entidad_OrigenDestino` by ONCCA codes.
5. **Upsert** (`VerificarSiExisteCartaCompararDatosYActualizar`) looks up an existing record by CTG plus type (E/S), compares field by field with `VerificarValores`, and calls `usp_Movimiento_Cereal_Add` or `_Update` only when something changed.

All DB access goes through stored procedures via `CardonerSistemas.Database.Ado.SqlServer`. Each `Database/X.cs` (a POCO) has a matching `Database/XMetodos.cs` (static data access).

### Supporting a new CPE layout

This is the most common change. The usual pattern, as in the commits that added V6 and V7:

1. Copy the latest parser into a new `ParserVn.cs` and adjust its prefix constants and section parsing.
2. Add a distinguishing marker constant in `Constantes.cs` and a branch in `CartaDePorteProcesador.ProcesarTexto`, without breaking detection of the older layouts.
3. Register the file in the `.csproj`, bump the version in `Properties/AssemblyInfo.cs`, and add a sample PDF to `Documents/Cartas de porte/`.
