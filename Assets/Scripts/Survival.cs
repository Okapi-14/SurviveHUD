using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum ItemKind
{
    Water,
    Food,
    Bandage,
    Wood,
    Stone,
    Ammo,
    Axe,
    Pistol
}

[Serializable]
public class Stack
{
    public ItemKind kind;
    public int count;

    public Stack(ItemKind k, int n)
    {
        kind = k;
        count = n;
    }
}

public class Survival : MonoBehaviour
{
    public static Survival Instance { get; private set; }

    [Header("Player Stats")]
    [field: SerializeField] public float Health { get; private set; } = 75f;
    [field: SerializeField] public float Hunger { get; private set; } = 65f;
    [field: SerializeField] public float Thirst { get; private set; } = 55f;
    [field: SerializeField] public float Stamina { get; private set; } = 100f;

    [field: Header("Player States")]
    [field: SerializeField] public bool Bleeding { get; private set; }
    public bool Dead => Health <= 0;
    [field: SerializeField] public bool Won { get; private set; }

    [Header("UI & Menus")]
    public bool MenuOpen { get; private set; }
    public bool Paused { get; private set; }
    public bool InventoryOpen { get; private set; }

    [Header("Inventory & Equipment")]
    public int Capacity => 6;
    public int Loaded { get; private set; } = 3;
    public int MagazineSize => 6;
    public ItemKind Equipped { get; private set; } = ItemKind.Pistol;
    public List<Stack> Items = new List<Stack>();
    public int Occupied => Items.Count;

    [Header("References")]
    public Loot Target { get; private set; }
    public Transform Refuge;
    public Transform View;
    public Transform Weapon;

    public float RefugeDistance => Refuge ? Vector3.Distance(transform.position, Refuge.position) : 0f;

    // Events
    public event Action Changed;
    public event Action<string, bool> Feedback;
    public event Action InventoryRequested;
    public event Action PauseRequested;
    public event Action<float> Damaged;

    // Private variables
    private CharacterController _characterController;
    private float _pitch;
    private float _verticalVelocity;
    private float _cooldown;
    private bool _exhausted;

    private void Awake()
    {
        Instance = this;
        _characterController = GetComponent<CharacterController>();

        // Starting items
        Items.Add(new Stack(ItemKind.Pistol, 1));
        Items.Add(new Stack(ItemKind.Bandage, 1));
        Items.Add(new Stack(ItemKind.Ammo, 6));

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1f;
    }

    public int Count(ItemKind k)
    {
        var s = Items.Find(x => x.kind == k);
        return s == null ? 0 : s.count;
    }

    public string NameOf(ItemKind k) => k switch
    {
        ItemKind.Water => "Eau",
        ItemKind.Food => "Ration",
        ItemKind.Bandage => "Bandage",
        ItemKind.Wood => "Bois",
        ItemKind.Stone => "Pierre",
        ItemKind.Ammo => "Munitions",
        ItemKind.Axe => "Hache",
        _ => "Pistolet"
    };

    private bool TriggerFeedback(string message, bool success)
    {
        Feedback?.Invoke(message, success);
        Changed?.Invoke();
        return success;
    }

    private bool AddItem(ItemKind k, int n)
    {
        var s = Items.Find(x => x.kind == k);
        if (s != null)
        {
            s.count += n;
            return true;
        }
        if (Occupied >= Capacity) return false;

        Items.Add(new Stack(k, n));
        return true;
    }

    private void RemoveItem(ItemKind k, int n)
    {
        var s = Items.Find(x => x.kind == k);
        if (s == null) return;

        s.count -= n;
        if (s.count <= 0) Items.Remove(s);
    }

    public void SetMenuOpen(bool open)
    {
        InventoryOpen = open;
        SyncMenuState();
    }

    public void SetPaused(bool open)
    {
        Paused = open;
        Time.timeScale = open ? 0f : 1f;
        SyncMenuState();
    }

