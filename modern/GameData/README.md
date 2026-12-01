# Portable scheme data

`Formats.json.gz` bundles all **78** scheme groups consumed by the portable providers (`0` unported), plus the legacy game-name map, at database **version 151** (portable schema **2**). This includes the migrated game schemes from `ArcFormats/Resources/Formats.dat` as well as the 11 `LUCA-SCRIPT` profiles (`SchemeTool/Data/SOURCE.md`). No local user game files or credentials are included; original data and licenses remain intact.

`schemes.json` records the database version, portable schema version, source SHA-256, bundled JSON SHA-256 and exact applied/excluded tag sets. The schema-2 export preserves inherited private serialized fields and avoids computed password setters.

## Reproducing the bundled files

After building the modern solution (`.NET 11`), validate and regenerate `Formats.json.gz` + `schemes.json` from a SchemeTool `Formats.json` export:

```sh
dotnet modern/GARbro.Cli/bin/Release/net11.0/garbro.dll schemes /path/to/Formats.json --json > import-report.json
python3 tools/prepare-schemes.py /path/to/Formats.json --report import-report.json
```

`tools/prepare-schemes.py` enforces schema 2, zero import failures, matching versions and complete tag accounting before updating either file. One historical stored group (`DAT/AI5WIN`) is excluded because its current provider infers index keys without a consumed scheme property (the provider itself remains compiled and registered).

## Runtime safety

The modern reader resolves scheme classes against a fixed provider allowlist and never enables `BinaryFormatter`. Importing a scheme database confirms data compatibility, not verified decryption for every game listed in the database. Users can also load a local SchemeTool `.json` / `.json.gz` export via **Help → Check for updates → Import local scheme database…** or `garbro schemes <file>`.
