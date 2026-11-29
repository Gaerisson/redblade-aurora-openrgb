# Firmware Signing Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The elevated hardware broker flashes a downloaded ("latest") firmware only if it carries a valid RedBlade+ signature. Today any same-user process can make it flash an arbitrary image.

**Architecture:** ECDSA P-256 / SHA-256. Studio embeds the public key. Each release publishes `<bin>.sig` next to each BIN. The broker verifies the signature in `JobRequest` validation. The updater verifies it earlier, so it can reject a bad image before anything is offered. Key generation and signing are Studio CLI commands, reusing the same .NET code as verification; no new dependency.

**Tech Stack:** .NET 10 `System.Security.Cryptography.ECDsa` (PEM import/export, IEEE P1363 signatures), existing self-test harness, Python release tools.

**Spec:** this document. Context: audit lot 3, user decision "Firmware signé" of 2026-11-29.

## Global Constraints
- Embedded firmware (`FirmwareImage.Load`, shipped inside the Studio exe) stays trusted without a signature. Only `source=="latest"` (external) images need one.
- No private key in the repository, in release assets or in logs. The private key is PKCS#8, encrypted with the password from environment variable `REDBLADE_SIGNING_KEY_PASSWORD`, and stored outside the checkout.
- Missing embedded public key ⇒ every external firmware is refused (secure default). Bundled firmware still flashes.
- The keyboard bootloader is not changed and cannot be: manufacturer firmware (docs/INSTALL.md:89) and manual sonixflasher use stay possible.
- Signed message (UTF-8, LF, lowercase hex): `RedBlade+ firmware signature v1\n{edition}\n{release}\n{sha256(bin)}\n{sha256(manifest)}\n`, where `release` is the manifest's `release` field.
- Signature asset: `redblade-fs-aurora-via.bin.sig` / `redblade-fs-openrgb-core.bin.sig`. Content is the base64 of a 64-byte P1363 signature plus `\n`. The asset is listed in SHA256SUMS.
- Profile schema, firmware BINs and the Raw HID protocol are unchanged. CHANGELOG is in English; docs are EN + FR.

## Review Focus
1. Release published before signing (≤ v0.16.0, no `.sig`) ⇒ "latest" firmware is unavailable, bundled firmware still works, and the error says why (not "worker ended").
2. Signature valid for Core but presented as Full (edition swap) ⇒ refused, because edition is in the signed message.
3. Valid signature with a different manifest (for example a forged `release`) ⇒ refused, because the manifest hash is signed.
4. Wrong password or missing environment variable when signing ⇒ clear error, no partial `.sig` written.
5. Corrupted or oversized `.sig` (not base64, not 64 bytes, > 256 chars) ⇒ refused without an exception leaking out of validation.

---

### Task 1: `FirmwareSignature` core (sign / verify / keys)

**Files:**
- Create: `app/FirmwareSignature.cs`
- Create: `app/FirmwareSignatureTests.cs`; register `FirmwareSignatureTests.Run()` in `app/SelfTests.cs` next to `JobCleanupTests.Run()`

**Interfaces:**
- Produces:
  - `static byte[] Message(string edition, string release, byte[] bin, byte[] manifest)`
  - `static string Sign(string privatePem, string password, string edition, byte[] bin, byte[] manifest)`, which returns the base64 signature (release read from the manifest)
  - `static bool Verify(string? publicPem, string signature, string edition, byte[] bin, byte[] manifest)`, which never throws on malformed input
  - `static (string PrivatePem, string PublicPem) Generate(string password)`
  - `static string? EmbeddedPublicKey()`, which reads resource `firmware-signing.pem` or returns null

- [ ] Step 1, failing tests in `FirmwareSignatureTests.Run()` with a key generated in the test:
  - valid signature verifies;
  - flipping one BIN byte fails;
  - a changed manifest `release` fails;
  - edition `core` instead of `full` fails;
  - null public key fails;
  - `"not-base64"`, a 63-byte signature and a 300-char string fail without throwing;
  - `Sign` with the wrong password throws `CryptographicException`;
  - `Message` bytes equal the exact constraint string for known inputs.
- [ ] Step 2: build. Expected: CS0103 `FirmwareSignature` missing.
- [ ] Step 3: implement. Use `ECDsa.Create(ECCurve.NamedCurves.nistP256)`, `ExportEncryptedPkcs8PrivateKeyPem(password, new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600000))`, `ImportFromEncryptedPem`, `ExportSubjectPublicKeyInfoPem`, and `SignData` / `VerifyData` with `DSASignatureFormat.IeeeP1363FixedFieldConcatenation`.
- [ ] Step 4: `dotnet build` then `--self-test`. Expected: PASS.

### Task 2: CLI key generation and signing

**Files:** Modify `app/Program.cs`. Test in `app/FirmwareSignatureTests.cs`.

**Interfaces:**
- Produces:
  - `RedBladePlus-Studio.exe --generate-signing-key <directory>` writes `firmware-signing-private.pem` (encrypted) and `firmware-signing-public.pem`. It refuses a directory inside a Git checkout, refuses existing files, and exits 2 if the password variable is empty.
  - `RedBladePlus-Studio.exe --sign-firmware <private.pem> <edition> <bin> <manifest> <out.sig>` writes the `.sig` through a temp file then a move. It refuses an existing output.
  - `static int FirmwareSignature.RunCli(string[] args, Func<string,string?> environment)`, testable, returning 0 on success and 2 on usage or validation error.

