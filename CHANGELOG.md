# Changelog

## v1.1.0

- Scan a root and up to two subfolder levels in one pass. Root only remains the default.
- Export one summary row per path, or detailed permission rows grouped by folder.
- See explicit, inherited, and deny rule counts and blocked inheritance without expanding groups.
- Keep unreadable paths, skipped child reparse points and filtered folders visible in the reports.

## v1.0.1

- Fixed Folder Rights layout clipping at normal and minimum window sizes.
- Kept option checkboxes single-line so labels no longer wrap under the checkbox glyph.
- Switched top control areas to fixed option/action columns with a flexible input column.

## v1.0.0

- Updated the real WinForms app to match the GitHub Pages mockup more closely.
- Added the app logo to the native title bar and Windows taskbar.
- Replaced native tab chrome with flat in-app navigation.
- Refined buttons, work surfaces, grids, and comparison status coloring.
- Fixed the AD group and folder rights domain/controller field wiring.

## v0.1.0

- Initial AD Access Reporter release.
- Added multi-group AD user lookup with nested membership support.
- Added group comparison grid and CSV export.
- Added folder/file NTFS ACL reporting for local and UNC paths.
- Added optional AD group expansion for folder ACL entries.
- Added GitHub Pages site, release manifest, portable zip, and checksums.
