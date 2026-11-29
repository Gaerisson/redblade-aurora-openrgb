// SPDX-License-Identifier: GPL-2.0-or-later
using System.Security.Cryptography;
using System.Text;
namespace RedBladePlus.Studio;
internal static class FirmwareSignatureTests
{
    static void Check(bool value,string message){if(!value)throw new Exception("Firmware signature test: "+message);}
    internal static byte[] Manifest(string release,string edition="full")=>Encoding.UTF8.GetBytes("{\"release\":\""+release+"\",\"edition\":\""+edition+"\"}");
    internal static void Run()
    {
        const string password="test-only-password";
        var (privatePem,publicPem)=FirmwareSignature.Generate(password);
        Check(privatePem.Contains("ENCRYPTED PRIVATE KEY")&&publicPem.Contains("PUBLIC KEY")&&!publicPem.Contains("PRIVATE"),"private key is encrypted, public key carries no secret");
        byte[] bin=new byte[65536];bin[0]=7;byte[] manifest=Manifest("v0.17.0");
        string signature=FirmwareSignature.Sign(privatePem,password,"full",bin,manifest);
        Check(FirmwareSignature.Verify(publicPem,signature,"full",bin,manifest),"valid signature verifies");
        byte[] flipped=(byte[])bin.Clone();flipped[100]^=1;
        Check(!FirmwareSignature.Verify(publicPem,signature,"full",flipped,manifest),"changed binary is refused");
        Check(!FirmwareSignature.Verify(publicPem,signature,"full",bin,Manifest("v9.9.9")),"changed manifest release is refused");
        Check(!FirmwareSignature.Verify(publicPem,signature,"core",bin,manifest),"edition swap is refused");
        Check(!FirmwareSignature.Verify(null,signature,"full",bin,manifest),"missing public key refuses everything");
        Check(!FirmwareSignature.Verify(FirmwareSignature.Generate(password).PublicPem,signature,"full",bin,manifest),"another key is refused");
        foreach(string bad in new[]{"not-base64!",Convert.ToBase64String(new byte[63]),new string('A',300),""})
            Check(!FirmwareSignature.Verify(publicPem,bad,"full",bin,manifest),"malformed signature is refused without throwing");
        Check(!FirmwareSignature.Verify("not a pem",signature,"full",bin,manifest),"malformed public key is refused without throwing");
        bool rejected=false;try{FirmwareSignature.Sign(privatePem,"wrong",  "full",bin,manifest);}catch(CryptographicException){rejected=true;}
        Check(rejected,"wrong password cannot sign");
        byte[] small=Encoding.ASCII.GetBytes("abc"),meta=Encoding.ASCII.GetBytes("{}");
        string expected="RedBlade+ firmware signature v1\nfull\nv0.17.0\n"+Convert.ToHexString(SHA256.HashData(small)).ToLowerInvariant()+"\n"+Convert.ToHexString(SHA256.HashData(meta)).ToLowerInvariant()+"\n";
        Check(FirmwareSignature.Message("full","v0.17.0",small,meta).SequenceEqual(Encoding.UTF8.GetBytes(expected)),"exact signed message");
        // The CLI only signs real RedBlade+ images, so it is exercised with the bundled firmware.
        Cli(Embedded.Read("full.bin"),Embedded.Read("full.manifest.json"));
        Broker(privatePem,publicPem,password);
    }
    static void Broker(string privatePem,string publicPem,string password)
    {
        byte[] binary=Embedded.Read("full.bin"),manifest=Embedded.Read("full.manifest.json");
        JobRequest Request(string signature,string edition="full")=>new(){Operation=HardwareOperation.Flash,Edition=edition,RequestingUserSid="S-1-5-21-1-2-3-1001",FirmwareBase64=Convert.ToBase64String(binary),FirmwareManifestBase64=Convert.ToBase64String(manifest),FirmwareSha256=Convert.ToHexString(SHA256.HashData(binary)),FirmwareSignature=signature};
        string signature=FirmwareSignature.Sign(privatePem,password,"full",binary,manifest);
        HardwareJobs.ValidateExternal(Request(signature),publicPem);
        void Refused(JobRequest request,string? key,string message){try{HardwareJobs.ValidateExternal(request,key);}catch(InvalidDataException){return;}throw new Exception("Firmware signature test: "+message);}
        Refused(Request(""),publicPem,"unsigned external firmware is refused");
        Refused(Request(signature),null,"no embedded key refuses external firmware");
        Refused(Request(FirmwareSignature.Sign(privatePem,password,"core",binary,manifest)),publicPem,"signature for another edition is refused");
        Refused(Request(new string('A',300)),publicPem,"oversized signature is refused");
        // Bundled firmware needs no signature.
        HardwareJobs.ValidateExternal(new JobRequest{Operation=HardwareOperation.Flash,RequestingUserSid="S-1-5-21-1-2-3-1001"},null);
    }
    static void Cli(byte[] bin,byte[] manifest)
    {
        string root=Path.Combine(Path.GetTempPath(),"RedBladePlusSigningTest-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
        try
        {
            Func<string,string?> env=name=>name=="REDBLADE_SIGNING_KEY_PASSWORD"?"cli-test-password":null;
            string keys=Path.Combine(root,"keys"),binPath=Path.Combine(root,"fw.bin"),manifestPath=Path.Combine(root,"manifest.json"),sig=Path.Combine(root,"fw.bin.sig");
            File.WriteAllBytes(binPath,bin);File.WriteAllBytes(manifestPath,manifest);
            string? publicPem=null;Func<string?> key=()=>publicPem;
            Check(FirmwareSignature.RunCli(new[]{"--generate-signing-key",keys},env,key)==0,"key generation");
            string privatePath=Path.Combine(keys,"firmware-signing-private.pem");publicPem=File.ReadAllText(Path.Combine(keys,"firmware-signing-public.pem"));
            Check(FirmwareSignature.RunCli(new[]{"--generate-signing-key",keys},env,key)==2,"existing keys are never overwritten");
            Check(FirmwareSignature.RunCli(new[]{"--generate-signing-key",Path.Combine(root,"other")},_=>"",key)==2,"empty password refused");
            Directory.CreateDirectory(Path.Combine(root,"repo",".git"));
            Check(FirmwareSignature.RunCli(new[]{"--generate-signing-key",Path.Combine(root,"repo","keys")},env,key)==2,"keys inside a Git checkout refused");
            Check(FirmwareSignature.RunCli(new[]{"--sign-firmware",privatePath,"full",binPath,manifestPath,sig},env,key)==0,"signing");
            Check(FirmwareSignature.Verify(publicPem,File.ReadAllText(sig),"full",bin,manifest)&&File.ReadAllText(sig).EndsWith('\n'),"signature file verifies and ends with LF");
            string before=File.ReadAllText(sig);
            Check(FirmwareSignature.RunCli(new[]{"--sign-firmware",privatePath,"full",binPath,manifestPath,sig},env,key)==2&&File.ReadAllText(sig)==before,"existing signature is never overwritten");
            string other=Path.Combine(root,"wrong.sig");
            Check(FirmwareSignature.RunCli(new[]{"--sign-firmware",privatePath,"full",binPath,manifestPath,other},_=>"wrong",key)==2&&!File.Exists(other),"wrong password leaves no partial signature");
            Check(FirmwareSignature.RunCli(new[]{"--verify-firmware-signature","full",binPath,manifestPath,sig},env,key)==0,"verify verb accepts");
            Check(FirmwareSignature.RunCli(new[]{"--verify-firmware-signature","core",binPath,manifestPath,sig},env,key)==2,"verify verb refuses an edition swap");
            Check(FirmwareSignature.RunCli(new[]{"--sign-firmware"},env,key)==2,"usage error");
            // Errors must name their cause; the key folder is readable by the current user only.
            var errors=new StringWriter();var previous=Console.Error;Console.SetError(errors);
            try
            {
                Check(FirmwareSignature.RunCli(new[]{"--sign-firmware",privatePath,"full",binPath,manifestPath,Path.Combine(root,"nopass.sig")},_=>null,key)==2&&errors.ToString().Contains(FirmwareSignature.PasswordVariable),"missing password names the variable");
                Check(FirmwareSignature.RunCli(new[]{"--sign-firmware",privatePath,"full",binPath,manifestPath,Path.Combine(root,"badpass.sig")},_=>"wrong-password-here",key)==2&&errors.ToString().Contains("password",StringComparison.OrdinalIgnoreCase)&&errors.ToString().Contains("incorrect",StringComparison.OrdinalIgnoreCase),"wrong password is reported as such");
            }
            finally{Console.SetError(previous);}
            var acl=new DirectoryInfo(keys).GetAccessControl();var me=System.Security.Principal.WindowsIdentity.GetCurrent().User!;
            var rules=acl.GetAccessRules(true,true,typeof(System.Security.Principal.SecurityIdentifier)).Cast<System.Security.AccessControl.FileSystemAccessRule>().ToList();
            Check(acl.AreAccessRulesProtected&&rules.Count>0&&rules.All(r=>r.IdentityReference.Equals(me)),"signing key folder grants access to its owner only");
            // Inputs are validated before signing; malformed inputs never crash the CLI.
            Check(FirmwareSignature.RunCli(new[]{"--sign-firmware",privatePath,"xyz",binPath,manifestPath,Path.Combine(root,"edition.sig")},env,key)==2&&!File.Exists(Path.Combine(root,"edition.sig")),"unknown edition refused");
            string tiny=Path.Combine(root,"tiny.bin");File.WriteAllBytes(tiny,new byte[3]);
            Check(FirmwareSignature.RunCli(new[]{"--sign-firmware",privatePath,"full",tiny,manifestPath,Path.Combine(root,"tiny.sig")},env,key)==2&&!File.Exists(Path.Combine(root,"tiny.sig")),"invalid firmware image refused");
            Check(FirmwareSignature.RunCli(new[]{"--sign-firmware",privatePath,"core",binPath,manifestPath,Path.Combine(root,"swap.sig")},env,key)==2,"manifest edition must match the requested edition");
            string numeric=Path.Combine(root,"numeric.json");File.WriteAllText(numeric,"{\"release\":5}");
            Check(FirmwareSignature.RunCli(new[]{"--verify-firmware-signature","full",binPath,numeric,sig},env,key)==2,"non-text release does not crash verification");
            string garbage=Path.Combine(root,"garbage.sig");File.WriteAllText(garbage,"%%%not base64%%%");
            Check(FirmwareSignature.RunCli(new[]{"--verify-firmware-signature","full",binPath,manifestPath,garbage},env,key)==2,"garbage signature file refused");
            // A failed generation leaves no lone half of a key pair behind.
            string broken=Path.Combine(root,"broken");Directory.CreateDirectory(Path.Combine(broken,"firmware-signing-public.pem"));
            Check(FirmwareSignature.RunCli(new[]{"--generate-signing-key",broken},env,key)==2&&!File.Exists(Path.Combine(broken,"firmware-signing-private.pem")),"failed generation leaves no private key");
        }
        finally{Directory.Delete(root,true);}
    }
}
