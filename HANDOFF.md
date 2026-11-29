# HANDOFF
- Date : 2026-11-29
- Dernier assistant : Claude Code (Opus 5.5)
- Branche : main (feat/studio-color-lab fusionnée en avance rapide) | release v0.17.0 publiée sur b113018

## Objectif
Faire évoluer RedBlade+ (firmware Full/Core + Studio) pour le Red Blade Full Size ISO. Audit complet du projet et corrections par lots : terminés, commités et poussés.

## Plan actif
Audit 2026-11-29 (résultats dans la conversation, résumés ici) :
- Lots 1 à 3 et signature firmware : faits, commités (9b5fd5c). Voir « Terminé ».
- Reste du lot 2, à décider : rotation/gestion des sauvegardes VIA privées (jamais supprimées automatiquement : suppression de données = accord utilisateur) ; tests de contenu des zips de release (nécessitent un arbre QMK).
- Lot 3 (sécurité) : fait. Canal broker traité par la signature des firmwares (plan docs/superpowers/plans/2026-11-29-firmware-signing.md, exécuté et coché). Reste possible : OpenRGB géré de la configuration lancé avec le jeton utilisateur (test matériel requis).
- Firmware (faible, optionnel, nécessite rebuild + flash) : `redblade_rgb_replay` devrait appeler `typing_clear()` (redblade_rgb.c:154) ; sinon Fn+F5 pendant un fondu réactif blanc donne des couleurs fausses en fin d'animation (débordement de `strength` dans typing_color).
- Plan antérieur docs/superpowers/plans/2026-11-28-keyboard-lock.md : terminé (release v0.16.0 stable vérifiée sur GitHub le 2026-11-29, tous les assets présents).

## Terminé
- Release v0.17.0 (2026-11-29) : Studio 0.17.0 (Full 0.16.0 et Core 0.12.1 inchangés), publiée stable et « latest » sur b113018 après CI verte sur main ; 12 assets (EXE, ZIP portable, sources Studio, BIN + .sig Full/Core, manifests, SHA256SUMS, sources QMK complètes Full 0.16.0 et Core 0.12.1 reprises de v0.16.0) ; empreintes distantes = locales ; `sha256sum -c` et vérification des signatures par l'exe téléchargé OK. Entrées de release : j-ai/work/release-0170-inputs, notes j-ai/work/release-notes-v0.17.0.md.
- Lot 1 (2026-11-29) : Studio ne retélécharge plus l'exe (54 Mo) ni les firmwares toutes les 10 min si le cache vérifié correspond au digest publié (`UpdateService.CanReuse`) ; erreurs d'assets (InvalidData/KeyNotFound…) isolées, échec logiciel n'empêche plus la préparation firmware (`IsAssetError`) ; broker remis à null avant relance (refus UAC ne bloque plus le matériel) ; `RgbSession.Restore` relance OpenRGB/Aurora même si l'arrêt du processus géré échoue ; UI : bandeau d'erreur effacé au succès suivant / quand l'hôte efface l'erreur, cases et listes resynchronisées si `patchProfile` échoue, envois `updateEffect` regroupés (80 ms), dialogue de mise à jour toujours fermable ; SHA256SUMS écrit en LF (`check_release.write_sha256sums`).
- Signature firmware (2026-11-29) : ECDSA P-256 (`app/FirmwareSignature.cs`), message signé = édition + release + SHA-256 BIN + SHA-256 manifest ; le broker (`HardwareJobs.ValidateExternal`) et l'updater (`<bin>.sig`) refusent tout firmware téléchargé non signé ; firmware inclus, procédure constructeur et SonixFlasher manuel inchangés ; CLI `--generate-signing-key` (dossier propriétaire seul, hors checkout Git, mot de passe `REDBLADE_SIGNING_KEY_PASSWORD`), `--sign-firmware`, `--verify-firmware-signature` ; packager Studio exige et vérifie les deux `.sig` ; docs STUDIO_RELEASE/INSTALL EN+FR, CHANGELOG « Unreleased ». Clé de production générée le 2026-11-29 par l'utilisateur (mot de passe saisi par lui) : privée dans `%USERPROFILE%
edblade-signing` (ACL propriétaire seul, À SAUVEGARDER HORS LIGNE), publique commitée dans `app/Resources/firmware-signing-public.pem` ; `dist/*.bin.sig` signés pour Full 0.16.0 et Core 0.12.1 et vérifiés par l'exe publié (échange d'édition refusé). Les 5 mineurs de la revue sont corrigés (message dédié release non signée via `UnsignedFirmwareException`, catch CLI complet, `--sign-firmware` valide édition/image et revérifie, génération sans paire incomplète, recette doc qui efface le mot de passe).
- Lot 3 (2026-11-29) : l'OpenRGB géré, lancé élevé pour un effet, n'est plus relancé par Restore après l'effet (`RgbSession.KeepManagedAfter` : seulement SetupOpenRgb) ; préversions désactivées par défaut (préférences déjà enregistrées conservées) ; `JobCleanup.IsProtectedJobName` exclut explicitement l'installation OpenRGB gérée (`RedBladePlusStudio-job-openrgb-1.1-*`).
- Lot 2 (2026-11-29) : `JobCleanup` purge les jobs de plus de 24 h sans sauvegarde privée (Studio au démarrage pour `%LOCALAPPDATA%\RedBladePlusStudio\Jobs` et `Sessions` ; broker élevé pour `%ProgramData%\RedBladePlusStudio-job-*`, uniquement les dossiers possédés par Administrateurs, sans suivre de liens) ; bouton Annuler affiché seulement si le job lit le fichier cancel (`HardwareJobs.Cancellable`, champ `job.cancellable`) ; échec avant staging (verrou pris, requête refusée) écrit quand même result.json, message du verrou explicite ; exigences firmware 0.10–0.15 vérifiées sur les 4 profils (`StudioForm.MissingFirmwareFeature`) ; scripts de release : refus d'écraser un asset existant (`require_absent`), version de l'exe = version du csproj (`file_version`/`require_version`), timeout 600 s du self-test ; UI : message dédié « sélectionnez des touches » séparé de la palette (`effectValidity`), sélection propagée à un effet « touches sélectionnées » actif, Ctrl+Z/Y ignorés quand un dialogue est ouvert. Surveillance sonixflasher : déjà présente (message après 30 s, jamais tué), non modifiée.
- 0.16.0 : verrouillage clavier Fn+L / Fn+Maj+L (commit 85d9c36). Release v0.16.0 stable publiée (vérifiée : `gh release view v0.16.0`).

