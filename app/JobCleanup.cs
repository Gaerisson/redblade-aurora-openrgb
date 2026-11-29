// SPDX-License-Identifier: GPL-2.0-or-later
using System.Security.AccessControl;
using System.Security.Principal;
namespace RedBladePlus.Studio;

// Finished hardware jobs leave request payloads (profile, base64 firmware) and
// results behind. Purge them after a day; private VIA backups are never removed.
internal static class JobCleanup
{
    internal static readonly TimeSpan MaxAge=TimeSpan.FromDays(1);
    const string ProtectedPrefix="RedBladePlusStudio-job-";
    // Job or broker results only; the managed OpenRGB install (openrgb-…) shares the prefix.
    internal static bool IsProtectedJobName(string name)
    {
        if(!name.StartsWith(ProtectedPrefix,StringComparison.Ordinal))return false;
        string id=name[ProtectedPrefix.Length..];if(id.StartsWith("broker-",StringComparison.Ordinal))id=id[7..];
        return Guid.TryParseExact(id,"N",out _);
    }
    internal static bool IsStale(DateTime newestWriteUtc,bool hasBackup,DateTime nowUtc)=>!hasBackup&&nowUtc-newestWriteUtc>=MaxAge;
    static readonly EnumerationOptions Walk=new(){RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=true};
    static DateTime Newest(DirectoryInfo folder)
    {
        DateTime newest=folder.LastWriteTimeUtc;
        foreach(var entry in folder.EnumerateFileSystemInfos("*",Walk))if(entry.LastWriteTimeUtc>newest)newest=entry.LastWriteTimeUtc;
        return newest;
    }
    static bool HasBackup(DirectoryInfo folder)=>Directory.Exists(Path.Combine(folder.FullName,"private-backup"));
    static bool TryDelete(DirectoryInfo folder,DateTime now)
    {
        if((folder.Attributes&FileAttributes.ReparsePoint)!=0||!IsStale(Newest(folder),HasBackup(folder),now))return false;
        try{folder.Delete(true);return true;}catch(Exception e)when(e is IOException or UnauthorizedAccessException){return false;}
    }
    // %LOCALAPPDATA%\RedBladePlusStudio\Jobs\<id> and Jobs\Sessions\<id>, run by Studio itself.
    internal static int PurgeUser(string root,DateTime now)
    {
        int removed=0;
        foreach(string parent in new[]{root,Path.Combine(root,"Sessions")})
        {
            var directory=new DirectoryInfo(parent);
            if(!directory.Exists||(directory.Attributes&FileAttributes.ReparsePoint)!=0)continue;
            foreach(var folder in directory.EnumerateDirectories())
                if(Guid.TryParseExact(folder.Name,"N",out _)&&TryDelete(folder,now))removed++;
        }
        return removed;
    }
    // ProgramData\RedBladePlusStudio-job-<id|broker-id>, run by the elevated broker.
    // ProgramData is user-writable: only folders owned by Administrators (created
    // by ProtectedStaging) are deleted, so a planted folder or link is never followed.
    internal static int PurgeProtected(string programData,DateTime now)
    {
        var directory=new DirectoryInfo(programData);if(!directory.Exists)return 0;
        var administrators=new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid,null);int removed=0;
        foreach(var folder in directory.EnumerateDirectories(ProtectedPrefix+"*"))
        {
            if(!IsProtectedJobName(folder.Name))continue;
            try{if(folder.GetAccessControl(AccessControlSections.Owner).GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner||owner!=administrators)continue;}
            catch(Exception e)when(e is IOException or UnauthorizedAccessException or InvalidOperationException){continue;}
            if(TryDelete(folder,now))removed++;
        }
        return removed;
    }
}
