# TidyFolder

## `search` command

The `search` command scans a directory tree and reports files in the same folder that have matching extensions and one filename stem starts with the other. 
It can be used to find related files such as `report.txt` and `report-final.txt`.

```text
TidyFolder search [OPTIONS] <directory>
```

### Arguments and options

- `<directory>` – required path to an existing directory. The command **recursively** searches the supplied directory’s file tree for matching filename stems and extensions, reporting related files such as `report.txt` and `report-final.txt`.
- `-l|--logs-dir <PATH>` — optional path to an existing directory where output and error log files are written.

For example:

```text
TidyFolder search "C:\\Documents"
TidyFolder search --logs-dir "C:\\Logs" "C:\\Documents"
```

### Matching and output

Only files are considered; directories are not included.
A pair is reported when both files have exactly the same parent folder path (including case), their extensions match without regard to case, and one filename stem starts with the other without regard to case. 
For example, `report.txt` and `Report-final.TXT` match. Files in parent folder paths that differ only by case are treated as being in different folders.
A file with no extension can match another extensionless file.

Results are grouped by parent folder, with the two filenames listed under each folder. 
If there are no matches, the command prints no results.

If matches are found and `--logs-dir` is supplied, results are written to a UTF-8 log named `<timestamp>-search-<directory>.log`; an error log with the same timestamp and `.err` extension is also created. 
The directory portion of these filenames is sanitized for use as a filename.
If a log file cannot be created, a warning is written to standard error. Without this option, results are written to standard output.

## `dupes` command

The `dupes` command scans one or more directory trees and finds duplicate files based on their content. It groups files by exact byte size first, and only computes SHA-256 checksums for files that share the same byte size.

```text
TidyFolder dupes [OPTIONS] <directories>
```

### Arguments and options

- `<directories>` – one or more required paths to existing directories to search recursively.
- `-d|--dupes` — optional flag to suppress headers and checksums. For each group of identical files, it keeps the first file alphabetically and prints only the paths of subsequent duplicates, one per line.

For example:

```text
TidyFolder dupes "C:\Photos"
TidyFolder dupes --dupes "C:\Photos" "C:\Backups"
```

### Output

By default, duplicate files are printed grouped under `--- Checksum: <sha256> ---` headers with paths sorted alphabetically and indented by 4 spaces. If no duplicates are found, it prints `No duplicate files found.`.

