using System.Data;

namespace ADAccessReporter;

public static class FolderReport
{
    public static (DataTable Details, DataTable Summary) Build(IEnumerable<FolderAudit> folders)
    {
        var summary = new DataTable("Folder summary");
        var details = new DataTable("Permission details");
        foreach (var table in new[] { summary, details })
        {
            table.Columns.Add("Folder");
            table.Columns.Add("Depth", typeof(int));
        }
        summary.Columns.Add("Parent inheritance");
        foreach (var name in new[] { "Explicit rules", "Inherited rules", "Deny rules" })
            summary.Columns.Add(name, typeof(int));
        summary.Columns.Add("Status");
        summary.Columns.Add("Full path");
        summary.Columns.Add("Notes");

        foreach (var name in new[] { "Identity", "Expanded SAM", "Access type", "Rights", "Rule source",
            "Entry kind", "Parent inheritance", "Full path", "Notes", "Principal type", "Inheritance flags",
            "Propagation flags", "Expanded user", "Expanded display name", "Expanded email", "Expanded UPN", "Expanded SID" })
            details.Columns.Add(name);

        foreach (var folder in folders)
        {
            summary.Rows.Add(folder.Folder, folder.Depth, folder.ParentInheritance, folder.ExplicitRules,
                folder.InheritedRules, folder.DenyRules, folder.Issues.Count == 0 ? "Read" : "Review notes",
                folder.Path, string.Join(" | ", folder.Issues));
            foreach (var entry in folder.Entries)
                details.Rows.Add(folder.Folder, folder.Depth, entry.Identity, entry.ExpandedSamAccountName,
                    entry.AccessType, entry.Rights, entry.IsInherited, entry.EntryKind, folder.ParentInheritance,
                    folder.Path, entry.Notes, entry.PrincipalType, entry.Inheritance, entry.Propagation,
                    entry.ExpandedUserName, entry.ExpandedDisplayName, entry.ExpandedEmail,
                    entry.ExpandedUserPrincipalName, entry.ExpandedSid);
            foreach (var issue in folder.Issues)
                AddNote("Scan note", issue);
            if (folder.Entries.Count == 0 && folder.Issues.Count == 0)
                AddNote("No matching entries", "No ACL entries match the selected filters.");

            void AddNote(string kind, string note) => details.Rows.Add(folder.Folder, folder.Depth, "", "",
                "", "", "", kind, folder.ParentInheritance, folder.Path, note);
        }
        return (details, summary);
    }
}