- [ ] Step 1, failing tests: `RunCli` with temp dirs and a fake environment:
  - generate then sign gives a `.sig` that `Verify` accepts;
  - a second generate into the same dir returns 2;
  - an empty password returns 2;
  - signing to an existing output returns 2 and leaves the file unchanged;
  - a directory containing `.git` returns 2.
- [ ] Step 2: build. Expected: missing `RunCli`.
- [ ] Step 3: implement, then dispatch both flags from `Main` before the UI paths.
- [ ] Step 4: `--self-test`. Expected: PASS.

### Task 3: Broker requires a signature for external firmware

**Files:**
- Modify: `app/HardwareJobs.cs` (`JobRequest` adds `public string FirmwareSignature{get;set;}=""`; `Validate` external branch)
- Modify: `app/HardwareDiagnostics.cs:35` (diagnostic request)
- Test: `app/FirmwareSignatureTests.cs`

**Interfaces:**
- Consumes: `FirmwareSignature.Verify`, `EmbeddedPublicKey`.
- Produces: `internal static void ValidateExternal(JobRequest request, string? publicPem)` in `HardwareJobs`. `Validate` calls it with `FirmwareSignature.EmbeddedPublicKey()`. It throws `InvalidDataException("Downloaded firmware is not signed by RedBlade+. Use the bundled firmware.")`. A signature longer than 256 characters fails the existing bounds check.

- [ ] Step 1, failing tests:
  - a request with valid bin, manifest, SHA and signature passes `ValidateExternal(request, testPublicPem)`;
  - an empty signature throws `InvalidDataException`;
  - the same signature with the edition changed throws;
  - a null key throws;
  - a bundled-firmware request (empty `FirmwareBase64`) does not need a signature.
- [ ] Step 2: build or run. Expected: FAIL.
- [ ] Step 3: implement. Add a French entry for the new message in `StudioText.cs`.
- [ ] Step 4: `--self-test`. Expected: PASS.

### Task 4: Updater downloads and checks `.sig`; request carries it

**Files:**
- Modify: `app/Updates.cs` (`DownloadedFirmware` adds `string Signature`; `DownloadFirmwareAsync` downloads `<bin>.sig` via `Asset` + `VerifyPublishedSum`, max 256 bytes, and verifies it with `EmbeddedPublicKey`)
- Modify: `app/StudioActions.cs:83` (sets `request.FirmwareSignature=image.Signature`)
- Test: `app/UpdateTests.cs`

**Interfaces:**
- Consumes: Task 1, Task 3.
- Produces: `UpdateService(HttpMessageHandler handler, string? publicPem)`. The existing constructor uses `FirmwareSignature.EmbeddedPublicKey()`, so tests pass their own key.

- [ ] Step 1, failing tests in `UpdateTests`. The fake release adds a `.sig` signed with a test key:
  - download succeeds and `Signature` is set;
  - a release without `.sig` throws `InvalidDataException`, which is still an `IsAssetError`;
  - a `.sig` for other bytes throws;
  - `CanReuse` is unchanged.
- [ ] Step 2: run self-test. Expected: FAIL.
- [ ] Step 3: implement.
- [ ] Step 4: `--self-test`. Expected: PASS.

### Task 5: Release tooling, embedding and docs

**Files:**
- Modify: `app/RedBladePlus.Studio.csproj`: `<EmbeddedResource Include="Resources/firmware-signing-public.pem" LogicalName="firmware-signing.pem" Condition="Exists('Resources/firmware-signing-public.pem')" />`
- Modify: `tools/package_studio_release.py`: requires `dist/<bin>.sig` for both editions, copies them, adds them to SHA256SUMS and `require_absent`, and verifies them with `exe --verify-firmware-signature <edition> <bin> <manifest> <sig>` (a third CLI verb from Task 2's `RunCli`, exit 0 if valid).
- Test: `tests/test_tools.py`: missing `.sig` raises `ValueError` before any output is written (use the existing mocks/patch style).
- Modify: `docs/STUDIO_RELEASE.md` (+ FR if it exists), `docs/INSTALL.md` / `docs/INSTALL.fr.md` (one paragraph: downloaded firmware must be signed; bundled and manufacturer firmware unaffected), `CHANGELOG.md` (Unreleased, English), `HANDOFF.md`.

- [ ] Step 1: failing Python test, then run `python -m unittest tests.test_tools`. Expected: FAIL.
- [ ] Step 2: implement the packager check and the csproj line. Python tests: PASS.
- [ ] Step 3: docs. Key setup is done once by the user:
  1. set `REDBLADE_SIGNING_KEY_PASSWORD`;
  2. run `--generate-signing-key C:\<hors-dépôt>`;
  3. copy the public PEM to `app/Resources/firmware-signing-public.pem` and commit it;
  4. back up the private key offline;
  5. sign each BIN at release time.
- [ ] Step 4: full verification: `node --test app/Web/tests/*.cjs`, `python -m unittest discover -s tests -p "test_*.py"`, `dotnet publish …`, `--self-test`, `--ui-self-test`.

## Not in scope
- Signing the Studio exe itself (GitHub digest + SHA256SUMS remain its anchor).
- Changing the bootloader, or restricting manual sonixflasher or manufacturer-firmware recovery.
- Generating the real production key: that is the user's action, done once (Task 5 step 3).