## Fichiers modifiés (non commités)
Aucun après le commit du correctif de test.

## Décisions importantes
- Studio/Full 0.16.0 ; Core 0.12.1 ; schéma de profil 1696 octets inchangé. Lot 1 sans changement firmware.
- Anti-AFK arrêté par le délai de sécurité optionnel : comportement voulu et testé (tests/options_test.c), pas un bug.
- Flash jamais automatique ; bootloader physique requis.

## Tests (2026-11-29, Claude Code)
- Après signature firmware : python 20 OK ; node 30/30 ; publish OK ; `--self-test` PASS ; `--ui-self-test` PASS ; essai CLI réel (clé jetable) OK. Attention : `dotnet build` sans `-r` sort dans bin/Release/net10.0-windows (pas win-x64). Avant : `node --test app/Web/tests/*.cjs` 30/30 OK ; `python -m unittest discover -s tests -p "test_*.py"` 19 OK ; `dotnet publish` Release win-x64 sans erreur ; `--self-test` PASS (124 assertions + suites update, purge, annulation, exigences 4 profils) ; `--ui-self-test` PASS.
- CI GitHub sur 9b5fd5c : protocol, windows-tools (couvre windows_tools_test.ps1), firmware-build OK ; studio-build en échec : le test « dossier planté non administrateur » supposait un processus non élevé, or les runners GitHub sont élevés (dossiers créés possédés par Administrateurs). Code produit correct ; test corrigé (propriétaire fixé explicitement à l'utilisateur). Résultat CI du correctif : voir le dernier run de la branche.
- Non relancés localement : suites C firmware hôte (firmware inchangé, couvertes par la CI protocol), `check_release.py`.
- Non testés (chemins admin/réels) : purge protégée par le broker élevé, result.json écrit sur verrou pris, refus UAC réel, échec réel de Kill OpenRGB, cycle de mise à jour 10 min.
- Tests matériels 0.16 : aucun.

## Bugs connus / risques
- Full 0.16 jamais flashé ni validé physiquement.
- docs/STUDIO_RELEASE.md décrit encore 0.11 ; make-feature-visual.py affiche « 0.12 ».
- Build outputs (app/bin, obj, publish, tests/*.exe) : vérifiés ignorés par Git.

## Prochaine action
Flasher et valider Full 0.16.0 sur le clavier (jamais fait) : Fn+L / Fn+Maj+L, veille USB, Aurora ; consigner le résultat. Sauvegarder hors ligne `%USERPROFILE%edblade-signing`. Prochaine release : signer les nouveaux BIN avant packaging. Décisions ouvertes : sauvegardes VIA privées, OpenRGB de configuration avec jeton utilisateur ; optimisations mesurables (snapshot d'état toutes les 200 ms, regex par frappe), accessibilité UI, défaut vague Fn+F5 (firmware).
