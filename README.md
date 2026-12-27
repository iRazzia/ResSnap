<p align="center">
  <img src="assets/logo.png" alt="ResSnap logo" width="128">
</p>

<h1 align="center">ResSnap</h1>

<p align="center">
  Basculer entre deux réglages d'écran (résolution et Hz) avec un raccourci clavier.
  <br>
  <strong>Français</strong> · <a href="README.en.md">English</a>
</p>

---

**ResSnap** est un petit outil communautaire Windows pour passer d'un réglage d'écran à un autre en un raccourci clavier (par exemple 1920 × 1080 @ 400 Hz ↔ 1440 × 1080 @ 360 Hz).

Fait par **Razzia**.

## Fonctions

- Deux profils : **A** (résolution et fréquence actuelles de l'écran) et **B** (écran, résolution et fréquence choisis).
- Raccourci clavier global (par défaut `F8`), modifiable, actif en jeu et en arrière-plan.
- Applications liées : associe un `.exe` du PC (liste des applications ouvertes ou parcours du disque) à une résolution. Quand ce logiciel démarre, ResSnap l'applique ; quand il se ferme, la résolution d'avant revient rapidement.
- Choix des Hz : la fenêtre de résolution d'un `.exe` liste les fréquences disponibles pour la résolution choisie sur l'écran, en plus des valeurs personnalisées.
- Résolutions personnalisées : saisis ta propre largeur, hauteur et fréquence, pour le profil B ou pour un `.exe`.
- Interface en 9 langues : français, anglais, espagnol, allemand, portugais, italien, russe, chinois et japonais. La langue se choisit en haut de la fenêtre.
- Bouton **Aide** en haut de la fenêtre : explique chaque section (profils, raccourci, applications, sécurité) dans la langue choisie.
- Retour automatique vers A après N secondes si B n'est pas confirmé (`Échap` / `Entrée`), et retour à la résolution de base à la fermeture de ResSnap.
- Raccourci ajouté au menu Démarrer : tape `ResSnap` dans la recherche Windows pour ouvrir l'app.
- Détection automatique des écrans et des modes réellement supportés.
- Interface sombre, icône dans la zone de notification, réduction vers l'icône cachée.
- Démarrage avec Windows (option décochable).
- Réglages gardés en mémoire dans `%APPDATA%\ResSnap\settings.ini`.

## Utilisation

1. Télécharge `ResSnap.exe` dans la page **Releases**.
2. Lance-le. Windows peut afficher un avertissement SmartScreen car l'exe n'est pas signé : clique sur **Informations complémentaires** puis **Exécuter quand même**.
3. Choisis le profil B (écran, résolution, fréquence) et, si besoin, change le raccourci.
4. Pour qu'un logiciel applique une résolution à son démarrage, clique sur **Ajouter un .exe**, choisis le programme dans la liste des applications ouvertes (ou **Parcourir**), puis choisis sa résolution et sa fréquence. **Modifier** change la résolution, **Supprimer** retire la règle.
5. Appuie sur le raccourci : l'écran passe sur B. Confirme pour garder B, ou laisse le délai revenir sur A.

Aucune installation, aucun pilote, aucune connexion réseau. L'app n'écrit que ses propres réglages, la clé de démarrage Windows, un raccourci dans le menu Démarrer et l'entrée App Paths.

## Anti-triche

ResSnap utilise uniquement des fonctions publiques de Windows : changement de résolution (`ChangeDisplaySettingsEx`), raccourci global (`RegisterHotKey`) et lecture du clavier pendant la saisie d'une touche. Il n'écrit pas dans les jeux, ne lit pas leur mémoire, n'injecte rien et n'envoie aucune entrée.

## Compilation

Le code est en C# 5 (WinForms, .NET Framework 4), sans dépendance externe. Il se compile avec le `csc.exe` intégré à Windows :

```bash
bash tools/build.sh
```

Le résultat est `dist/ResSnap.exe`.

## Structure du projet

| Fichier | Rôle |
|---|---|
| `src/Program.cs` | Point d'entrée et infos de l'exe |
| `src/Native.cs` | Appels Windows (écrans, modes, raccourci, clavier, registre) |
| `src/Lang.cs` | Traductions de l'interface |
| `src/Settings.cs` | Sauvegarde des réglages et démarrage avec Windows |
| `src/MainForm.cs` | Fenêtre, contrôles, icône de notification |
| `src/MainForm.Logic.cs` | Logique A ↔ B, confirmation, raccourci |
| `src/Controls.cs`, `src/FlatCombo.cs` | Thème et contrôles dessinés à la main |
| `src/Overlay.cs` | Fenêtre de confirmation |
| `src/AppDialog.cs` | Dialogue de résolution (préréglages, liste des Hz et valeurs personnalisées) |
| `src/AppPickerDialog.cs` | Choix de l'application à lier (applications ouvertes ou parcours) |
| `src/HelpDialog.cs` | Fenêtre d'aide |
| `src/app.manifest` | Déclaration DPI |
| `tools/` | Script de compilation et génération de l'icône |

## Licence

MIT — voir [LICENSE](LICENSE).
