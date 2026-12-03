using UnityEngine;

/// <summary>
/// Affiche le bon Canvas selon l'état du jeu et route Tab / Échap.
/// Les Canvas sont masqués via <see cref="Canvas.enabled"/> : leurs scripts restent actifs et abonnés.
/// </summary>
public class UIRouter : SurvivalUI
{
    [SerializeField] Canvas hudCanvas;
    [SerializeField] Canvas inventoryCanvas;
    [SerializeField] Canvas pauseCanvas;
    [SerializeField] Canvas endCanvas;

    protected override void Subscribe(Survival s)
    {
        s.InventoryRequested += OnInventoryRequested;
        s.PauseRequested += OnPauseRequested;
    }

    protected override void Unsubscribe(Survival s)
    {
        s.InventoryRequested -= OnInventoryRequested;
        s.PauseRequested -= OnPauseRequested;
    }

    protected override void Refresh()
    {
        bool ended = S.Dead || S.Won;
        Show(hudCanvas, !ended && !S.Paused);
        Show(inventoryCanvas, S.InventoryOpen && !ended && !S.Paused);
        Show(pauseCanvas, S.Paused && !ended);
        Show(endCanvas, ended);
    }

    static void Show(Canvas c, bool visible)
    {
        if (c != null && c.enabled != visible) c.enabled = visible;
    }

    void OnInventoryRequested()
    {
        if (S.Paused || S.Dead || S.Won) return;
        S.SetMenuOpen(!S.InventoryOpen);
    }

    void OnPauseRequested()
    {
        if (S.InventoryOpen) { S.SetMenuOpen(false); return; } // Échap ferme d'abord le sac
        S.SetPaused(!S.Paused);
    }

    // --- Boutons (câblés dans l'inspecteur)
    public void Resume() { UIStyle.ClearSelection(); S?.SetPaused(false); }
    public void Restart() { UIStyle.ClearSelection(); S?.Restart(); }
    public void CloseInventory() { UIStyle.ClearSelection(); S?.SetMenuOpen(false); }
}
