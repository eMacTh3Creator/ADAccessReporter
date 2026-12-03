using System.Security.AccessControl;
using System.Security.Principal;

namespace ADAccessReporter;

public sealed class FolderAclService
{
    public Task<IReadOnlyList<FolderAudit>> GetRightsAsync(string path, FolderRightsOptions options,
        IProgress<string>? progress, CancellationToken cancellationToken) =>
        Task.Run(() => Scan(path, options, progress, cancellationToken), cancellationToken);

    private static IReadOnlyList<FolderAudit> Scan(string path, FolderRightsOptions options,
        IProgress<string>? progress, CancellationToken token)
    {
        if (options.MaxDepth is < 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(options.MaxDepth));

        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        var results = new List<FolderAudit>();
        var types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var members = new Dictionary<string, IReadOnlyList<AdGroupMemberRecord>>(StringComparer.OrdinalIgnoreCase);
        Visit(root, 0);
        return results;

        void Visit(string current, int depth)
        {
            token.ThrowIfCancellationRequested();
            var folder = new FolderAudit { Path = current, Folder = Path.GetRelativePath(root, current), Depth = depth };
            results.Add(folder);
            if (results.Count == 1 || results.Count % 25 == 0)
                progress?.Report($"Scanning path {results.Count:N0}: {current}");

            bool directory;
            try
            {
                var attributes = File.GetAttributes(current);
                if (depth > 0 && attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    folder.Issues.Add("Reparse point skipped; target was not inspected.");
                    return;
                }
                directory = attributes.HasFlag(FileAttributes.Directory);
            }
            catch (Exception ex) when (IsPathError(ex))
            {
                folder.Issues.Add($"Cannot inspect path: {ex.Message}");
                return;
            }

            try
            {
                FileSystemSecurity acl = directory
                    ? new DirectoryInfo(current).GetAccessControl(AccessControlSections.Access)
                    : new FileInfo(current).GetAccessControl(AccessControlSections.Access);
                folder.ParentInheritance = acl.AreAccessRulesProtected ? "Blocked" : "Enabled";
                var descriptor = new RawSecurityDescriptor(acl.GetSecurityDescriptorBinaryForm(), 0);
                var rules = acl.GetAccessRules(true, true, typeof(NTAccount)).Cast<FileSystemAccessRule>().ToList();
                folder.ExplicitRules = rules.Count(r => !r.IsInherited);
                folder.InheritedRules = rules.Count - folder.ExplicitRules;
                folder.DenyRules = rules.Count(r => r.AccessControlType == AccessControlType.Deny);
                if (descriptor.DiscretionaryAcl is null)
                    folder.Issues.Add("No DACL: this ACL does not restrict access.");
                foreach (var rule in rules.OrderBy(r => r.IsInherited).ThenBy(r => r.IdentityReference.Value, StringComparer.OrdinalIgnoreCase))
                {
                    token.ThrowIfCancellationRequested();
                    if ((!options.IncludeInherited && rule.IsInherited) ||
                        (!options.IncludeDenyEntries && rule.AccessControlType == AccessControlType.Deny)) continue;
                    var identity = rule.IdentityReference.Value;
                    if (!types.TryGetValue(identity, out var type))
                        types[identity] = type = ActiveDirectoryService.GetPrincipalType(identity, options.DomainOrServer);

                    FolderRightsRecord Row(string kind) => new()
                    {
                        Path = current, EntryKind = kind, Identity = identity, PrincipalType = type,
                        AccessType = rule.AccessControlType.ToString(), Rights = rule.FileSystemRights.ToString(),
                        IsInherited = rule.IsInherited ? "Inherited" : "Explicit",
                        Inheritance = rule.InheritanceFlags.ToString(), Propagation = rule.PropagationFlags.ToString()
                    };

                    var entry = Row("ACL entry");
                    folder.Entries.Add(entry);
                    if (!options.ExpandAdGroups || type != "Group") continue;
                    try
                    {
                        if (!members.TryGetValue(identity, out var users))
                            members[identity] = users = ActiveDirectoryService.GetExpandedGroupUsers(identity,
                                options.DomainOrServer, options.IncludeDisabledUsers, token)
                                .OrderBy(u => u.SamAccountName, StringComparer.OrdinalIgnoreCase).ToArray();
                        foreach (var user in users)
                        {
                            token.ThrowIfCancellationRequested();
                            var row = Row("Expanded group member");
                            row.PrincipalType = "User via group";
                            row.ExpandedUserName = user.Name;
                            row.ExpandedSamAccountName = user.SamAccountName;
                            row.ExpandedDisplayName = user.DisplayName;
                            row.ExpandedEmail = user.Email;
                            row.ExpandedUserPrincipalName = user.UserPrincipalName;
                            row.ExpandedSid = user.Sid;
                            folder.Entries.Add(row);
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        folder.Issues.Add($"Cannot expand {identity}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex) when (IsPathError(ex) || ex is IdentityNotMappedException or System.ComponentModel.Win32Exception)
            {
                folder.Issues.Add($"Cannot read all permissions: {ex.Message}");
            }

            if (!directory || depth == options.MaxDepth) return;
            var children = new List<string>();
            try
            {
                foreach (var child in Directory.EnumerateDirectories(current))
                {
                    token.ThrowIfCancellationRequested();
                    children.Add(child);
                }
            }
            catch (Exception ex) when (IsPathError(ex))
            {
                folder.Issues.Add($"Cannot list all subfolders: {ex.Message}");
            }
            foreach (var child in children.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                Visit(child, depth + 1);
        }
    }

    private static bool IsPathError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or System.Security.SecurityException;
}
