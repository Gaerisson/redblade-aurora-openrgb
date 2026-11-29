// SPDX-License-Identifier: GPL-2.0-or-later
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace RedBladePlus.Studio;

// Missing or invalid RedBlade+ signature: retrying the same release can never succeed.
internal sealed class UnsignedFirmwareException(string message):IOException(message);

// ECDSA P-256 signatures for downloaded firmware. Bundled firmware is trusted as
// part of the Studio executable; any other image must be signed by RedBlade+.
internal static class FirmwareSignature
{
    const int SignatureBytes=64,MaxSignatureText=256;
    static readonly PbeParameters Encryption=new(PbeEncryptionAlgorithm.Aes256Cbc,HashAlgorithmName.SHA256,600000);
    static string Hex(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    // Edition, release and both hashes are signed: no image, manifest or edition swap.
    internal static byte[] Message(string edition,string release,byte[] bin,byte[] manifest)=>
        Encoding.UTF8.GetBytes($"RedBlade+ firmware signature v1\n{edition}\n{release}\n{Hex(bin)}\n{Hex(manifest)}\n");
    static string Release(byte[] manifest)
    {
        using var document=JsonDocument.Parse(manifest);
        return document.RootElement.GetProperty("release").GetString()??throw new InvalidDataException("Firmware manifest has no release.");
    }
    internal static (string PrivatePem,string PublicPem) Generate(string password)
    {
        if(string.IsNullOrEmpty(password))throw new ArgumentException("A signing key password is required.",nameof(password));
        using var key=ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return(key.ExportEncryptedPkcs8PrivateKeyPem(password,Encryption),key.ExportSubjectPublicKeyInfoPem());
    }
    internal static string Sign(string privatePem,string password,string edition,byte[] bin,byte[] manifest)
    {
        using var key=ECDsa.Create();key.ImportFromEncryptedPem(privatePem,password);
        if(key.KeySize!=256)throw new CryptographicException("Signing key must be ECDSA P-256.");
        return Convert.ToBase64String(key.SignData(Message(edition,Release(manifest),bin,manifest),HashAlgorithmName.SHA256,DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
    }
    static string PublicKey(string privatePem,string password)
    {
        using var key=ECDsa.Create();key.ImportFromEncryptedPem(privatePem,password);return key.ExportSubjectPublicKeyInfoPem();
    }
    internal static bool Verify(string? publicPem,string signature,string edition,byte[] bin,byte[] manifest)
    {
        if(string.IsNullOrEmpty(publicPem)||string.IsNullOrEmpty(signature)||signature.Length>MaxSignatureText)return false;
        try
        {
            byte[] raw=Convert.FromBase64String(signature.Trim());if(raw.Length!=SignatureBytes)return false;
            using var key=ECDsa.Create();key.ImportFromPem(publicPem);if(key.KeySize!=256)return false;
            return key.VerifyData(Message(edition,Release(manifest),bin,manifest),raw,HashAlgorithmName.SHA256,DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch(Exception e)when(e is FormatException or ArgumentException or CryptographicException or JsonException or KeyNotFoundException or InvalidOperationException or InvalidDataException){return false;}
    }
    internal const string PasswordVariable="REDBLADE_SIGNING_KEY_PASSWORD";
    internal static bool IsCliVerb(string verb)=>verb is "--generate-signing-key" or "--sign-firmware" or "--verify-firmware-signature";
    static bool InsideGitCheckout(string path)
    {
        for(var directory=new DirectoryInfo(Path.GetFullPath(path));directory!=null;directory=directory.Parent)
            if(Directory.Exists(Path.Combine(directory.FullName,".git"))||File.Exists(Path.Combine(directory.FullName,".git")))return true;
        return false;
    }
    // A folder created under C:\ inherits "Authenticated Users: modify": restrict the key folder to its owner.
    static void CreatePrivateDirectory(string path)
    {
        var owner=System.Security.Principal.WindowsIdentity.GetCurrent().User??throw new IOException("Cannot identify the current user.");
        var security=new System.Security.AccessControl.DirectorySecurity();
        security.SetAccessRuleProtection(true,false);
        security.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(owner,System.Security.AccessControl.FileSystemRights.FullControl,
            System.Security.AccessControl.InheritanceFlags.ContainerInherit|System.Security.AccessControl.InheritanceFlags.ObjectInherit,System.Security.AccessControl.PropagationFlags.None,System.Security.AccessControl.AccessControlType.Allow));
        var directory=new DirectoryInfo(path);
        if(directory.Exists)directory.SetAccessControl(security);else directory.Create(security);
    }
    static void WriteNew(string path,string text)
    {
        // Temp then move without overwrite: a failure never leaves a partial file.
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temp,text,new UTF8Encoding(false));File.Move(temp,path,false);}finally{if(File.Exists(temp))File.Delete(temp);}
    }
    // Release-maintainer commands; 0 success, 2 refused. Never prints key material.
    internal static int RunCli(string[] args,Func<string,string?> environment,Func<string?>? publicKey=null)
    {
        try
        {
            string password=environment(PasswordVariable)??"";
            switch(args.Length>0?args[0]:"")
            {
                case "--generate-signing-key" when args.Length==2:
                {
                    string directory=Path.GetFullPath(args[1]),privatePath=Path.Combine(directory,"firmware-signing-private.pem"),publicPath=Path.Combine(directory,"firmware-signing-public.pem");
                    if(password.Length<12){Console.Error.WriteLine($"Set {PasswordVariable} to a password of at least 12 characters.");return 2;}
                    if(InsideGitCheckout(directory)){Console.Error.WriteLine("Refused: keep the signing key outside any Git checkout.");return 2;}
                    if(File.Exists(privatePath)||File.Exists(publicPath)){Console.Error.WriteLine("Refused: a signing key already exists there.");return 2;}
                    CreatePrivateDirectory(directory);var (privatePem,publicPem)=Generate(password);
                    WriteNew(privatePath,privatePem);
                    // Never leave a lone private key: a rerun would then be refused forever.
                    try{WriteNew(publicPath,publicPem);}catch{File.Delete(privatePath);throw;}
                    Console.WriteLine("Public key: "+publicPath+Environment.NewLine+"Back up the private key offline; it is never needed by Studio users.");return 0;
                }
                case "--sign-firmware" when args.Length==6:
                {
                    string output=args[5];if(File.Exists(output)){Console.Error.WriteLine("Refused: signature already exists.");return 2;}
                    if(password.Length==0){Console.Error.WriteLine($"Set {PasswordVariable} to the signing key password.");return 2;}
                    string edition=args[2];if(edition is not("full" or "core")){Console.Error.WriteLine("Refused: edition must be full or core.");return 2;}
                    byte[] bin=File.ReadAllBytes(args[3]),manifest=File.ReadAllBytes(args[4]);
                    // Same image checks as the broker: only a real RedBlade+ image of this edition is signed.
                    try{FirmwareImage.Validate(bin,manifest,edition);}catch(Exception e)when(e is InvalidDataException or JsonException or KeyNotFoundException or InvalidOperationException){Console.Error.WriteLine("Refused: not a valid RedBlade+ "+edition+" firmware image and manifest.");return 2;}
                    string signature,privatePem=File.ReadAllText(args[1]);
                    try{signature=Sign(privatePem,password,edition,bin,manifest);}
                    catch(CryptographicException){Console.Error.WriteLine("Refused: the signing key password is incorrect, or the key is not an ECDSA P-256 RedBlade+ key.");return 2;}
                    if(!Verify(PublicKey(privatePem,password),signature,edition,bin,manifest)){Console.Error.WriteLine("Refused: the new signature did not verify.");return 2;}
                    WriteNew(output,signature+"\n");return 0;
                }
                case "--verify-firmware-signature" when args.Length==5:
                    return Verify((publicKey??EmbeddedPublicKey)(),File.ReadAllText(args[4]),args[1],File.ReadAllBytes(args[2]),File.ReadAllBytes(args[3]))?0:2;
                default:
                    Console.Error.WriteLine("Usage: --generate-signing-key <dir> | --sign-firmware <private.pem> <full|core> <bin> <manifest> <out.sig> | --verify-firmware-signature <full|core> <bin> <manifest> <sig>");return 2;
            }
        }
        catch(Exception e)when(e is IOException or UnauthorizedAccessException or CryptographicException or ArgumentException or JsonException or KeyNotFoundException or InvalidDataException or InvalidOperationException or FormatException)
        {Console.Error.WriteLine("Refused: "+e.GetType().Name);return 2;}
    }
    // Null until the release public key is committed as Resources/firmware-signing-public.pem.
    internal static string? EmbeddedPublicKey()
    {
        using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("firmware-signing.pem");
        if(stream==null)return null;using var reader=new StreamReader(stream,Encoding.ASCII);return reader.ReadToEnd();
    }
}
