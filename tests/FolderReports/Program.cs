using ADAccessReporter;
using Microsoft.VisualBasic.FileIO;
using System.Security.AccessControl;
using System.Security.Principal;

internal static class Program
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    [STAThread]
    private static void Main()
    {
        var root = Directory.CreateTempSubdirectory("ad-report-test-");
        try
        {
            var acl = root.GetAccessControl();
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None, AccessControlType.Allow));
            root.SetAccessControl(acl);
            var team = root.CreateSubdirectory("Dept, A");
            team.CreateSubdirectory(@"Team\TooDeep");
            var home = root.CreateSubdirectory("Home B");
            var custom = home.GetAccessControl();
            custom.SetAccessRuleProtection(true, true);
            custom.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinGuestsSid, null),
                FileSystemRights.WriteData, AccessControlType.Deny));
            home.SetAccessControl(custom);
            var file = Path.Combine(root.FullName, "example.txt");
            File.WriteAllText(file, "fixture");
            List<FolderAudit> Scan(string path, int depth, bool inherited = true, bool deny = true) =>
                new FolderAclService().GetRightsAsync(path, new FolderRightsOptions {
                    MaxDepth = depth, ExpandAdGroups = false, IncludeInherited = inherited, IncludeDenyEntries = deny
                }, null, default).GetAwaiter().GetResult().ToList();
            Check(Scan(root.FullName, 0).Count == 1, "Root only");
            Check(Scan(root.FullName, 1).Count == 3, "Immediate folders only");
            var folders = Scan(root.FullName, 2);
            Check(folders.Select(f => f.Folder).SequenceEqual(new[] { ".", "Dept, A", @"Dept, A\Team", "Home B" }), "Tree order and depth");
            Check(folders[1].InheritedRules > 0 && folders[3].ParentInheritance == "Blocked" && folders[3].DenyRules > 0, "ACL indicators");
            var filtered = Scan(root.FullName, 1, false, false);
            Check(!filtered.SelectMany(f => f.Entries).Any(e => e.IsInherited == "Inherited" || e.AccessType == "Deny"), "Detail filters");
            Check(filtered[1].InheritedRules == folders[1].InheritedRules && filtered[2].DenyRules == folders[3].DenyRules, "Counts ignore filters");
            var (details, summary) = FolderReport.Build(filtered);
            Check(details.Select("[Folder] = 'Dept, A'").Length > 0, "Filtered folder remains visible");
            Check(Scan(file, 2).Count == 1, "Single file");
            var missing = FolderReport.Build(Scan(Path.Combine(root.FullName, "missing"), 2));
            Check(missing.Summary.Rows[0].IsNull("Explicit rules") && (string)missing.Details.Rows[0]["Entry kind"] == "Scan note", "Unknown ACL is not zero");
            foreach (var table in new[] { details, summary })
            {
                var csv = Path.Combine(root.FullName, table.TableName + ".csv");
                CsvExporter.WriteDataTable(table, csv);
                using var reader = new TextFieldParser(csv);
                reader.SetDelimiters(",");
                Check(reader.ReadFields()!.SequenceEqual(table.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName)), "CSV headers");
                foreach (System.Data.DataRow row in table.Rows)
                    Check(reader.ReadFields()!.SequenceEqual(row.ItemArray.Select(v => v?.ToString() ?? "")), "CSV fields");
                Check(reader.EndOfData, "CSV row count");
            }
            using var form = new MainForm();
            form.Size = form.MinimumSize;
            form.ShowInTaskbar = false;
            form.Location = new Point(-10000, -10000);
            form.StartPosition = FormStartPosition.Manual;
            form.Show();
            IEnumerable<Control> Walk(Control c) => c.Controls.Cast<Control>().SelectMany(k => Walk(k).Prepend(k));
            var controls = Walk(form).ToList();
            controls.OfType<Button>().Single(b => b.Text == "Folder Rights").PerformClick();
            Application.DoEvents();
            foreach (var combo in controls.OfType<ComboBox>())
                Check(combo.Visible && combo.Parent!.ClientRectangle.Contains(combo.Bounds) && combo.Width > 120, "Report controls fit at minimum size");
            Check(controls.OfType<DataGridView>().Single(g => g.Visible).Height > 100, "Results grid fits");
            Console.WriteLine("Folder scan, report, CSV and minimum-size UI checks passed.");
        }
        finally
        {
            root.Delete(true);
        }
    }
}