    private void SyncMenuState()
    {
        MenuOpen = InventoryOpen || Paused;
        Cursor.lockState = (MenuOpen || Dead || Won) ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = MenuOpen || Dead || Won;
        Changed?.Invoke();
    }

    public bool Use(ItemKind k)
    {
        if (Dead || Won || Paused) return false;
        if (Count(k) == 0) return TriggerFeedback("Objet absent", false);

        switch (k)
        {
            case ItemKind.Water:
                if (Thirst >= 100f) return TriggerFeedback("Soif déjà satisfaite", false);
                Thirst = Mathf.Min(100f, Thirst + 40f);
                break;

            case ItemKind.Food:
                if (Hunger >= 100f) return TriggerFeedback("Faim déjà satisfaite", false);
                Hunger = Mathf.Min(100f, Hunger + 35f);
                break;

            case ItemKind.Bandage:
                if (Health >= 100f && !Bleeding) return TriggerFeedback("Aucun soin nécessaire", false);
                Health = Mathf.Min(100f, Health + 30f);
                Bleeding = false;
                break;

            default:
                return Equip(k);
        }

        RemoveItem(k, 1);
        return TriggerFeedback(NameOf(k) + " consommé", true);
    }

    public bool Equip(ItemKind k)
    {
        if (Dead || Won || Paused) return false;
        if (Count(k) == 0 || (k != ItemKind.Axe && k != ItemKind.Pistol))
            return TriggerFeedback("Objet non équipable", false);

        Equipped = k;
        return TriggerFeedback(NameOf(k) + " équipé", true);
    }

    public bool Craft()
    {
        if (Dead || Won || Paused) return false;
        if (Count(ItemKind.Wood) < 2 || Count(ItemKind.Stone) < 1)
            return TriggerFeedback("Il faut 2 bois et 1 pierre", false);

        if (!AddItem(ItemKind.Axe, 1))
            return TriggerFeedback("Sac plein", false);

        RemoveItem(ItemKind.Wood, 2);
        RemoveItem(ItemKind.Stone, 1);
        return TriggerFeedback("Hache fabriquée", true);
    }

    public bool Drop(ItemKind k)
    {
        if (Dead || Won || Paused || Count(k) == 0) return false;
        if (k == Equipped && Count(k) == 1) return TriggerFeedback("Objet équipé", false);

        RemoveItem(k, 1);
        Loot.Spawn(k, 1, transform.position + transform.forward * 1.5f + Vector3.up * 0.3f);
        return TriggerFeedback("Objet déposé", true);
    }

    public bool Pickup()
    {
        if (Dead || Won || MenuOpen) return false;
        if (!Target) return TriggerFeedback("Aucun objet à portée", false);
        if (!AddItem(Target.Kind, Target.Quantity)) return TriggerFeedback("Sac plein", false);

        string itemName = NameOf(Target.Kind);
        Destroy(Target.gameObject);
        Target = null;
        return TriggerFeedback(itemName + " ramassé", true);
    }

    public void Hurt(float damageAmount, bool bleed = false)
    {
        if (Dead || Won) return;

        Health = Mathf.Max(0f, Health - damageAmount);
        Bleeding |= bleed;
        Damaged?.Invoke(damageAmount);
        Changed?.Invoke();

        if (Dead) SyncMenuState();
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Reload()
    {
        if (Dead || Won || MenuOpen) return;
        if (Equipped != ItemKind.Pistol) return;

        int ammoNeeded = Mathf.Min(MagazineSize - Loaded, Count(ItemKind.Ammo));
        if (ammoNeeded <= 0)
        {
            TriggerFeedback("Recharge impossible : chargeur plein ou réserve vide", false);
            return;
        }

        RemoveItem(ItemKind.Ammo, ammoNeeded);
        Loaded += ammoNeeded;
        TriggerFeedback("Arme rechargée", true);
    }

    private void Attack()
    {
        if (_cooldown > 0f) return;
        _cooldown = 0.5f;

        if (Equipped == ItemKind.Pistol)
        {
            if (Loaded == 0)
            {
                TriggerFeedback("Chargeur vide", false);
                return;
            }
            Loaded--;
        }

        float attackRange = (Equipped == ItemKind.Pistol) ? 45f : 2.5f;
        if (Physics.Raycast(View.position, View.forward, out var hit, attackRange))
        {
            var threat = hit.collider.GetComponent<Threat>();
            if (threat)
            {
                threat.Hit(Equipped == ItemKind.Pistol ? 35f : 50f);
            }
        }

        TriggerFeedback("Attaque", true);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F5))
        {
            Restart();
            return;
        }

