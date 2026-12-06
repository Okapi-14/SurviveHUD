# SURVIVE — projet de départ
Unity 6000.3.29f1. Ouvrir ce dossier via Unity Hub. Attendre la compilation : la scène Assets/Survive.unity est générée automatiquement au premier import. Si nécessaire : Survive > Generate starter scene (écrase la scène après confirmation). Ouvrir la scène puis Play. Projet Built-in, primitives, sans assets externes. Dans Player Settings > Active Input Handling, choisir Input Manager (Old) ou Both si nécessaire. Aucun Canvas, UIDocument, EventSystem ou OnGUI fourni.

## Commandes de test (hors UI)
ZQSD/WASD ou flèches, souris, Maj sprint, E ramasser, espace saut, clic gauche attaque, R recharge, 1 pistolet, 2 hache, H bandage, J eau, K ration, C fabriquer hache, F5 recommencer. Tab et Échap émettent des événements, sans écran ni pause tant que les étudiants ne les raccordent pas. Le sac contient six types distincts au maximum, quantités empilables. Le refuge est la tour au fond de la carte. La partie se termine à proximité de son point d'entrée ou à santé zéro.

## API (Survival.Instance)
Health, Hunger, Thirst, Stamina : 0–100, 100 = bon état. Bleeding, Dead, Won, Equipped, Loaded, MagazineSize, Count(ItemKind), Items (lecture uniquement), Capacity, Occupied, Target (Kind, Quantity), RefugeDistance, Refuge (position). Changed (chaque frame et mutations), Feedback(string,bool), Damaged(float), InventoryRequested, PauseRequested. Abonner dans OnEnable, désabonner dans OnDisable ; initialiser l'affichage immédiatement. Les messages Feedback sont des données de base, libres à reformuler.
Actions : Use(kind), Equip(kind), Drop(kind), Craft(), Pickup(), Reload(), Restart(), SetMenuOpen(bool) (inventaire, monde actif), SetPaused(bool) (pause réelle). Le curseur est géré par ces deux méthodes. Ne pas modifier Items directement. Le craft consomme 2 bois et 1 pierre, produit une hache. Le pistolet est initialement équipé. Les ennemis sont des capsules de prototype, poursuite simple sans navigation avancée.

## Limites
Projet généré par code, non compilé ni testé dans Unity ici. Tester avant distribution. Pas de multijoueur, sauvegarde, assets réalistes, sons ni animations avancées. Ne pas régénérer la scène après avoir ajouté l'UI. Les réglages de durée et le barème sont des propositions pédagogiques.
