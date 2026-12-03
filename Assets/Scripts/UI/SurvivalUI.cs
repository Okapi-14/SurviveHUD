using UnityEngine;

/// <summary>
/// Base des composants d'interface : s'abonne à <see cref="Survival"/> dans OnEnable,
/// se désabonne dans OnDisable et affiche immédiatement l'état courant.
/// </summary>
public abstract class SurvivalUI : MonoBehaviour
{
    protected Survival S { get; private set; }

    protected virtual void OnEnable() => Bind();

    // Si l'UI s'active avant Survival.Awake, on retente au Start.
    protected virtual void Start() => Bind();

    protected virtual void OnDisable()
    {
        if (S == null) return;
        S.Changed -= Refresh;
        Unsubscribe(S);
        S = null;
    }

    void Bind()
    {
        if (S != null || Survival.Instance == null) return;
        S = Survival.Instance;
        S.Changed += Refresh;
        Subscribe(S);
        Refresh();
    }

    protected virtual void Subscribe(Survival s) { }
    protected virtual void Unsubscribe(Survival s) { }
    protected abstract void Refresh();
}