        if (Dead || Won) return;

        if (Input.GetKeyDown(KeyCode.Tab)) InventoryRequested?.Invoke();
        if (Input.GetKeyDown(KeyCode.Escape)) PauseRequested?.Invoke();
        if (Paused) return;

        float dt = Time.deltaTime;

        // Stats decay over time
        Hunger = Mathf.Max(0f, Hunger - dt * 0.22f);
        Thirst = Mathf.Max(0f, Thirst - dt * 0.35f);

        if (Hunger == 0f || Thirst == 0f || Bleeding)
        {
            Hurt(dt * (Bleeding ? 1.2f : 0.6f));
        }

        if (Dead) return;
        _cooldown -= dt;

        if (!MenuOpen)
        {
            // Camera rotation
            transform.Rotate(0f, Input.GetAxis("Mouse X") * 2f, 0f);
            _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 2f, -85f, 85f);
            View.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            // Movement inputs
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");

            if (Input.GetKey(KeyCode.Z)) vertical = 1f;
            if (Input.GetKey(KeyCode.Q)) horizontal = -1f;

            var moveDirection = Vector3.ClampMagnitude(transform.right * horizontal + transform.forward * vertical, 1f);

            if (Stamina <= 0f) _exhausted = true;
            if (Stamina >= 25f) _exhausted = false;

            bool isRunning = Input.GetKey(KeyCode.LeftShift) && !_exhausted && moveDirection.sqrMagnitude > 0.1f;
            Stamina = Mathf.Clamp(Stamina + dt * (isRunning ? -18f : 12f), 0f, 100f);

            if (_characterController.isGrounded)
            {
                _verticalVelocity = -2f;
                if (Input.GetKeyDown(KeyCode.Space)) _verticalVelocity = 5f;
            }

            _verticalVelocity -= 18f * dt;
            _characterController.Move((moveDirection * (isRunning ? 7f : 4f) + Vector3.up * _verticalVelocity) * dt);

            // Interaction & Actions
            Target = null;
            if (Physics.Raycast(View.position, View.forward, out var hit, 3f))
            {
                Target = hit.collider.GetComponent<Loot>();
            }

            if (Input.GetKeyDown(KeyCode.E)) Pickup();
            if (Input.GetMouseButtonDown(0)) Attack();
            if (Input.GetKeyDown(KeyCode.R)) Reload();
            if (Input.GetKeyDown(KeyCode.Alpha1)) Equip(ItemKind.Pistol);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Equip(ItemKind.Axe);
            if (Input.GetKeyDown(KeyCode.H)) Use(ItemKind.Bandage);
            if (Input.GetKeyDown(KeyCode.J)) Use(ItemKind.Water);
            if (Input.GetKeyDown(KeyCode.K)) Use(ItemKind.Food);
            if (Input.GetKeyDown(KeyCode.C)) Craft();
        }
        else
        {
            Target = null;
        }

        // Weapon visual scale update
        if (Weapon)
        {
            Weapon.localScale = (Equipped == ItemKind.Pistol)
                ? new Vector3(0.13f, 0.15f, 0.35f)
                : new Vector3(0.09f, 0.45f, 0.12f);
        }

        // Win condition
        if (RefugeDistance < 3f && Refuge)
        {
            Won = true;
            SyncMenuState();
        }

        Changed?.Invoke();
    }
}