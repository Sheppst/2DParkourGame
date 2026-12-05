# CLAUDE.md — 2DParkourGame (« PièParPiè »)

## Concept et objectifs
- Jeu de plateforme / parkour 2D sous Unity.
- Spec de référence : page Notion « PièParPiè » (https://app.notion.com/p/409857f6262d80338ea0cddd6f1a37ec). La relire avant de coder une nouvelle partie.
- Objectifs : contrôles du joueur (3C), caméra qui coulisse, pièges et pièces, sauvegarde automatique, menus principal et pause, paramètres.

### Boucle OCR (Objectif, Challenge, Récompense), pas encore rédigée dans Notion
- Terme de game design : un objectif donne une raison de jouer, un challenge donne de l'importance, une récompense prouve que l'effort n'était pas vain, puis un nouvel objectif relance la boucle.
- **Récompense = deckbuilding de fin de niveau** : à chaque fin de niveau, le joueur obtient l'occasion de choisir des attributs.
- Chaque attribut a un **type**, et chaque type a une **couleur**.
- **Objectif** : aller du point A au point B. **Challenge** : le portail ne s'ouvre que si toutes les pièces sont récoltées ; sinon le Finish est une arche vide et il ne se passe rien au contact (`Finish.SetOpen`, appelé par l'`EntityManager` à chaque changement du compteur, `TotalCoins`).
- Types d'attribut (`AttributeType`) : Rouge (état d'esprit), Vert (environnement), Noir (offre du démon), Blanc (bénédiction de l'ange), Bleu (compétence énergétique), Violet (à définir). Les cartes (3 au choix, désintégration en pixels des 2 autres) : l'utilisateur fera les aplats, je ne prépare que le script de désintégration. Fait : `CardDisintegration` (sur l'`Image` d'une carte du Canvas, `Play()` / `ResetCard()`, événement `Finished`), qui dessine les morceaux via `PixelChunksGraphic`. Morceaux de 4 px réglables, partant en haut à droite en rétrécissant, de l'angle haut droit à l'angle bas gauche, 1,2 s réglables, temps non affecté par `timeScale`. Read/Write à cocher sur la texture pour ignorer les zones transparentes.
- **Écharpe du joueur** (`PlayerScarf`, racine 2 sous `PlayerManager`) : les 3 couleurs les plus présentes (hors blanc et noir) se mélangent en proportion ; la part de blanc éclaircit, la part de noir assombrit. Sans attribut : magenta. La liste `Attributes` est modifiable dans l'Inspector pour tester. Le sprite de l'écharpe est blanc et teinté en code.

### Direction artistique (notes manuscrites de l'utilisateur)
- Pixel art de style « 32 bits », 32 × 32 pixels par bloc, 1 bloc = 1 unité Unity. Assets générés par code (menu PieParPie > Generate Art).
- Personnage : cheveux blonds courts, t-shirt rouge, cargo gris, écharpe colorée. Il tient en grande partie dans un bloc, avec des espaces vides pour un aspect humain ; jusqu'à 4 pixels de débordement autorisés sur chacun des 8 côtés.
- Sol terre et herbe, chaque tuile remplit un bloc : dessus avec une bande d'herbe de 2 px (6,25 %) qui dépasse au-dessus (et sur le côté extérieur pour les bords), milieu en terre pleine, dessous irrégulier avec de petites roches qui pendent. Toutes les variantes de voisinage, peintes à la main depuis la Tile Palette (pas de Rule Tile : l'utilisateur n'en veut pas).
- Pièce : pièce dorée classique (inspirée du style Mario, sans copier le sprite).
- Piques : triangles grisés avec un reflet pour un aspect arrondi, 2 par bloc. Bande `SpikeStrip` : nombre de piques en stock, collider découpé selon les piques réellement posées (raycast sous chaque pique ; sans support, la pique est masquée et sa zone exclue). Orientable sol, plafond, murs. Segment droit uniquement. Base enfoncée de 4 px dans la surface et affichée derrière la terre (sortingOrder -1). Conflits entre bandes réglés ensemble par `SpikeStripResolver` (case d'un demi-bloc par pique) : même orientation, la bande la plus haute dans la Hierarchy garde sa pique ; perpendiculaires (coin rentrant), remplacées par une pique d'angle (pique normale tournée de 45°, milieu de la base dans l'angle) ; opposées (passage trop étroit, sol/plafond ou mur/mur), erreur de niveau signalée par un avertissement. Remplacement seulement en jeu, gizmos colorés dans l'éditeur. Outil éditeur `TrapSnapper` : 3 s après qu'un piège (SpikeStrip ou Trap) a été lâché, rotation au quart de tour, alignement sur la grille des demi-blocs et collage à la surface proche (même raycast).
- Finish : mini portail rose-violet dans une arche en bois aux bords droits, 1 bloc de large sur 4 de haut.
- Animations : règle de Notion, 2 images par transition, 3 à 4 transitions par animation. Faites (premier jet, à valider à l'œil) : saut sur place (6 images, la dernière gardée jusqu'à l'atterrissage) et empalement sur une pique de mur (6 images, joueur figé face à la pique, `impaleDelay` avant la réapparition ; pique de sol ou de plafond = rétrécissement). Images composées par morceaux (tête, torse, bras, jambes décalés) dans `PieParPieArt`, rangées dans `Art/Generated/Sprites/Poses` et assignées au prefab GameManager (`SpriteClip` dans `PlayerAnimator`). Mourir (autre), Se retourner : on garde l'existant ; Interagir : pas nécessaire.
- Animations en bâtonnets (premier jet, à valider en jeu) : croquis validés par l'utilisateur dans `Croquis/` (`croquis.py`, planches PNG, hors build), recopiés dans `PieParPieArt.RigClips` (mêmes angles). Le générateur dessine chaque bâtonnet en membre pixel art avec contour (manches, mains, cargo, chaussures ; côté caché plus sombre), dos en deux segments (`bend`), tête de la grille tournée au cou par pas de 15°, écharpe qui suit la tête. Toile 64 × 64, pivot au bassin et au sol. Clips : marche, course, prudence (boucles), sauts en marche / en course (dernière image gardée jusqu'au début de la chute), chute légère (T2 en boucle), chute forte (mêmes 4 premières images, puis T4 en boucle), tomber sur le sol, s'écraser. Les animations par scale/rotation sont gardées par-dessus, en attendant que l'utilisateur choisisse.
- Finish : prefab avec enfants `Arch` (toujours visible) et `Portal` (affiché seulement portail ouvert), pivot aux pieds, contact à l'intérieur de l'arche.
- Appliqué en jeu : sprite du joueur (`Body`, échelle 1, pivot aux pieds), écharpe `Visual > ScarfAnchor > Scarf` teintée en magenta « texture manquante » (aspect vide tant qu'aucun attribut), sprite de la pièce dans le prefab `Coin` (collider inchangé : 0,4 dans le monde).

## Façon de travailler (préférences de l'utilisateur, obligatoires)
- Langue : français.
- **Attendre un « feu vert » explicite avant de coder.** Une réponse à mes questions ne vaut pas feu vert.
- Ne rien coder hors de la demande. En cas de doute, demander plutôt que supposer.
- Si du code existant gêne une modification, demander avant de le réécrire.
- Commits et push seulement sur demande. Jusqu'ici, messages de commit en anglais (pas une consigne de l'utilisateur).
- `Test_Scene` est le bac à sable de l'utilisateur. Ne jamais y construire le vrai niveau ; s'en servir seulement pour de petites démos ou tests.
- Avant un test en Play Mode qui écrit `save.json`, prévenir l'utilisateur : le fichier est partagé avec ses parties (voir Bugs connus).
- Si la session tourne dans un worktree, `git merge --ff-only main` pour voir le travail de l'utilisateur.

### Erreurs déjà commises, à ne pas refaire
- J'ai commencé à coder alors que l'utilisateur répondait seulement à mes questions : attendre le mot « feu vert ».
- J'ai construit le niveau dans Test_Scene au lieu d'une scène de jeu séparée.
- J'ai inversé les proportions du joueur (plus large que haut) : il est plus haut que large.
- J'ai fait un niveau infranchissable (plateforme trop haute, piège trop proche) : vérifier l'atteignabilité par le calcul et par un test.
- Le texte de verrouillage voulu par l'utilisateur est « La partie ne peut être continuer dans l'état du jeu actuelle ». Dans le code, il est sans accents à cause de la règle ASCII ; il est modifiable dans l'Inspector.

## Conventions de code
- Chaque classe, struct, méthode et variable a un `/// <summary>` XML.
- Fichiers de code en ASCII uniquement : aucun accent, même dans les commentaires et les chaînes.
- Gérer toutes les erreurs possibles (vérifications de null, données corrompues, références manquantes), avec un message `[NomClasse]` dans les logs.
- Découper au maximum, puis compacter : peu de lignes, mais pas de lignes trop longues (environ 160 caractères maximum).
- **Aérer les méthodes** : une ligne vide entre chaque étape logique d'une méthode (garde, préparation, boucle, application, log). Le corps court d'une boucle va sur la ligne suivante, entre accolades sur une seule ligne. Exemple de l'utilisateur : `SpikeStrip.Prepare()`.
- **Aucune coroutine** (sauf pour d'éventuelles requêtes serveur) : minuteries faites à la main avec des `float`.
- Noms réels (`GameManager`, `PlayerManager`…). Les `Racine0/10/11/21` de `Assets/Scenes/--TEST--` ne sont que des exemples du modèle.

## Architecture « à racines »
Le modèle vient des exemples de l'utilisateur dans `Assets/Scenes/--TEST--`.
- **Racine 0 : `GameManager`.** Seul `MonoBehaviour` pilote, singleton `GM`, `DontDestroyOnLoad`, détruit tout doublon, `[DefaultExecutionOrder(-1000)]`. C'est un **prefab** (`Prefabs/GameManager.prefab`) dont les enfants sont les objets communs à chaque niveau : `Main Camera`, `FollowCamera`, `Player`, `Canvas`, `EventSystem`, `SceneLinker`. Au début de son Awake, `ReleaseChildren()` les sort dans la scène du niveau (avant `DontDestroyOnLoad`, même pour un doublon) ; un enfant désactivé dans l'éditeur est détruit. Dans `MainMenu`, l'instance a tous ses enfants désactivés. Il relaie Awake, OnEnable, Start, FixedUpdate, Update, LateUpdate, OnDisable, OnDestroy et OnApplicationQuit aux racines 1, via des méthodes `internal` (Awake, Bind, Tick, FixedTick, LateTick, Unbind…).
- **Racines 1 et 2.** Classes C# simples `[Serializable]`, exposées en `[field: SerializeField] public X Prop { get; private set; }` et instanciées dans l'Awake du parent avec `??= new()` (les valeurs de l'Inspector sont conservées). Elles accèdent à la racine 0 via `using static GameManager;` puis `GM.…`.
- **Racines indépendantes.** `MonoBehaviour` qui se gèrent seuls et renvoient leurs résultats à la branche principale.

| Racine 1 (sur le GameManager) | Racines 2 | Rôle |
|---|---|---|
| `InputManager` (`GM.Inputs`) | — | Actions de l'Input System créées en code et rangées dans des variables (MoveX, JumpPressed/Held, RunHeld, SneakHeld, InteractPressed, ExitPressed). Réassignation sauvegardée dans PlayerPrefs. |
| `PlayerManager` (`GM.Player`) | `PlayerController`, `PlayerAnimator`, `PlayerMechanism`, `PlayerDeath`, `PlayerScarf` | Déplacement ; animations par scale/rotation ; écrasement, interaction, détection par overlap box ; `PlayerDeath` est le point d'entrée unique de la mort (`Kill(source)`), qui refuse les doublons (déjà mort, réapparition, pause, gel, niveau fini). |
| `EntityManager` (`GM.Entities`) | — | Liste des entités, activation/désactivation sur demande ou selon la distance au joueur (objet entier), compteur `Coins`. |
| `LevelManager` (`GM.Level`) | — | Sauvegarde JSON, retour à la dernière sauvegarde, fin de niveau, liste et enchaînement des niveaux. Fichier `SaveSystem.cs` : `SaveData` et lecture/écriture sécurisées ; `LevelList.cs` : `LevelEntry` et `LevelOrder`. |
| `CameraManager` (`GM.Cam`) | `CameraFollow`, `CameraEffects` | Pilotage de la caméra Cinemachine ; effets gel du temps / tremblement / flash (`FreezeSettings`, `Shake()`, `FlashSettings` et `CameraEffect` qui les combine). Ajouté comme racine 1 de ma propre initiative, non prévu par la spec. |
| `MenuManager` (`GM.Menus`, fichier `Scripts/UI`) | — | Machine à états des menus en pile (demande de l'utilisateur) : Jeu > Pause > Paramètres > Réassignation, ou Principal > Paramètres > Réassignation. `Open(état)` seulement vers un enfant autorisé, `Close(état)` ferme aussi ce qui est au-dessus, `Back()` = Échap, un seul niveau (en jeu sans menu : ouvre la pause ; ignoré une fois le niveau fini). Tourne aussi dans le menu principal. `PauseMenu` et `SettingsMenu` ne sont plus que des vues (`Show`). |

Racines indépendantes :
- `SceneLinker` : fournit au GameManager persistant les objets de la scène (joueur, visuel, sprites du corps et de l'écharpe, caméra, caméra Cinemachine et source de tremblement, image de flash, menus, texte de fin) et dessine le gizmo du coyote time.
- `Entity` (abstraite), avec `Trap` (tue), `Coin` (ramassée), `Finish` (fin de niveau) et `SpikeStrip` (bande de piques). Le collider doit être en trigger et sur le même objet. Hook `Prepare()` appelé au début d'`Init`.
- `PlayerStart` : point de départ du joueur (pieds), gizmo à la taille du collider avec l'étiquette « Position Joueur » ; le `LevelManager` y place le joueur au Bind.
- `BlockZone` : fait son propre overlap, l'affiche en gizmo et signale au LevelManager que la sauvegarde est interdite.
- `DeathZone` (prefab `Prefabs/DeathZone`, placé par l'utilisateur) : zone rectangulaire, son propre overlap, gizmo rouge seulement dans l'éditeur. Pas une `Entity` (l'`EntityManager` désactive les entités lointaines). Au contact : `Kill(this)`, `PlayerDeath.FellInVoid`, le joueur garde sa vitesse (`PlayerController.Coasting`) et ses images de chute, la caméra se fige, retour à la sauvegarde après `voidDeathDelay` (0,6 s).
- `MainMenu`, `PauseMenu`, `SettingsMenu`, `CardDisintegration`.
- Interface `IInteractable` : aucune implémentation pour l'instant.

Ordre dans `GameManager.Update` : Inputs → Menus (Échap) → Player → Entities → Level → Cam. Caméra dans LateUpdate.

## Dossiers (`2DParkourGame/Assets/`)
- `Scripts/Core` : GameManager, InputManager, SceneLinker.
- `Scripts/Player`, `Scripts/Entities`, `Scripts/Level`, `Scripts/Camera`, `Scripts/UI` : voir le tableau ci-dessus (`Scripts/UI` contient aussi `CardDisintegration` et `PixelChunksGraphic`).
- `Editor/PieParPieSetup.cs` : outil de setup des scènes. `Editor/PieParPieLevels.cs` (menu **PieParPie > Setup Levels**, `RunBatch`) : remplit les scènes de `Scenes/Levels` avec ce qui leur manque (GameManager, Grid/Ground avec un petit sol, Entities, Global Light 2D, Finish, PlayerStart), supprime leur caméra seule, ajoute un PlayerStart à Game, remplit la liste des niveaux si elle est vide, Build Settings = MainMenu puis les niveaux. N'écrase rien. `Editor/LevelEntryDrawer.cs` : une entrée de la liste sur une ligne (numéro, scène).
- `Scenes/` :
  - `MainMenu.unity` : menu principal, première scène du build ;
  - `Levels/Level 1` à `Level 10` : les niveaux, créés par l'utilisateur et préparés par `PieParPieLevels` ;
  - `Game.unity` : niveau de test, hors build et hors liste (aucune sauvegarde écrite sur le disque) ;
  - `Test_Scene.unity` : bac à sable de l'utilisateur, hors du build ;
  - `--TEST--/` : exemples Racine de l'utilisateur.
- `Prefabs/` : GameManager (avec joueur, caméra, UI, EventSystem, SceneLinker), SpikeStrip, Trap, Coin (sprite généré), Finish (placeholder), DeathZone.
- `Art/Placeholders/` : sprite blanc, `GroundTile`, matériau `NoFriction`.
- `TextMesh Pro/` : ressources essentielles de TMP.

## Décisions de conception (et pourquoi)
- **GameManager persistant + `SceneLinker` par scène** : le GameManager survit aux changements de scène ; il ne peut donc pas garder de références vers les objets d'une scène.
- **Joueur** :
  - `Rigidbody2D` avec gravityScale 0, la gravité passant par un `ConstantForce2D` (exigé par la spec) ;
  - `BoxCollider2D` avec un matériau sans friction, pour ne pas coller aux murs ;
  - racine aux pieds, enfant `Visual` (pivot animé, aux pieds) puis petit-enfant `Body` (sprite), pour que les déformations partent des pieds.
- **Course en l'air** : la touche de course n'a aucun effet en l'air ; la vitesse prise au sol redescend à la marche en `airRunDecay` secondes.
- **Saut** : deux modes, `JumpMode.Fixed` ou `Variable` (relâcher la touche coupe la montée), pour que l'utilisateur compare. Coyote time défini en **distance**, affiché en gizmo cyan aux pieds. Mémorisation de l'appui (jump buffer) en secondes.
- **Prudence** : comme dans Minecraft, plus lent et impossible de tomber d'un rebord, grâce à une détection du sol décalée dans le sens du mouvement.
- **Détection des entités** : overlap box à la taille du collider plus une marge. Pas de `MonoBehaviour` relais pour les collisions.
- **Mort** : `Debug.Log`, commandes bloquées, puis retour à la dernière sauvegarde après `deathDelay`.
- **S'écraser** : à l'atterrissage, si la vitesse de chute dépasse `crashSpeed` (variable réglable). Ni mort ni dégâts.
- **Chutes et réception** (choix de l'utilisateur) : la chute commence dès que la vitesse verticale est négative (même après un saut). Elle devient forte au-delà de `crashSpeed` et se termine alors en écrasement, sinon en « tomber sur le sol ». Blocage des commandes (`PlayerController.Stunned`, distinct de `Locked`) à partir de `receptionLockImage` (2), pendant `landStun` (0,25 s) ou `crashStun` (0,84 s), indépendamment de la durée de l'animation : blocage plus court, bouger interrompt l'animation ; plus long, la dernière image est gardée. Numéros d'images de chute réglables (`fallLightLoopImage` 3, `fallStrongStartImage` 5, `fallStrongLoopImage` 7). Écrasement seulement : tremblement de caméra (`GM.Cam.Effects.Shake()`) et rebond du corps (`crashBounceHeight`, `crashBounceTime`) au passage de la 1re à la 2e image.
- **BlockZones** : c'est l'utilisateur qui les place. Elles déterminent ce qu'est une « situation bloquante » pour la sauvegarde.
- **Pièces** : désactivées, jamais détruites. Seules les pièces présentes dans la dernière sauvegarde comptent ; une mort fait réapparaître celles qui ne sont pas sauvegardées. L'identifiant d'une pièce vient de sa position de départ.
- **Sauvegarde** :
  - une seule écriture, à la première frame où le joueur est au sol, immobile, a bougé à la frame précédente, n'est pas dans une BlockZone et n'est ni mort ni arrivé ;
  - fichier JSON dans `persistentDataPath/save.json`, écrit via un fichier temporaire pour ne jamais laisser un fichier à moitié écrit.
- **Niveaux** (choix de l'utilisateur) :
  - liste `levels` du `LevelManager` (prefab GameManager), entrées `{ scène, numéro }`, numéros à partir de 1, trous gardés ;
  - dans l'éditeur, 1 s après la dernière modification (`OnValidate` du GameManager), une entrée qui prend un numéro déjà pris pousse de +1 toutes les autres de ce numéro ou plus, puis la liste est triée et ses scènes ajoutées aux Build Settings ;
  - fin de niveau : message, puis niveau suivant après `finishDelay` ; après le dernier de la liste, retour au menu.
- **Sauvegarde et niveaux** : `SaveData.Level` (chemin de la scène) et `HasPosition`. En arrivant dans un niveau, la sauvegarde repart de son PlayerStart. Au Finish, elle passe au départ du niveau suivant ; seul le dernier niveau de la liste la marque `Finished` (Continuer verrouillé avec un message, masqué sans sauvegarde). Continuer ouvre le niveau sauvegardé à la dernière position. Tout nouveau paramètre utile d'une scène à l'autre doit être ajouté à la sauvegarde (consigne de l'utilisateur).
- **Caméra (Cinemachine 3.1.4, demandé par l'utilisateur)** :
  - `Main Camera` porte un `CinemachineBrain` ; l'enfant `FollowCamera` du prefab GameManager porte `CinemachineCamera`, `CinemachinePositionComposer`, `CinemachineImpulseListener` et `CinemachineImpulseSource` (références `FollowCamera` et `ShakeSource` du `SceneLinker`) ;
  - le suivi se règle sur le composer : zone morte 0,4 (ancien `reduction` 0,6), amortissement 0,75, anticipation selon la vitesse (`Lookahead` 0,12 s), limite dure 0,5 de l'écran (le point suivi ne dépasse jamais la moitié de chaque demi-côté), `TargetOffset` 1,40625 au-dessus des pieds ;
  - `CameraFollow` ne fait que piloter le composer : retour au centre après `returnDelay` d'immobilité au sol (zone morte coupée, `returnDamping`), cible retirée pendant une chute dans une DeathZone (caméra figée), limite dure coupée après toute mort jusqu'à ce que le joueur y revienne (glissement) ;
  - le recentrage après immobilité n'existe pas nativement dans le `Position Composer` (seulement sur les axes de saisie), d'où ce pilotage ;
  - tremblement (choix de l'utilisateur : tout se règle sur le composant) : forme, durée et force se règlent sur le `CinemachineImpulseSource` de la `FollowCamera` (forme Custom à 6 allers-retours amortis, 0,25 s, force = longueur de `Default Velocity`, 0,15). Le code (`CameraEffects.Shake()`) ne fait que le déclencher, dans une direction tirée au hasard. Impulsions en temps du jeu : figées pendant la pause et le gel, puis reprises ;
  - le gel du temps met `Time.timeScale` à 0 ; gel et flash tournent en temps réel ;
  - l'outil `PieParPie > Setup Cinemachine Camera` qui a construit la `FollowCamera` a été supprimé (accord de l'utilisateur) : `PieParPieSetup` ne connaît pas Cinemachine, ne pas lui faire régénérer le prefab GameManager.
- **Pause** : `Time.timeScale = 0`, recalculé par `GM.RefreshTimeScale()` à partir de la pause et du gel. Pendant la pause, l'`InputManager` n'enregistre rien (consigne de l'utilisateur) : les valeurs maintenues (MoveX, JumpHeld, RunHeld, SneakHeld) gardent leur état d'avant la pause, aucun appui n'est compté, seule la sortie est lue. La touche Échap qui annule une réassignation n'est pas relue la même frame.
- **Réapparition** : `PlayerController.ResetState` sonde le sol tout de suite, une réapparition au sol n'est donc pas un atterrissage (ni réception ni blocage).
- **Fin de niveau** : `GM.Player.Freeze()` fige le joueur sur place (`FreezeAll`) jusqu'au niveau suivant (choix provisoire de l'utilisateur). Un refus de mort n'est écrit qu'une fois par contact.
- **Touches par défaut** : Q/D, Espace, E, Shift, F, Échap. Elles sont liées par caractère (`<Keyboard>/#(q)`) pour rester justes en AZERTY.
- **Paramètres** : volume (`AudioListener`, PlayerPrefs), réassignation des touches, résolution.
- **Distance des entités** : désactivation de l'objet entier.
- **Forme du joueur (spec)** : cube de base de taille 2, avec des proportions par côté (gauche 0.5, bas 1, droite 0.5, haut 0.75 de 2). Le collider colle à l'apparence du sprite généré : 0,5 × 0,90625 (16 × 29 pixels), offset 0,453125, pivot aux pieds. Plus besoin du cube d'exemple.

## Environnement
- Unity **6000.3.9f1** (Unity 6.3), URP 2D.
- Input System 1.18.0, avec `activeInputHandler` = nouveau système uniquement.
- Autres packages : uGUI 2.0 (TMP inclus), 2D Tilemap et Tilemap Extras, 2D Animation, Test Framework 1.6, Cinemachine 3.1.4.
- Chemin de l'éditeur sur l'ancien PC : `G:\Softwares\Unity\6000.3.9f1\Editor\Unity.exe`.

## PieParPieSetup (menu **PieParPie > Setup Game + Main Menu**)
- Crée si absents : les assets placeholder, les prefabs, le prefab `GameManager` (joueur, caméra, UI, EventSystem, SceneLinker ; sprites générés s'ils existent), `Game.unity` (instance du prefab, sol en tiles, entités, BlockZone, lumière 2D globale) et `MainMenu.unity` (instance du prefab aux enfants désactivés). Met à jour les Build Settings (MainMenu puis Game).
- N'écrase rien : une scène existante est ignorée. Pour la régénérer, supprimer `Game.unity` ou `MainMenu.unity`.
- Ne touche jamais à `Test_Scene`.
- Si TMP Essentials manque, l'outil l'importe : le relancer une fois l'import terminé.
- En batchmode, l'import TMP est asynchrone : importer le paquet avec `-importPackage "<PackageCache>/com.unity.ugui@*/Package Resources/TMP Essential Resources.unitypackage"`, puis lancer `-executeMethod PieParPieSetup.RunBatch`.
- Pièges de l'API corrigés dans l'outil :
  - ouvrir ou créer une scène décharge les assets non référencés : créer les assets **après** `NewScene` ;
  - appeler `CompositeCollider2D.GenerateGeometry()` après avoir peint les tiles, sinon le sol est sauvegardé sans collision ;
  - l'EventSystem utilise les références de la map UI de `InputSystem_Actions.inputactions`, car `AssignDefaultActions()` plante en batchmode.

## Tester
- Dans l'éditeur : lancer MainMenu (parcours complet) ou Game (directement). Réglages dans l'Inspector du GameManager.
- Niveau validé au calcul : saut d'environ 2,4 de haut, environ 2,85 unités parcourues au-dessus de 0,5 en marchant. Plateformes à 2 de haut maximum, murets à 1.
- Tests automatiques : aucun dans le repo. J'ai validé avec un script temporaire en Play Mode lancé en batchmode, depuis supprimé. Il :
  - ajoute un clavier virtuel avec `InputSystem.AddDevice<Keyboard>()` et `QueueStateEvent` ;
  - règle `InputSystem.settings.backgroundBehavior = IgnoreFocus` et `editorInputBehaviorInPlayMode = AllDeviceInputAlwaysGoesToGameView`, sinon les touches n'arrivent pas en batchmode ;
  - maintient Espace environ 0,4 s : en saut variable, un simple appui donne un mini-saut.

  Résultat : niveau terminé, 4 pièces sur 4, aucune mort.
- Un batchmode ne peut pas tourner sur le projet pendant qu'Unity l'a ouvert. Utiliser un worktree ou fermer Unity.

## Bugs connus et pièges
- Le `save.json` (`AppData/LocalLow/DefaultCompany/2DParkourGame/`) est commun à l'éditeur, aux tests et aux parties : un test peut écraser une partie.
- Le message de verrouillage de Continuer est écrit sans accents (règle ASCII) ; il est modifiable dans l'Inspector de `MainMenu`. L'utilisateur veut retravailler le bouton Continuer plus tard.
- Pas de `.gitattributes` : mes fichiers sont en fins de ligne LF, ceux de l'utilisateur en CRLF.
- Sur l'ancien PC, `git fetch` a échoué sur une erreur de certificat SSL (« unable to get local issuer certificate »).
- Deux entités à la même position ont le même identifiant de sauvegarde ; un avertissement s'affiche.
- `PieParPieSetup` remet encore `Game` dans les Build Settings s'il est relancé : relancer ensuite `PieParPie > Setup Levels`.
- La liste des niveaux stocke le chemin des scènes : renommer ou déplacer une scène casse son entrée (affichée en rouge dans l'Inspector).

## Topo d'avancement au 02/12/2026 (avant transfert vers l'autre PC)

### Fait depuis le dernier transfert (18/11)
- Commités : pixel art généré, `SpikeStrip` et `TrapSnapper`, `PlayerDeath`, poses de saut et d'empalement, écharpe colorée, portail fermé sans toutes les pièces, désintégration des cartes, collider ajusté au sprite, animations en bâtonnets (`0a58787`), 10 niveaux préparés avec liste ordonnée, enchaînement, `PlayerStart`, sauvegarde par niveau et outil `PieParPie > Setup Levels` (`3fcb84d`).
- Prêt à pousser, pas encore commité (plus les modifications de l'utilisateur dans `Level 1`) :
  - blocage réglable après une réception (`landStun`, `crashStun`) et numéros d'images de chute réglables ;
  - `DeathZone` (script et prefab) avec mort dans le vide (vitesse gardée, caméra figée, `voidDeathDelay`) ;
  - caméra passée sous **Cinemachine 3.1.4** (paquet ajouté à `Packages/manifest.json`, enfant `FollowCamera` du prefab GameManager) ;
  - corrections du 03/12 (voir plus bas) : tous les problèmes et optimisations listés, machine à états des menus.
- Sur l'autre PC : Unity installe Cinemachine tout seul à l'ouverture, d'après `Packages/manifest.json` (il ne détecte pas l'usage d'un paquet : c'est le manifeste qui compte).

### Batterie de tests (02/12, Play Mode en batch, scène `Game`, aucune écriture de `save.json`)
| # | Test | Résultat |
|---|---|---|
| 1 | Apparition au PlayerStart | OK, au sol en (0 ; 0) |
| 2 | Vitesses marche / course | OK, 4 et 7 |
| 3 | Saut maintenu / simple appui | 2,1 à 2,3 de haut (2,4 au calcul) / mini-saut 0,5 à 0,7 : OK |
| 4 | Tomber sur le sol (chute de 3) | OK : blocage dès la 2e image (0,05 s), durée 0,25 s |
| 5 | S'écraser (chute de 9, 22,8 > 20) | OK : blocage 0,84 s, tremblement visible ; limite dure respectée en chute (0,50 de la demi-hauteur) |
| 6 | Touche maintenue pendant le blocage | OK : ignorée (vitesse 0), puis 4 dès la fin |
| 7 | Prudence au bord | **Non testé** : le bord droit de `Game` est un mur, aucun bord vide repéré automatiquement. À tester à la main |
| 8 | Ramassage d'une pièce | OK (compteur +1) |
| 9 | Mort sur un `Trap` | OK : réapparition après 0,6 s à la dernière sauvegarde, pièces sauvegardées gardées |
| 10 | Chute dans une `DeathZone` | OK : `FellInVoid`, vitesse 4 gardée, caméra immobile pendant la mort, réapparition à 0,6 s, caméra revenue dans la limite en moins de 1,5 s |
| 11 | Pause (Échap) | OK : timeScale 0 puis 1 |
| 12 | Toutes les pièces puis Finish | OK : 4/4, portail ouvert, niveau fini |
| 13 | Retour au centre après immobilité | OK (testé juste avant : recentrage après 1,5 s) |
| — | Console | 0 erreur, 0 avertissement de compilation |

Non testé, car cela écrit `save.json` (à faire avec l'accord de l'utilisateur, ou à la main) : parcours MainMenu → Nouvelle partie → Level 1 → Level 2, Continuer, verrouillage après le dernier niveau, tri automatique de la liste des niveaux dans l'Inspector.

### Problèmes trouvés (tests et relecture du code), tous corrigés le 03/12 (détail plus bas)
Majeurs (confirmés en jeu) :
1. **Blocage à chaque réapparition** : `PlayerController.ResetState` remet `IsGrounded` à faux. Le premier pas physique compte donc un atterrissage, avec l'animation « tomber sur le sol » et 0,25 s de blocage, après chaque mort, au chargement d'un niveau et en Continuer. Correction proposée : initialiser `IsGrounded` par une sonde du sol au reset, ou ignorer le premier atterrissage après un reset.
2. **Saut rejoué après la pause** : un appui sur Espace pendant la pause (par exemple pour valider « Reprendre ») est mémorisé par le jump buffer, figé pendant la pause, puis le joueur saute à la reprise (0,54 de haut mesuré). Même risque pour Interagir. Correction proposée : vider le jump buffer (et les appuis) pendant la pause.

Mineurs :
3. **Message de verrouillage différent du texte voulu** : le code et `MainMenu.unity` affichent « continuee … actuel », alors que le texte voulu est « continuer … actuelle ». À corriger dans l'Inspector de `MainMenu`, ou par défaut dans le code.
4. **Sauvegarde perdue en cas de plantage** : `SaveSystem` fait `File.Delete` puis `File.Move`. Un plantage entre les deux ne laisse que `save.json.tmp`, que la lecture ignore. Utiliser `File.Replace`.
5. **Nouvelle partie** : elle supprime la sauvegarde avant de vérifier que la liste des niveaux n'est pas vide.
6. **Logs « Mort ignoree » en rafale** quand un piège ou une `DeathZone` touche le joueur pendant la grâce ou après la fin du niveau (un log par pas physique).
7. **Réglages de l'impulsion écrasés** : `CameraEffects.Play(ShakeSettings)` remplace la forme et la durée du `ShakeSource` réglées dans l'Inspector, et crée une courbe à chaque tremblement.
8. **Échap pendant une réassignation de touche** : il pourrait aussi fermer les paramètres dans la même frame (à vérifier à la main).
9. **Outil `PieParPie > Setup Cinemachine Camera`** : il ouvre MainMenu sans proposer d'enregistrer la scène ouverte. Ne le lancer qu'avec les scènes enregistrées.
10. Le tremblement continue pendant la pause (impulsions en temps réel).

Optimisations possibles :
- `PlayerScarf` recalcule le mélange des couleurs à chaque frame : ne le faire qu'au changement des attributs.
- `PlayerMechanism` fait deux `TryGetComponent` par collider touché à chaque pas physique : utiliser un dictionnaire collider → entité rempli au Bind.
- `CameraFollow.Apply` réécrit le composer à chaque frame : n'écrire qu'au changement.
- Gizmos : `SceneLinker` (`FindAnyObjectByType` à chaque dessin) et `PlayerStart` (nouveau `GUIStyle` à chaque dessin), à mettre en cache.
- Petites valeurs encore codées en dur, proches de vraies constantes : marges de 0,02 de la sonde du sol et du raycast des piques, 5 en perspective dans `CameraFollow`. À exposer si l'utilisateur le souhaite.

### Corrections du 03/12 (feu vert de l'utilisateur)
- 1 : sonde du sol au reset. 2 : commandes figées pendant la pause. 3 : texte « continuer … actuelle » (code et `MainMenu.unity`). 4 : `File.Replace`. 5 : `GM.NewGame()` vérifie le premier niveau (liste et Build Settings) avant d'effacer la sauvegarde. 6 : un refus par contact, joueur figé au Finish. 7 : `ShakeSettings` et `crashShake` supprimés, réglages sur le composant. 8 : `MenuManager`. 9 : outil supprimé. 10 : tremblement figé en pause et pendant le gel.
- Optimisations : écharpe recalculée seulement quand ses attributs changent (ou via `PlayerScarf.Refresh()`, appelé par l'`OnValidate` du GameManager) ; `PlayerMechanism` garde en mémoire l'entité et l'objet interactif de chaque collider au premier contact (au lieu de tout remplir au Bind, pour couvrir aussi le sol et les `IInteractable`) ; `CameraFollow` n'écrit le composer qu'au changement d'état ; gizmos du `SceneLinker` (GameManager cherché une seule fois hors Play Mode) et du `PlayerStart` (`GUIStyle` créé une fois).
- Nouvelles variables réglables (l'utilisateur dira plus tard lesquelles cacher) : `groundProbeInset` (0,02) et `groundProbeMinWidth` (0,01) du `PlayerController`, `supportLift` (0,02) de `SpikeStrip`, `perspectiveHalfHeight` (5) de `CameraFollow`.
- Champ `settingsMenu` retiré de `MainMenu` : le `MenuManager` trouve le menu des paramètres tout seul.
- Tests en batch (Game puis MainMenu, `save.json` intact) : pas de blocage à l'apparition ni à la réapparition ; pause avec D maintenu puis relâché, Espace et Shift appuyés : MoveX gardé à 1, aucun appui, aucun saut à la reprise ; Pause > Paramètres > Réassignation, Échap annule la réassignation sans fermer les paramètres, puis remonte d'un niveau à chaque appui ; Réassignation refusée depuis Pause ; tremblement figé en pause puis repris ; joueur figé au Finish, un seul refus écrit en 0,5 s de contact avec une DeathZone ; menu principal : Pause refusée, Paramètres puis Échap. 0 erreur.

Vérifié sans problème : ordre FixedUpdate / Update des événements, blocage annulé à la mort, `Coasting` remis à zéro, gel et flash en temps réel, enchaînement Finish → niveau suivant, Continuer sans position, doublons du GameManager, tri de la liste des niveaux (lecture du code), aucun caractère non ASCII ni coroutine dans le code.

## Retours de l'utilisateur après test à la main (05/12), À REPRENDRE EN PRIORITÉ sur l'autre PC
Le reste des corrections du 03/12 est validé par l'utilisateur. Deux points sont à revoir vraiment :
1. **Blocage des commandes après un atterrissage : « clairement horrible »** (`PlayerController.Stunned`, piloté par `PlayerAnimator.TickReception` avec `landStun` 0,25 s, `crashStun` 0,84 s, `receptionLockImage` 2). À repenser avec l'utilisateur avant de coder. Pistes à lui proposer : aucun blocage sur « tomber sur le sol » et seulement sur l'écrasement ; blocage bien plus court ; ou un ralentissement au lieu d'un blocage complet ; ou un appui de saut qui annule la réception.
2. **Prudence (sneak) au bord, mal faite** :
   - en arrivant au bord, l'animation repasse en idle (le joueur est arrêté : `v.x = 0` donc `IsMoving` faux, et l'animateur montre l'idle au lieu de la prudence) ;
   - parfois le blocage au bord ne marche pas et le joueur tombe.
   Hypothèses non vérifiées : la sonde décalée de `PlayerController.FixedTick` ne regarde que `v.x * fixedDeltaTime` en avant (environ 0,03) avec toute la largeur du collider, donc l'arrêt dépend d'un seul pas physique ; la prudence ne s'applique que si `IsGrounded` à cette frame physique ; un passage de la course ou de la marche à la prudence près du bord, ou une vitesse résiduelle, peut faire passer le bord. À reproduire d'abord (le bord droit de `Game` est un mur : utiliser un niveau avec un vrai rebord), puis proposer une correction (par exemple : garder l'animation de prudence immobile au bord, et limiter la position au bord plutôt que couper la vitesse).

## Reste à faire (par priorité)
1. Animations en bâtonnets : faire valider en jeu par l'utilisateur (poses, durées des images, garder ou non les scale/rotation). Faire tester aussi les durées de blocage, la DeathZone et la caméra Cinemachine (réglages du composer, tremblement d'écrasement). Vérifié en batch dans Game : limite dure respectée en courant (0,44 de la demi-largeur au plus), recentrage après immobilité, caméra figée et vitesse gardée pendant une chute dans une DeathZone.
2. Faire tester à la main par l'utilisateur, aucun de ces points n'ayant été vérifié :
   - les animations à l'œil ;
   - le ressenti de la caméra ;
   - la prudence au bord d'une plateforme ;
   - le menu pause et Échap (machine à états testée en batch seulement) ;
   - les paramètres (réassignation des touches, résolution) ;
   - les touches en AZERTY réel.
3. Brancher les effets de caméra sur des événements du jeu, seulement si l'utilisateur le demande (il n'existe que l'API `GM.Cam.Effects.Play(...)` et `Shake()`).
4. Créer de vrais objets interactifs implémentant `IInteractable`, seulement si l'utilisateur le demande.
5. Remplacer les placeholders (sprites, tiles) et vrai level design, à la main de l'utilisateur (10 niveaux prêts dans `Scenes/Levels`).
6. Plus tard, sur demande : cartes de récompense de fin de niveau, difficultés 0 à 9 de Notion.
