# TidyFolder

`TidyFolder` is a read-only .NET 10 command-line utility for spotting files that may need manual cleanup across directory trees. It neither modifies nor deletes files; it inspects folders and reports:

- **`siblings`**: files in the same folder with matching extensions where one filename stem is a prefix of the other (useful for finding sync conflicts such as `report.txt` and `report (copy).txt`).
- **`dupes`**: files with identical content across one or more directories, identified by byte size and SHA-256 checksum.

## Synopsis

```text
TidyFolder [OPTIONS] <COMMAND>

OPTIONS:
    -h, --help    Prints help information

COMMANDS:
    siblings <directory>    Finds sibling files in the same folder whose filename stems and extensions match
    dupes <directories>     Finds duplicate files across one or more directories based on content checksum
```

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/) (`net10.0`)

## Building and Running

From the `TidyFolder` directory:

```powershell
dotnet build TidyFolder.slnx
dotnet run --project TidyFolder/TidyFolder.csproj -- --help
dotnet run --project TidyFolder/TidyFolder.csproj -- siblings "C:\Documents"
dotnet run --project TidyFolder/TidyFolder.csproj -- dupes "C:\Photos" "C:\Backups"
```

## `siblings` command

Scans a directory tree recursively and reports pairs of files in the same folder whose extensions match and where one filename stem strictly starts with the other.

```text
TidyFolder siblings <directory> [OPTIONS]
```

### Arguments and options

- `<directory>` — required path to an existing directory to search recursively. Fails validation if empty, whitespace, or if the directory does not exist.
- `-l, --logs-dir <PATH>` — optional path to an existing directory where output and error log files are written. The directory is not created automatically; validation fails if a supplied path does not exist.
- `-h, --help` — prints help information.

Examples:

```text
TidyFolder siblings "C:\Documents"
TidyFolder siblings --logs-dir "C:\Logs" "C:\Documents"
```

### Matching rules

Only files are considered; directories are excluded. Full paths are resolved with `Path.GetFullPath`.

Two distinct files are reported as a matching pair when all of the following are true:

- Both files have non-empty filename stems (`Path.GetFileNameWithoutExtension`). Files with empty stems, such as dotfiles like `.gitignore`, are ignored.
- Their parent folder paths (`Path.GetDirectoryName`) match **exactly, including case** (ordinal comparison). Files in paths differing only by case (for example `foo\readme.md` and `FOO\readme-v2.md`) are treated as being in different folders.
- Their extensions match **case-insensitively** (`StringComparer.OrdinalIgnoreCase`). Extensionless files match other extensionless files.
- One file's stem starts with the other's stem **case-insensitively**, and the two stems are **not equal** case-insensitively.

For example, `report.txt` and `Report-final.TXT` match (and are printed with the shorter stem first), while `report.txt` and `Report.txt` do not.

### Output and logging

If no matches are found, nothing is written to standard output and no log files are created (even when `--logs-dir` is supplied).

When matches are found, output begins with `# Results for: <directory>`, followed by each matching pair under its own `# <parent folder>` heading (full path of the shorter-stem file, then full path of the longer-stem file, separated by blank lines):

```text

# Results for: C:\Documents

# C:\Documents
C:\Documents\report.txt
C:\Documents\report-final.txt

```

Without `--logs-dir`, results are written to standard output.

When `--logs-dir` is supplied and matches are found:

