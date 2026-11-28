# HANDOFF
- Date : 2026-11-28
- Dernier assistant : Codex (reconstitué par Claude Code depuis l'historique)
- Branche : feat/studio-color-lab | commit : 85d9c36 (arbre propre avant ce handoff, à jour avec origin)

## Objectif
Faire évoluer RedBlade+ (firmware Full/Core + Studio) pour le Red Blade Full Size ISO. Dernière demande utilisateur : raccourci Fn pour désactiver toutes les touches (fond rouge/noir, touche de raccourci clignotante).

## Plan actif
docs/superpowers/plans/2026-11-28-keyboard-lock.md (spec : docs/superpowers/specs/2026-11-28-keyboard-lock-design.md). Ses 3 tâches de code sont cochées ; la case « Commit/push, build final, publication » est restée décochée alors que le travail semble fait (à confirmer).

## Terminé
- 0.16.0 : verrouillage clavier Fn+L (fond rouge) / Fn+Maj+L (noir), L clignote, Fn+L puis relâcher pour déverrouiller (CHANGELOG, commit 85d9c36).
- Avant : 0.15.0 intensité maximale des surbrillances modifieurs ; 0.14.x atténuation du fond (spotlight) ; audit luminosité (docs/RGB_BRIGHTNESS.md).
- Selon l'historique Codex : release stable v0.16.0 publiée sur GitHub (EXE, BIN, sources) et CI verte (windows-tools, protocol, firmware-build). Non revérifié ici (à confirmer : `gh release view v0.16.0`).

## En cours
Rien d'identifié ; aucun changement de code non commité.

## Fichiers modifiés (non commités inclus)
- Non commités : AGENTS.md, CLAUDE.md, HANDOFF.md (ajoutés par ce handoff).
- Dernier commit 85d9c36 : firmware/aurora_via, app/ (Studio, Web), docs/SHORTCUTS*, guides PNG/SVG, CHANGELOG.

## Décisions importantes
- Studio/Full 0.16.0 ; Core reste 0.12.1 (BIN inchangé) ; schéma de profil 1696 octets inchangé.
- Verrouillage runtime uniquement (non sauvegardé), effacé à la suspension USB ; récupération Fn+L physique conservée après remap VIA ; proxy de driver hôte en flash, aucun buffer/timer RGB ajouté ; SRAM restante >= 64 octets.
- Flash jamais automatique ; bootloader physique requis.

## Tests
- Rapporté par l'historique Codex : Studio `--self-test` 124 assertions OK, interactions WebView2 OK, CI GitHub verte sur 85d9c36. Non relancé par Claude Code.
- Tests matériels 0.16 : aucun (le clavier n'est pas encore flashé en Full 0.16).

## Bugs connus / risques
- Full 0.16 jamais flashé ni validé physiquement ; veille/réveil et extinction physique non testés.
- Correctif 0.14.1 (scintillement) : confirmé par l'utilisateur d'après l'historique ; 0.15 physique non confirmée (à confirmer).
- docs/STUDIO_RELEASE.md décrit encore 0.11 (daté).
- Installation OpenRGB sur PC vierge et acceptation physique du Core non vérifiées.
- tests/*.exe, __pycache__, app/bin, obj, publish présents dans l'arbre : vérifier qu'ils sont ignorés par Git (à confirmer).

## Prochaine action
Flasher Full 0.16.0 via Studio > Setup (sauvegarde VIA d'abord, bootloader physique Fn+Esc 2 s), puis valider Fn+L / Fn+Maj+L, déverrouillage, veille USB et Aurora, et consigner le résultat (CHANGELOG / docs matériel). Ensuite : cocher la dernière case du plan et mettre à jour docs/STUDIO_RELEASE.md.
