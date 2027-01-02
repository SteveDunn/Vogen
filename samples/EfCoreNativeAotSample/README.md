# EF Core NativeAOT Sample

Demonstrates Vogen's EF Core value converters (`Conversions.EfCoreValueConverter` and `[EfCoreConverter<T>]`) working with an EF Core NativeAOT compiled model (`dotnet ef dbcontext optimize --nativeaot`) and a SQLite database.

## Prerequisites

1. Build and pack the local Vogen package from the repository root (if you haven't already):

   ```powershell
   .\Build.ps1
   ```

2. Install the EF Core CLI tool if you want to regenerate the compiled model:

   ```powershell
   dotnet tool install --global dotnet-ef
   ```

## Step-by-step

All commands below assume your working directory is `samples\EfCoreNativeAotSample`.

### 1. (Optional) Regenerate the NativeAOT compiled model

The compiled model under `CompiledModels/` is already checked in. If you modify the entities, value objects, or `StarSystemDbContext`, regenerate it with:

```powershell
dotnet build -p:PublishAot=false
dotnet ef dbcontext optimize --nativeaot --no-build --output-dir CompiledModels --namespace EfCoreNativeAotSample.CompiledModels
```

(`-p:PublishAot=false` is needed for the design-time build because EF Core disables design-time model building when `PublishAot=true` is active.)

### 2. Run the sample (JIT)

```powershell
dotnet run
```

### 3. Publish and run as NativeAOT

```powershell
dotnet publish -r win-x64 -o .\publish-aot
.\publish-aot\EfCoreNativeAotSample.exe
```

*(On Linux/macOS, replace `win-x64` with `linux-x64` or `osx-arm64`.)*

Running the app creates (or recreates) `starsystems.db` in the current working directory, inserts a `StarSystem` row using EF Core's compiled model and Vogen's value converters, prints the stored row, and leaves `starsystems.db` on disk:

```text
Row in SQLite: Id=42, Name='Sol', SectorId=7, SectorName='Orion Arm'
Database kept at: ...\samples\EfCoreNativeAotSample\starsystems.db
```

### 4. Inspect the resulting database visually

Open the printed `starsystems.db` file with any SQLite viewer:

- **JetBrains Rider**: Drag `starsystems.db` into the **Database** tool window (or right-click the file → **Open in Database Tool Window**) and double-click the `StarSystems` table.
- **DB Browser for SQLite**: Open `starsystems.db` and switch to the **Browse Data** tab for `StarSystems`.
- **VS Code**: Open `starsystems.db` with an extension such as **SQLite Viewer**.
- **CLI (`sqlite3`)**:
  ```powershell
  sqlite3 starsystems.db "SELECT * FROM StarSystems;"
  ```

You should see a single row with native SQLite integer/text columns (`42 | Sol | 7 | Orion Arm`), confirming the Vogen value objects were converted to their underlying `uint` / `string` values.

## Notes

- For reference-type value objects wrapping a reference type (such as `string`), set `primitiveEqualityGeneration: PrimitiveEqualityGeneration.GenerateMethods` (or `Omit`) so EF Core's compiled-model null comparisons (`v == null` / `v != null`) do not hit C# operator ambiguity (`CS9342`) between `operator ==(VO?, VO?)` and `operator ==(VO?, string?)`.
