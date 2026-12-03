<p align="center">
  <img src="assets/ad-access-reporter.png" alt="AD Access Reporter logo" width="96" height="96">
</p>

<h1 align="center">AD Access Reporter</h1>

<p align="center">
  <a href="https://emacth3creator.github.io/ADAccessReporter/">Website</a>
  ·
  <a href="https://github.com/eMacTh3Creator/ADAccessReporter/releases/latest">Latest release</a>
</p>

List users in Active Directory groups, compare membership, and export the results to CSV. You can also report NTFS permissions on folders and network shares.

## What it does

- Loads users from one or more AD groups.
- Supports nested group membership.
- Compares multiple groups and flags users who are common, unique, or missing.
- Exports group membership and comparison results to CSV.
- Reads NTFS permissions from a local folder, file, or UNC path.
- Optionally expands AD groups found in folder ACLs so you can see the users behind a permission entry.
- Exports folder rights to CSV.

## Requirements

- Windows 10 or later.
- Network/domain access to Active Directory.
- Permission to read the requested AD groups and filesystem ACLs.
- .NET 8 Desktop Runtime for the default portable build.

The app uses your current Windows credentials. If needed, enter a domain or domain controller in the optional field.

## Quick start

1. Download `ADAccessReporter-v1.1.0-win-x64.exe` from the [GitHub release](https://github.com/eMacTh3Creator/ADAccessReporter/releases/tag/v1.1.0).
2. Open the app on a domain-joined or domain-connected Windows machine.
3. Enter one AD group per line and click **Load Groups**.
4. Review the **Members** and **Comparison** tabs.
5. Use the export buttons to save CSV files.

## Audit a share or home-drive root

1. In **Folder Rights**, enter the root once, for example `\\server\home$`.
2. Choose **Root + 1 level** for one folder per user or department. Choose **Root + 2 levels** to include their immediate subfolders too. Files below the root are not scanned.
3. Click **Scan Rights**. Choose **Folder summary** for one row per path, with explicit, inherited, and deny rule counts. The counts include all rules regardless of detail filters. Look for **Blocked** parent inheritance and explicit rules to review; neither proves the access is inappropriate.
4. Choose **Permission details** for the identities, rights, allow/deny, rule source, and optional expanded group members, grouped by folder. **Export Rights CSV** saves whichever report is selected.

The relative folder `.` is the root. Both reports include full paths. Scan notes identify unreadable paths, incomplete enumeration, and skipped child reparse points (such as junctions). Folders hidden from your Windows account by access-based enumeration may not appear at all.

## Important note about share permissions

The folder scanner reports NTFS permissions visible from the selected path. Windows share-level permissions are separate from NTFS ACLs and usually require server-side administrative tooling to inspect.

These are assigned rules, not a calculation of a particular user's effective access.

## Verify a download

This release is unsigned. Keep browser and antivirus protections enabled. If Chrome offers a scan, use it; do not run a download flagged as malicious. For an integrity check, compare the output below with the EXE entry in the same release's `checksums.txt`. A matching hash confirms the file matches the published build, not that it is safe.

```powershell
Get-FileHash .\ADAccessReporter-v1.1.0-win-x64.exe -Algorithm SHA256
```

## Build

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build\Build-Release.ps1
```

Artifacts are written to `release\`:

- `ADAccessReporter-v1.1.0-win-x64.exe`
- `ADAccessReporter-v1.1.0-portable.zip`
- `latest.json`
- `checksums.txt`

To build a larger self-contained executable that does not require the .NET Desktop Runtime, run:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build\Build-Release.ps1 -SelfContained
```

## GitHub Pages

The root `index.html` is a static GitHub Pages site with download links and release details. The included workflow deploys the site on pushes to `main` or `master`.

## License

MIT
