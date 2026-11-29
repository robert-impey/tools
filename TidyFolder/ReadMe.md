# TidyFolder

## `siblings` command

The `siblings` command scans a directory tree and reports files in the same folder that have matching extensions and one filename stem starts with the other.
It is useful for finding files left behind by sync conflicts, such as `report.txt` and `report (copy).txt`, or `readme.md` and `ReadMe-conflict.md`.

```text
TidyFolder siblings [OPTIONS] <directory>
```

### Arguments and options

- `<directory>` – required path to an existing directory. The command **recursively** searches the supplied directory’s file tree for matching filename stems and extensions, reporting related files such as `report.txt` and `report-final.txt`.
- `-l|--logs-dir <PATH>` — optional path to an existing directory where output and error log files are written.

For example:

```text
TidyFolder siblings "C:\\Documents"
TidyFolder siblings --logs-dir "C:\\Logs" "C:\\Documents"
```

### Matching and output

Only files are considered; directories are not included.
A pair is reported when both files have exactly the same parent folder path (including case), their extensions match without regard to case, and one filename stem starts with the other without regard to case. 
For example, `report.txt` and `Report-final.TXT` match. Files in parent folder paths that differ only by case are treated as being in different folders.
A file with no extension can match another extensionless file.

Results are grouped by parent folder. The output starts with `# Results for: <directory>`, followed by a `# <parent folder>` heading for each folder containing matches. Under each heading, the command prints the full paths of both matching files.

```text
# Results for: C:\Documents

# C:\Documents
C:\Documents\report.txt
C:\Documents\report-final.txt
```

If there are no matches, the command prints no results.

If matches are found and `--logs-dir` is supplied, results are written to a UTF-8 log named `<timestamp>-siblings-<directory>.log`; an error log with the same timestamp and `.err` extension is also created.
The directory portion of these filenames is sanitized for use as a filename.
If a log file cannot be created, a warning is written to standard error. Without this option, results are written to standard output.

## `dupes` command

The `dupes` command scans one or more directory trees and finds duplicate files based on their content. It groups files by exact byte size first, and only computes SHA-256 checksums for files that share the same byte size.

```text
TidyFolder dupes [OPTIONS] <directories>
```

### Arguments and options

- `<directories>` – one or more required paths to existing directories to search recursively.

For example:

```text
TidyFolder dupes "C:\Photos"
TidyFolder dupes "C:\Photos" "C:\Backups"
```

### Output

By default, duplicate files are printed grouped under `# Checksum: <sha256>` headers with paths sorted alphabetically. If no duplicates are found, it prints `No duplicate files found.`.

