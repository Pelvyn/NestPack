# NestPack

> Ce README est une traduction automatique de l'anglais à titre de référence uniquement ; si quelque chose n'est pas clair, les README chinois et anglais prévalent.

**Intégrez tout un dossier d'application dans un seul EXE.** Interface WinUI 3 réelle, 33 langues d'interface, AGPL-3.0-ou-plus, avis intégré de sécurité et de responsabilité.

NestPack est un packager Windows x64 à fichier unique pour Windows 10/11. Choisissez un dossier contenant le programme principal (un lanceur ou l'application elle-même), et NestPack compresse l'ensemble de l'arborescence du répertoire — EXE principal, DLL, plugins, ressources et dossiers vides — en un seul `.exe` autonome portant l'icône et les informations de version que vous avez choisies.

> **Vrai WinUI 3** : l'interface utilise des contrôles natifs du Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, sélecteurs natifs), pas WPF ni des contrôles dessinés à la main.

## Fonctionnalités

- **Vraie application de bureau WinUI 3** : SDK Windows App autonome, arrière-plan Mica sur Windows 11 (repli solide sur Windows 10), barre de titre native, suit le thème clair/sombre du système.
- **Un dossier pour un EXE** : conserve la structure des répertoires et les dossiers vides ; rassemble le programme principal, les DLL dépendantes, les plugins et les ressources.
- **Préparé une fois, puis lancé directement** : le lanceur natif `C++` extrait la charge utile vers `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` lors du premier lancement ; les lancements ultérieurs démarrent le programme principal depuis ce cache sans extraire ni vérifier à nouveau.
- **Choisissez un programme principal** : lorsqu'un dossier contient plusieurs fichiers `.exe`, choisissez celui qui doit démarrer.
- **Icône et informations de version** : extrait l’icône du programme principal par défaut, accepte un `.ico` personnalisé et écrit le nom de l’application ainsi que la version dans les ressources de l’exécutable généré.
- **33 langues d'interface** : anglais, chinois simplifié, chinois traditionnel, japonais, coréen, espagnol, français, allemand, italien, portugais (Brésil/Portugal), russe, ukrainien, polonais, néerlandais, suédois, danois, norvégien Bokmål, finnois, tchèque, slovaque, hongrois, roumain, bulgare, grec, turc, arabe, hébreu, hindi, indonésien, malais, thaï et vietnamien. Suit par défaut la langue d'affichage de Windows et peut être changé dans À propos → Langue de l'interface ; l'arabe passe en RTL.
- **Gestion du cache** : inspecter, ouvrir, supprimer ou vider les caches d'application préparés sans toucher aux EXE générés.
- **Ligne de commande** : le même `NestPack.exe` permet également de créer des paquets depuis la ligne de commande pour une utilisation CI.
- **Icône SVG faite à la main** : `assets/icon.svg` est une icône vectorielle dessinée à la main (pas de génération d'images par IA) ; les fichiers PNG/ICO sont générés localement à partir de celle-ci.
- **Avis de sécurité et de responsabilité** : affiché sur la page Pack et sur À propos → Sécurité & responsabilité en 33 langues.

## Comment ça marche

1. **Pack** : NestPack scanne le dossier, crée un manifeste (chemin, taille, CRC32, SHA-256), compresse chaque fichier avec Deflate brut, ajoute la charge utile au stub natif et modifie les ressources d'icône et de version.
2. **Premier lancement** : le stub vérifie et extrait la charge utile dans `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, puis écrit de manière atomique un marqueur `.ready`. Les lancements concurrents partagent un mutex et n’extraient pas deux fois.
3. **Lancements ultérieurs** : lorsque `.ready` existe, le stub lance le programme principal directement depuis le répertoire cache — pas d’extraction et pas de vérification répétée.

## Limites

- Windows 10/11 x64 uniquement ; les cibles 32 bits et ARM64 ne sont pas prises en charge.
- Limite par fichier : 2 Go ; les liens symboliques et les jonctions de répertoires sont ignorés.
- Les EXE générés ne sont pas signés par défaut et peuvent déclencher Windows SmartScreen ; signez-les avec votre propre certificat pour les versions publiques.
- La machine cible doit fournir les dépendances d'exécution externes telles que WebView2 Runtime ou le runtime VC lorsque l'application emballée en a besoin.
- Les anciens dossiers de cache restent jusqu'à ce qu'ils soient supprimés depuis la page du Cache ou manuellement.

## Construire

Exigences : .NET SDK 10, les packages NuGet `Microsoft.WindowsAppSDK` 2.7.2 et `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, et éventuellement MinGW-w64 pour reconstruire le lanceur `C++` à partir du code source.

Exécutez le script de construction en une étape `pwsh -File build.ps1` ; il restaure les fichiers binaires à partir de leurs copies textuelles `.b64`, reconstruit le stub natif lorsque MinGW est disponible, et exécute `dotnet build` pour l'interface WinUI 3. Pour ne construire que l'interface utilisateur, exécutez `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Le dépôt ne stocke que des fichiers texte ; les ressources binaires telles que `app.ico`, `app-icon.png` et `stub.exe` sont restaurées automatiquement lors de la construction.

Utilisation de l'interface en ligne de commande : `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Sécurité et avertissement

NestPack ne fait que compresser et emballer les fichiers que vous choisissez. Il ne scanne pas, ne révise pas et n'approuve pas ce que vous emballez, et vous êtes entièrement responsable des programmes que vous construisez et distribuez. N'emballez que des logiciels en lesquels vous avez confiance, respectez les lois applicables, et scannez et signez vos versions avant distribution. Les fichiers EXE générés ne sont pas signés par défaut.

Lisez les conditions complètes en chinois et en anglais dans [DISCLAIMER.md](../../DISCLAIMER.md). Une traduction localisée est fournie dans [DISCLAIMER.fr.md](DISCLAIMER.fr.md).

## Licence

NestPack est publié sous la **Licence publique générale Affero GNU v3.0 ou ultérieure (AGPL-3.0-or-later)** ; voir [LICENSE](../../LICENSE). Composants tiers : le lanceur intègre miniz (MIT) ; l'interface utilise Windows App SDK / WinUI 3 (MIT).

## Liens

- Documentation chinoise : [README.md](../../README.md)
- Documentation anglaise : [README.en.md](../../README.en.md)
- Sécurité et avertissement : [DISCLAIMER.md](../../DISCLAIMER.md)
- Licence : [LICENSE](../../LICENSE)

