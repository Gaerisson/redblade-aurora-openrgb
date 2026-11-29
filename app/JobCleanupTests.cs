// SPDX-License-Identifier: GPL-2.0-or-later
namespace RedBladePlus.Studio;
internal static class JobCleanupTests
{
    static void Check(bool value,string message){if(!value)throw new Exception("Job cleanup test: "+message);}
    static string Make(string root,string name,DateTime written,bool backup=false)
    {
        string path=Path.Combine(root,name);Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path,"request.json"),"{}");File.SetLastWriteTimeUtc(Path.Combine(path,"request.json"),written);
        if(backup){string b=Path.Combine(path,"private-backup");Directory.CreateDirectory(b);File.WriteAllText(Path.Combine(b,"via.json"),"{}");File.SetLastWriteTimeUtc(Path.Combine(b,"via.json"),written);Directory.SetLastWriteTimeUtc(b,written);}
        Directory.SetLastWriteTimeUtc(path,written);return path;
    }
    internal static void Run()
    {
        var now=new DateTime(2026,11,29,12,0,0,DateTimeKind.Utc);
        Check(JobCleanup.IsStale(now-TimeSpan.FromDays(2),false,now),"two-day-old job is stale");
        Check(!JobCleanup.IsStale(now-TimeSpan.FromHours(12),false,now),"a 12-hour effect job is kept");
        Check(!JobCleanup.IsStale(now-TimeSpan.FromDays(30),true,now),"private VIA backups are never purged");
        string guid=Guid.NewGuid().ToString("N");
        Check(JobCleanup.IsProtectedJobName("RedBladePlusStudio-job-"+guid)&&JobCleanup.IsProtectedJobName("RedBladePlusStudio-job-broker-"+guid),"job and broker folders are recognised");
        Check(!JobCleanup.IsProtectedJobName("RedBladePlusStudio-job-openrgb-1.1-"+guid),"the managed OpenRGB installation is never a purge candidate");
        // Previews are opt-in; the managed OpenRGB started for an effect does not outlive it.
        Check(!new UpdatePreferences().IncludePreviews,"stable channel by default");
        Check(RgbSession.KeepManagedAfter(HardwareOperation.SetupOpenRgb)&&!RgbSession.KeepManagedAfter(HardwareOperation.Effects)&&!RgbSession.KeepManagedAfter(HardwareOperation.TestLighting),"only OpenRGB setup keeps its managed server");
        string root=Path.Combine(Path.GetTempPath(),"RedBladePlusCleanupTest-"+Guid.NewGuid().ToString("N"));
        try
        {
            string old=Make(root,Guid.NewGuid().ToString("N"),now-TimeSpan.FromDays(3));
            string recent=Make(root,Guid.NewGuid().ToString("N"),now-TimeSpan.FromHours(1));
            string foreign=Make(root,"not-a-job",now-TimeSpan.FromDays(3));
            string sessions=Path.Combine(root,"Sessions");string oldSession=Make(sessions,Guid.NewGuid().ToString("N"),now-TimeSpan.FromDays(3));
            Check(JobCleanup.PurgeUser(root,now)==2,"two stale user folders purged");
            Check(!Directory.Exists(old)&&!Directory.Exists(oldSession),"stale job and session removed");
            Check(Directory.Exists(recent)&&Directory.Exists(foreign),"recent and unrelated folders kept");
            // Protected purge runs elevated: a folder not owned by Administrators may be planted by a user.
            string planted=Make(root,"RedBladePlusStudio-job-"+Guid.NewGuid().ToString("N"),now-TimeSpan.FromDays(3));
            // An elevated runner (CI) creates Administrators-owned folders: pin the planted owner to the user.
            var plantedAcl=new DirectoryInfo(planted).GetAccessControl();plantedAcl.SetOwner(System.Security.Principal.WindowsIdentity.GetCurrent().User!);new DirectoryInfo(planted).SetAccessControl(plantedAcl);Directory.SetLastWriteTimeUtc(planted,now-TimeSpan.FromDays(3));
            Check(JobCleanup.PurgeProtected(root,now)==0&&Directory.Exists(planted),"non-administrator owned folders are refused");
            Check(JobCleanup.PurgeUser(Path.Combine(root,"missing"),now)==0,"missing root is harmless");
        }
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
    }
}
