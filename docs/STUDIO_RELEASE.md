# Studio release packaging

Studio and firmware versions are independent: the 0.11 development build targets Studio 0.11.0 and matching Full/Core 0.11.0 manifests and BINs. These artifacts must be built and verified before packaging; no 0.11 physical flash has been validated. Do not overwrite the published 0.10 assets. Verify both firmware artifacts before building Studio. Run the Studio self-test from the freshly published executable, then package on Windows from a clean committed checkout:

```powershell
python tools/package_studio_release.py --exe C:/release-build/RedBladePlus-Studio.exe --sonix-source C:/release-inputs/SonixFlasherC-3.1.0-source.zip --libusb-source C:/release-inputs/libusb-1.0.30-source.tar.bz2 --helper-dir C:/release-inputs/sonixflasher --output C:/release-output
```

Use the official SonixFlasherC 3.1.0 tag archive (commit e6ba5db11f703f89fd29a5bc0e56ed1ae42604c3) and official libusb 1.0.30 release source tarball. The tool checks exact source and helper hashes; the matching binaries are included for rebuilding Studio. It includes Studio source, notices and firmware resources; distribute the separate Full and Core complete QMK source packages and BINs alongside it. Include the WebView2 SDK notices and require the WebView2 Runtime on Windows. Keep the .NET runtime licenses/notices from the self-contained publish and consult the applicable distribution terms. The Studio version and archive tag come from the project Version; both firmware manifest releases must match each other. The output includes the standalone `RedBladePlus-Studio.exe`, both BINs, both manifests, binary/source ZIPs and `SHA256SUMS` covering each of those assets. Upload these exact names to the same GitHub release for the updater. This command neither downloads dependencies nor publishes a release. Do not distribute an incomplete source package.

## Firmware signing

Studio flashes a downloaded ("latest") firmware only if it carries a RedBlade+ ECDSA P-256 signature that matches the public key embedded in the executable. Bundled firmware, the manufacturer firmware procedure and manual SonixFlasher use are not affected. Without `app/Resources/firmware-signing-public.pem`, Studio refuses every downloaded firmware.

One-time key setup, by the maintainer only. Keep the private key outside any Git checkout and back it up offline. Studio creates the key folder readable by your account only. It is never distributed and never needed by users.

```powershell
# Password of 12+ characters, typed without echo; set it the same way before each signing session.
$secret = Read-Host -AsSecureString; $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret); $env:REDBLADE_SIGNING_KEY_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr); [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
# Studio is a GUI executable: wait for it and check its exit code (0 = success).
function Invoke-Studio { $p = Start-Process app/publish/RedBladePlus-Studio.exe -ArgumentList $args -Wait -NoNewWindow -PassThru; if ($p.ExitCode) { throw "Studio refused (exit $($p.ExitCode))" } }
Invoke-Studio --generate-signing-key "$env:USERPROFILE/redblade-signing"
Copy-Item "$env:USERPROFILE/redblade-signing/firmware-signing-public.pem" app/Resources/firmware-signing-public.pem
```

Commit the public key, then rebuild Studio. For each release, sign both BINs after they are built and before packaging, then commit the `.sig` files in `dist/`:

```powershell
Invoke-Studio --sign-firmware "$env:USERPROFILE/redblade-signing/firmware-signing-private.pem" full dist/redblade-fs-aurora-via.bin dist/manifest.json dist/redblade-fs-aurora-via.bin.sig
Invoke-Studio --sign-firmware "$env:USERPROFILE/redblade-signing/firmware-signing-private.pem" core dist/redblade-fs-openrgb-core.bin dist/manifest-core.json dist/redblade-fs-openrgb-core.bin.sig
# Clear the password from this session (and its child processes) when done.
Remove-Item Env:REDBLADE_SIGNING_KEY_PASSWORD
```

The packager refuses to run without both `.sig` files. It checks them with the released executable (`--verify-firmware-signature`), copies them next to the BINs and lists them in `SHA256SUMS`. Upload them with the other assets. Releases published before signing (up to v0.16.0) have no signature, so their downloaded firmware is refused and the bundled firmware is used instead. Losing the private key means generating a new pair and shipping a Studio with the new public key.

Official inputs verified for this release:

- [SonixFlasherC 3.1.0 source tag](https://github.com/SonixQMK/SonixFlasherC/archive/refs/tags/3.1.0.zip), commit `e6ba5db11f703f89fd29a5bc0e56ed1ae42604c3`. The downloaded GitHub API tag ZIP used here has SHA-256 `455a649f67102314b26c2bbdf83e1d4afe182eeca8095d23805c624333448b75`. Archive bytes can vary by download endpoint: the packager accepts the verified API ZIP.
- [libusb 1.0.30 release source](https://github.com/libusb/libusb/releases/download/v1.0.30/libusb-1.0.30.tar.bz2), SHA-256 `fea36f34f9156400209595e300840767ab1a385ede1dc7ee893015aea9c6dbaf`.
- [SonixFlasherC Windows release](https://github.com/SonixQMK/SonixFlasherC/releases/download/3.1.0/sonixflasher-windows-x86_64.zip), SHA-256 `2958ca8de3021bf96d5c900b6bb5021a2d4c1a528d8da2516598fd067bbf0619`. Its executable and DLL match the hashes checked by Studio.
