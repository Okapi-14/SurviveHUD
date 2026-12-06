# 🪓 SURVIVE : interface d'un FPS de survie

**Projet UI/UX réalisé sous Unity 6 (C#, uGUI + TextMeshPro), décembre 2026.**
Point de départ : un FPS de survie fourni **sans aucune interface**. Mon travail : rendre le jeu lisible et jouable, sans toucher à ses règles.

> Le projet de départ (monde, ennemis, système de survie) a été fourni par l'école : voir [PROJET_DE_DEPART.md](PROJET_DE_DEPART.md) et le sujet [TP_ETUDIANTS.md](TP_ETUDIANTS.md). Toute l'interface, dans `Assets/Scripts/UI` et `Assets/Editor/BuildUI.cs`, est mon travail.

## Ce que j'ai conçu

- **HUD** : jauges en haut à gauche (santé, endurance toujours visible, satiété, hydratation) et alerte de saignement.
- **Arme et munitions** en bas à droite, au-dessus d'une **barre d'objets** (molette pour changer, F pour utiliser).
- **Boussole vers le refuge** en haut à droite, viseur au centre laissé dégagé.
- **Invite d'interaction** sur l'objet visé et **messages de retour** (sac plein, chargeur vide, recette impossible).
- **Sac** (Tab) : identifier, utiliser, équiper, déposer, fabriquer la hache.
- **Pause** (Échap), **écrans de mort et de victoire**, recommencer.
- **Retour de dégâts** : flash à l'écran.

## Choix de design

- Les infos sont triées en trois niveaux : **permanentes** (santé, endurance, munitions), **contextuelles** (saignement, invite d'interaction, messages) et **à la demande** (sac, détails des objets).
- Le centre de l'écran reste libre pour viser ; tout le HUD est sur les bords, inspiré de Monster Hunter.
- L'objet sélectionné et l'arme équipée sont affichés séparément pour ne pas les confondre.

## Architecture

Un script par écran, coordonnés par un routeur :

```
UIRouter ─┬─ VitalsPanel (VitalBar ×4)
          ├─ WeaponPanel
          ├─ ItemBar (ItemBarSlot)
          ├─ RefugeCompass
          ├─ InteractionPrompt
          ├─ InventoryMenu (InventorySlot)
          ├─ FeedbackToasts (Toast)
          ├─ DamageFlash
          └─ EndScreen
```

Toutes les vues lisent les vraies données de `Survival.Instance` via ses événements : aucun chiffre fictif.
Le menu **Survive > Build UI** génère les cinq Canvas de la scène (HUD, Sac, Pause, Fin, Messages).

## Lancer le projet

1. Ouvrir le dossier avec Unity Hub (Unity 6000.3.29f1).
2. Ouvrir `Assets/Survive.unity`, puis Play.

**Contrôles** : ZQSD, souris, Maj sprint, E ramasser, clic gauche attaquer, R recharger, Tab sac, Échap pause.
