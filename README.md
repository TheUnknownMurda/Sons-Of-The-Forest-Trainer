# Sons Of The Forest Trainer

![Accueil du trainer](docs/accueil.jpg)

Un trainer et gestionnaire de mods qui s'affiche par-dessus **Sons of the Forest** avec une touche : **F8**.
Plus de 100 options, les 308 objets du jeu, une carte en direct, et tes sauvegardes copiées d'un clic.

## Installer (pour tout le monde)

1. Télécharge **`Sons-Of-The-Forest-Trainer-Setup-….exe`** dans la [dernière version](../../releases/latest).
2. Lance-le et clique sur **Suivant** : le jeu est trouvé tout seul dans Steam.
3. Ouvre **Sons Of The Forest Trainer**, clique sur **Lancer le jeu**, charge une partie, puis appuie sur **F8**.

L'installateur ajoute aussi [RedLoader](https://github.com/ToniMacaroni/RedLoader) (le chargeur de mods) s'il manque.
Rien d'autre à installer, aucun droit d'administrateur. Après l'ajout de RedLoader, le premier lancement
du jeu prend 1 à 3 minutes : c'est normal.

> Windows SmartScreen peut afficher « Windows a protégé votre ordinateur » : l'installateur n'est pas
> signé. Clique sur **Informations complémentaires › Exécuter quand même**.

**Sans installation** : télécharge `Sons-Of-The-Forest-Trainer-…-portable.zip`, décompresse-le où tu veux et lance
`SonsOfTheForestTrainer.exe`. L'accueil a un bouton pour ajouter RedLoader et le mod.

**Tu avais SAM Trainer (1.0.x) ?** C'est son ancien nom : l'installateur le remplace, et tes réglages et tes copies
de sauvegardes sont repris.

**Désinstaller** : Paramètres Windows › Applications › Sons Of The Forest Trainer. Le mod est retiré du jeu ; tes réglages
et tes copies de sauvegardes sont conservés.

![Installateur](docs/installateur.png)

## S'en servir

| Geste | Effet |
|---|---|
| **F8** | Afficher ou cacher le trainer (Échap le cache aussi, la touche se change dans Réglages) |
| **Ctrl K** | Chercher n'importe quelle option ou n'importe quel objet |
| Étoile | Épingler une option sur l'accueil |
| Icône clavier | Donner une touche à une option (Retour arrière l'efface) |
| **Profils** | Appliquer d'un clic un lot de réglages, ou enregistrer les tiens |
| **Tout couper** | Remettre le jeu dans son état normal |
| Carte (Voyage) | Cliquer pour se téléporter, molette pour zoomer |
| Double-clic (Objets) | Ajouter l'objet à l'inventaire |

## Ce qu'il contient

| Page | Contenu |
|---|---|
| **Joueur** | Invincibilité, besoins, vitesse, saut, vol, fantôme, règles de mort |
| **Armes** | Munitions, cadence, dégâts, mêlée, un coup tue, batteries |
| **Objets** | Les 308 objets du jeu avec leurs icônes, kits, aimant, fabrication |
| **Construction** | Matériaux infinis, pose instantanée, réparation, feux, potagers, cuisson |
| **Monde** | Heure, saisons, météo, vent, arbres, contenants |
| **Créatures** | Gel, élimination, apparition, attaques, difficulté de la partie |
| **Compagnons** | Kelvin et Virginia : état, appel, soin, résurrection, confiance |
| **Véhicules** | Roue électrique, voiturette, deltaplane, radeau, traîneau, tyroliennes |
| **Voyage** | Carte en direct, grottes, bunkers, repères personnels, recherche d'objets |
| **Visuel** | Vision à travers les murs, vision claire, champ de vision, caméra libre |
| **Console** | Plus de 350 commandes de développement du jeu, avec suggestions |
| **Mods et copies** | Activer ou désactiver tes mods RedLoader, copier et restaurer tes sauvegardes |

![Page Voyage](docs/voyage.jpg)

![Page Objets](docs/objets.jpg)

![Page Joueur](docs/joueur.jpg)

## Bon à savoir

- **Multijoueur** : beaucoup d'options n'agissent que pour l'hôte (elles portent alors la mention « hôte seulement »).
  Préviens les autres joueurs.
- **Fermer le trainer ne coupe pas les options** : utilise « Tout couper ».
- Les options marquées **mémorisé** restent dans ta sauvegarde.
- **Sauvegarder** écrit dans un emplacement à part, « Sons Of The Forest Trainer ». Tes parties ne sont jamais écrasées.
- Les copies de sauvegardes vont dans `Documents\Sons Of The Forest Trainer\Sauvegardes`.
- Les icônes et la carte sont lues dans ta propre copie du jeu au premier lancement, vers
  `%LOCALAPPDATA%\SonsOfTheForestTrainer\cache`.
- Le trainer et le mod se parlent par un canal local réservé à ta session Windows. Aucun port réseau n'est ouvert
  et rien n'est envoyé. Le seul téléchargement est celui de RedLoader (et de Microsoft Edge WebView2 s'il manque à Windows).

## Ce qui a été essayé

Windows 11, version Steam du jeu (build 20228174), RedLoader 0.8.6, en solo. Une mise à jour du jeu peut casser des options.

Pas encore vérifié en jeu : le multijoueur, le bouton « Sauvegarder », « Vision claire » dans les grottes, « Feux éternels »,
« Cuisson instantanée », « Structures indestructibles », « Fabrication gratuite », « Garder ses objets » et
« Consommables infinis ». Un souci ? Ouvre un [ticket](../../issues) avec le **Rapport de dépannage** (page Réglages).

## Développement

```powershell
.\build.ps1              # dossier dist, pour ton ordinateur
.\build.ps1 -Release     # installateur et version portable, dans release
```

Il faut Windows, le SDK .NET 10, et le jeu avec RedLoader lancé au moins une fois : le mod est compilé contre
les fichiers que RedLoader prépare à ce moment-là. L'installateur demande [Inno Setup 6.7](https://jrsoftware.org/isdl.php).
Le jeu est cherché dans Steam ; sinon, `-GameDir "D:\…\Sons Of The Forest"`.

| Dossier | Rôle |
|---|---|
| `src/SonsOfTheForestTrainer.Mod` | Mod RedLoader (C#, .NET 6) : `Core` = registre d'options et canal, `Features` = options |
| `src/SonsOfTheForestTrainer.App` | Application Windows (WPF et WebView2) |
| `src/SonsOfTheForestTrainer.App/ui` | Interface : `catalog.js` décrit les options, `app.js` les affiche |
| `installer` | Installateur Inno Setup |
| `tools` | Aperçu de l'interface sans le jeu (`node tools/preview.mjs`), tests en jeu, images de l'installateur |

Ajouter une option : une ligne `Reg.Toggle(...)` dans `Features`, une ligne dans `catalog.js` avec le même identifiant.

## Licence

Code sous licence [MIT](LICENSE). Composants d'autres auteurs : [THIRD-PARTY-NOTICES](installer/THIRD-PARTY-NOTICES.txt).

Projet non officiel, sans lien avec Endnight Games. Sons of the Forest appartient à ses propriétaires.
RedLoader est l'œuvre de [Toni Macaroni](https://github.com/ToniMacaroni). Pense à copier tes sauvegardes avant de t'amuser.