- Results are written (in UTF-8) to `<logs-dir>\<timestamp>-siblings-<sanitized-dir>.log`, where `<timestamp>` uses local time formatted as `yyyy-MM-dd_HH.mm.ss` and `<sanitized-dir>` replaces `/`, `\`, and `:` in `<directory>` with `_`.
- An error log with the same timestamp and base name and a `.err` extension is also created.
- When the `.log` file is created successfully, results are written only to the log file and standard output receives `OK: processed <directory>`.
- If the `.log` file cannot be created, a warning is written to standard error and results fall back to standard output.
- If the `.err` file cannot be created, a warning is written to standard error.
- If an exception occurs while writing results, it is recorded in the `.err` file as `ERROR processing <directory>: <exception>` and rethrown.

During traversal, errors reading metadata for an individual file print a warning to standard error and continue; errors enumerating the root directory throw an `InvalidOperationException`.

## `dupes` command

Scans one or more directory trees recursively and finds duplicate files based on their content. Files are grouped by exact byte size first, and SHA-256 checksums are only computed for sizes shared by two or more files.

```text
TidyFolder dupes <directories> [OPTIONS]
```

### Arguments and options

- `<directories>` — one or more required paths to existing directories to search recursively. Fails validation if no directories are provided, any path is empty or whitespace, or any path does not exist (including paths pointing to files).
- `-h, --help` — prints help information.

Examples:

```text
TidyFolder dupes "C:\Photos"
TidyFolder dupes "C:\Photos" "C:\Backups"
```

### How it works

1. Walks each specified directory recursively, grouping file paths by exact byte size (`FileInfo.Length`). Empty directories are ignored.
2. Iterates size groups in ascending size order and skips any size with only one file.
3. For each remaining group, reads each file asynchronously in 80 KiB chunks (`FileShare.Read`) and computes its lowercase hexadecimal SHA-256 checksum.
4. Keeps only checksum groups containing two or more files (note: two or more 0-byte files share the same size and checksum, so they are reported as duplicates).

Warnings are written to standard error and scanning continues if a directory cannot be listed, a file's size cannot be read, or a file cannot be hashed. Cancellation (`OperationCanceledException`) is propagated.

Note that input directory paths are walked as given and are not deduplicated if the same directory or overlapping directories are passed multiple times.

### Output

If no duplicates are found, the command prints:

```text
No duplicate files found.
```

Otherwise, duplicate groups are ordered ascending by SHA-256 checksum (ordinal comparison). Each group is preceded by a blank line and a `# Checksum: <sha256>` heading, with member file paths sorted ascending (ordinal comparison):

```text

# Checksum: <sha256>
C:\Backups\photo.jpg
C:\Photos\photo.jpg
```

## Testing

The test suite in `TidyFolder.Test` uses **xUnit v3** (configured via the repository `global.json` to run on `Microsoft.Testing.Platform`), **Shouldly**, and **NSubstitute**.

Run tests from the `TidyFolder` directory:

```powershell
dotnet test TidyFolder.slnx
```

Test coverage includes:

- `TidyFolder.Test/CliTest.cs` — CLI validation, `--help` output for both commands, and end-to-end `dupes` execution across single and multiple directories.
- `TidyFolder.Test/SearchLogicTest.cs` — recursive file discovery, stem/extension/folder case-sensitivity rules, extensionless file matching, stdout output, `--logs-dir` log creation, and error log handling.
- `TidyFolder.Test/DupesLogicTest.cs` — duplicate detection, subdirectory recursion, ignoring empty directories, distinguishing same-size files with different content, multiple directories, empty output, and sorted checksum/path formatting.

## Project Structure

```text
TidyFolder/
├── TidyFolder.slnx
├── ReadMe.md
├── TidyFolder/
│   ├── Program.cs                 # Entry point (sets UTF-8 output encoding)
│   ├── TidyFolderApp.cs           # Spectre.Console.Cli app & command registration
│   ├── Siblings/
│   │   ├── Command.cs             # `siblings` command handler
│   │   ├── CommandSettings.cs     # Arguments, options, and validation
│   │   ├── DirEntry.cs            # File metadata record
│   │   └── SearchLogic.cs         # File discovery, stem matching, output, and logging
│   └── Dupes/
│       ├── Command.cs             # `dupes` command handler
│       ├── CommandSettings.cs     # Arguments and validation
│       └── DupesLogic.cs          # Size grouping, SHA-256 hashing, and output
└── TidyFolder.Test/
    ├── CliTest.cs
    ├── SearchLogicTest.cs
    └── DupesLogicTest.cs
```

