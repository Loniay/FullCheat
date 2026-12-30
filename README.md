# Full Cheat – Slime Rancher 1

Un menu de triche complet, dans le style du jeu. *English version below.*

> Mod de fan, non officiel. Slime Rancher appartient à Monomi Park. Aucun fichier du jeu n'est inclus ici : le menu utilise les images déjà présentes dans ton jeu.

## Ce que fait le mod

Appuie sur **F9** en jeu pour ouvrir le menu.

| Page | Ce qu'on peut faire |
|---|---|
| Accueil | Argent, clés, vie et énergie sans limite, heure de la journée, tout débloquer, construire un ranch complet |
| Enclos | Activer ou désactiver chaque enclos, choisir ce qu'il y a dedans et combien de slimes (1 à 50) |
| Drones | Installer, retirer, activer ou désactiver, par zone ou un par un ; vitesse et batterie infinie |
| Club 7Zee | Choisir son niveau de 0 à 28 avec une barre, et voir ce que chaque niveau donne |
| Objets | Se donner n'importe quel objet : aspipack, raffinerie, Décorizateur ou devant soi |
| Décorizateur | Remplir les échos, notes de musique et décorations |
| Zones | Ouvrir, fermer ou rejoindre chaque lieu |
| Défis | Finir les défis d'Ogden, Mochi et Viktor, et la commande du jour |
| Aspipack | Chaque amélioration, une par une |
| Labo | Plans, gadgets et raffinerie |
| Collections | Slimepedia, slimes scintillants, gordos, oasis, capsules au trésor |
| Succès | Choisir un par un les succès Steam à débloquer ou à retirer |

La **borne** au coin de chaque enclos garde son menu normal, avec une ligne en plus pour choisir le slime ou le contenu.

**F8** ramène au ranch. **F9**, **Échap** ou la croix ferment le menu.

## Installation

1. Il faut Slime Rancher **1.4.4** sur PC et le chargeur **UnityCoreMod**. Il est installé par la version *standalone* de [SRMP](https://satypardus.itch.io/slime-rancher-multiplayer-mod). Le mod n'est **pas** compatible avec SRML.
2. Copie `FullCheat.dll` dans le dossier `Mods` du jeu, à côté de `SlimeRancher.exe`.
3. Lance le jeu, charge une partie, appuie sur **F9** et clique sur « Activer ».

Pour l'enlever, supprime `Mods/FullCheat.dll`.

## À savoir

- **Copie tes sauvegardes avant.** Elles sont dans `%USERPROFILE%\AppData\LocalLow\Monomi Park\Slime Rancher`. Ce que tu changes est enregistré avec la partie.
- Le mod ne change rien tant que tu ne l'as pas activé dans la partie chargée. Dans une partie activée, les succès sont coupés, sauf si tu actives « Succès Steam » dans l'accueil du menu : ils partent alors vraiment sur ton compte. La page « Succès » permet aussi de débloquer ou de retirer ceux que tu veux, après confirmation. Un succès retiré perd sa date d'obtention.
- Pour interdire le mod dans une partie, crée `FullCheat/parties-protegees.txt` dans le dossier du jeu, avec le début du nom de sa sauvegarde sur une ligne.
- « Construire le ranch » remplace tous les enclos actuels.
- Prévu pour jouer seul. Il n'a pas été testé dans une partie multijoueur.
- Les styles secrets ne sont débloqués que si le DLC est installé sur ton compte.

## Compiler

Rien à installer, le compilateur est fourni avec Windows :

```powershell
.\build.ps1 -Game "D:\Steam\steamapps\common\Slime Rancher" -Install
```

---

# English

A full cheat menu for the first Slime Rancher, drawn in the game's own style. The menu is in English unless the game is set to French.

Press **F9** in game: unlimited money, keys, health and energy; plots and drones on or off one by one; 7Zee Club level slider (0–28) showing each level's rewards; any item in any quantity; Decorizer, places, rancher challenges, vacpack upgrades, lab, treasure pods, gordos, Steam achievements of your choice and more. The **terminal** at the corner of each plot keeps its normal menu and gains an entry to choose the slime or contents. **F8** takes you home.

**Install:** you need Slime Rancher **1.4.4** on PC and the **UnityCoreMod** loader, which the *standalone* version of [SRMP](https://satypardus.itch.io/slime-rancher-multiplayer-mod) installs (SRML is **not** supported). Copy `FullCheat.dll` into the game's `Mods` folder, load a save, press **F9** and click "Turn on".

**Good to know:** back up your saves first (`%USERPROFILE%\AppData\LocalLow\Monomi Park\Slime Rancher`), because changes are saved with the game. Nothing changes until you turn the mod on for a save, and achievements are off in that save unless you turn on "Steam achievements" on the menu's home page: they then really go to your account. The "Achievements" page also lets you pick which ones to unlock or remove, after a confirmation. A removed achievement loses its unlock date. "Build the ranch" replaces all current plots. Made for single player; not tested in multiplayer.

**Build:** `.\build.ps1 -Game "<game folder>" -Install`

Unofficial fan mod, not affiliated with Monomi Park. No game files are included. MIT license.
