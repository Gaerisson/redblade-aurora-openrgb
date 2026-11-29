# RedBlade+ (redblade-aurora-openrgb)

Firmware SonixQMK (C) + RedBlade+ Studio (C#/.NET 10 WinForms + WebView2, JS/HTML) pour le clavier Designed by GG Red Blade Full Size ISO (USB `320F:5136`, SN32F248B, 109 LEDs). Autres modèles (Red Blade 75) non supportés. Dépôt GitHub : Gaerisson/redblade-aurora-openrgb.

## Structure
- `app/` : Studio (`RedBladePlus.Studio.csproj`, Version 0.17.0), `Web/` (UI JS/CSS), `*Tests.cs` + `SelfTests.cs` (tests intégrés), `build.ps1`, `README.md`.
- `firmware/aurora_via/`, `firmware/common/` : firmware Full (RedBlade+ Full) ; Core = édition OpenRGB minimale.
- `tests/` : tests C hôte (`*_test.c`, stubs QMK) et Python (`test_*.py`) ; `app/Web/tests/*.cjs` : tests JS.
- `tools/` : `build.sh` (QMK épinglé), `package_release.py`, `package_core_release.py`, `package_studio_release.py`, `check_*.py`, `redblade.py`.
- `dist/` : BIN et manifests publiés ; `docs/` ; `docs/superpowers/{specs,plans}/`.
- Données liées : `fn-shortcuts.json`, `fn-shortcuts-core.json`, `led-map.json`, `aurora-key-map.json`.

## Commandes (sources : CONTRIBUTING.md, app/README.md, docs/STUDIO_RELEASE.md, .github/workflows/test.yml)
- Tests firmware hôte : `python3 -m unittest discover -s tests -p 'test_*.py'` ; `python3 tools/check_fn_map.py` ; suites C (protocol controls rendering recorder speed_typing keymap_hooks) compilées avec `cc -std=c11 -Wall -Wextra -Werror -O1 -g -DUSE_CIE1931_CURVE -fsanitize=address,undefined` : boucle complète dans CONTRIBUTING.md. Autres : `node --test app/Web/tests/*.cjs`, `python3 tools/check_release.py`, `./tests/windows_tools_test.ps1`.
- Build firmware : `tools/build.sh` (commit QMK épinglé).
- Build Studio (Windows, .NET 10) : `./app/build.ps1 [-HelperDirectory <dir sonixflasher>]` (publish self-contained win-x64 + self-test) ; équivalent `dotnet publish RedBladePlus.Studio.csproj -c Release -r win-x64 --self-contained true -o publish`.
- Tests Studio : `app/publish/RedBladePlus-Studio.exe --self-test` et `--ui-self-test` (résultat dans `self-test-results.txt` ; lancer via `Start-Process -Wait -PassThru -WindowStyle Hidden`).
- Release Studio : `python tools/package_studio_release.py --exe ... --sonix-source ... --libusb-source ... --helper-dir ... --output ...` (voir docs/STUDIO_RELEASE.md ; ne télécharge ni ne publie rien).
- CI : `.github/workflows/test.yml` (jobs windows-tools, protocol, firmware-build).

## Règles propres
- Versions Studio et firmware indépendantes (Studio 0.17.0 : Full 0.16.0, Core 0.12.1 ; firmware téléchargé signé, voir docs/STUDIO_RELEASE.md). Ne pas écraser les assets de releases publiées.
- Changement de raccourci : mettre à jour ensemble `fn-shortcuts.json`, `docs/SHORTCUTS.md` (+ `.fr`) et les tests. Docs EN/FR en parallèle ; CHANGELOG en anglais.
- Firmware : travail coopératif borné, conserver le timer matrice/PWM partagé, pas de timer/interruption/buffer RGB en plus, surveiller flash/RAM (SRAM restante >= 64 octets pour Full), schéma de profil 1696 octets inchangé sauf décision explicite. Raw HID doit rester fonctionnel.
- Flash : jamais automatique ; bootloader physique requis (Fn+Esc 2 s) ; sauvegarde VIA privée avant flash ; fermer VIA/OpenRGB pendant l'accès HID (Raw HID partagé).
- Distinguer tests hôte et tests matériels ; ne jamais marquer un test physique non fait comme réussi ; pas de latence physique déduite de benchmarks HID.
- Aucun backup perso, identifiant ni métadonnées Git dans les assets de release ; sources QMK/dépendances complètes avec les BIN.
- Dépendances de build hors dépôt (défauts du csproj) : `../../../work/sonixflasher-3.1.0` et `../../../work/studio-prerequisites/MicrosoftEdgeWebview2Setup.exe`.

## Références
README.md / README.fr.md, CHANGELOG.md, CONTRIBUTING.md, docs/AUDIT.md, docs/STUDIO_RELEASE.md (partiellement daté : cite 0.11), docs/CONFIG_PROTOCOL.md, docs/EDITIONS.md, docs/SHORTCUTS.md, docs/INSTALL.md, docs/PERFORMANCE.md, docs/RGB_BRIGHTNESS.md, app/README.md, plan le plus récent : docs/superpowers/plans/2026-11-28-keyboard-lock.md (+ specs/).
