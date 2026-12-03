using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SurvivalHUD : MonoBehaviour
{
    [Header("Panels & Menus")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;

    [Header("Bars (Sliders)")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Slider hungerSlider;
    [SerializeField] private Slider thirstSlider;
    [SerializeField] private Slider staminaSlider;

    [Header("Texts (TextMeshPro)")]
    [SerializeField] private TextMeshProUGUI statusText;        
    [SerializeField] private TextMeshProUGUI weaponInfoText;    
    [SerializeField] private TextMeshProUGUI interactionText;   
    [SerializeField] private TextMeshProUGUI inventoryText;     

    private float _feedbackTimer;

    private void OnEnable()
    {
    }

    private void Start()
    {
        if (Survival.Instance != null)
        {
            Survival.Instance.Changed += UpdateHUD;
            Survival.Instance.Feedback += ShowFeedback;
            Survival.Instance.InventoryRequested += ToggleInventoryUI;
            Survival.Instance.PauseRequested += TogglePauseUI;
        }
        if (statusText) statusText.text = "";
    }

    private void OnDisable()
    {
        if (Survival.Instance != null)
        {
            Survival.Instance.Changed -= UpdateHUD;
            Survival.Instance.Feedback -= ShowFeedback;
            Survival.Instance.InventoryRequested -= ToggleInventoryUI;
            Survival.Instance.PauseRequested -= TogglePauseUI;
        }
    }

    private void Update()
    {
        if (Survival.Instance == null) return;

        if (_feedbackTimer > 0)
        {
            _feedbackTimer -= Time.deltaTime;
            if (_feedbackTimer <= 0 && statusText != null)
            {
                statusText.text = "";
            }
        }

        UpdateSliders();
        UpdateInteractionPrompt();
    }

    private void UpdateSliders()
    {
        var s = Survival.Instance;

        if (healthSlider) healthSlider.value = s.Health / 100f;
        if (hungerSlider) hungerSlider.value = s.Hunger / 100f;
        if (thirstSlider) thirstSlider.value = s.Thirst / 100f;

        if (staminaSlider) staminaSlider.value = s.Stamina / 100f;
    }

    private void UpdateHUD()
    {
        var s = Survival.Instance;
        if (s == null) return;

        if (gameOverPanel) gameOverPanel.SetActive(s.Dead);
        if (victoryPanel) victoryPanel.SetActive(s.Won);
        if (pausePanel) pausePanel.SetActive(s.Paused);
        if (inventoryPanel) inventoryPanel.SetActive(s.InventoryOpen);
        if (hudPanel) hudPanel.SetActive(!s.Dead && !s.Won && !s.Paused);

        if (weaponInfoText)
        {
            string equipName = s.NameOf(s.Equipped);
            if (s.Equipped == ItemKind.Pistol)
            {
                weaponInfoText.text = $"Arme : {equipName} ({s.Loaded}/{s.MagazineSize})";
            }
            else
            {
                weaponInfoText.text = $"Équipement : {equipName}";
            }
        }

        if (s.InventoryOpen && inventoryText != null)
        {
            string invContent = $"--- INVENTAIRE ({s.Occupied}/{s.Capacity}) ---\n";
            foreach (var stack in s.Items)
            {
                invContent += $"- {s.NameOf(stack.kind)} x{stack.count}\n";
            }
            inventoryText.text = invContent;
        }
    }

    private void UpdateInteractionPrompt()
    {
        var s = Survival.Instance;
        if (interactionText == null) return;

        if (s.Target != null)
        {
            string targetName = s.NameOf(s.Target.Kind);
            interactionText.text = $"Appuyer sur [E] pour ramasser : {targetName} (x{s.Target.Quantity})";
        }
        else
        {
            interactionText.text = "";
        }
    }

    private void ShowFeedback(string message, bool success)
    {
        if (statusText == null) return;

        statusText.text = message;
        statusText.color = success ? Color.white : new Color(1f, 0.4f, 0.4f);
        _feedbackTimer = 2.5f; 
    }

    public void OnClickResume()
    {
        if (Survival.Instance != null) Survival.Instance.SetPaused(false);
    }

    public void OnClickRestart()
    {
        if (Survival.Instance != null) Survival.Instance.Restart();
    }
}