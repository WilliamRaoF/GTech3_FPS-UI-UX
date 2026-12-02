using UnityEngine;
using System;
using System.Collections.Generic;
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
    public float Health { get; private set; } = 75;
    public float Hunger { get; private set; } = 65;
    public float Thirst { get; private set; } = 55;
    public float Stamina { get; private set; } = 100;
    public bool Bleeding { get; private set; }
    public bool Dead => Health <= 0;
    public bool Won { get; private set; }
    public bool MenuOpen { get; private set; }
    public bool Paused { get; private set; }
    public bool InventoryOpen { get; private set; }
    public int Capacity => 6;
    public int Loaded { get; private set; } = 3;
    public int MagazineSize => 6;
    public ItemKind Equipped { get; private set; } = ItemKind.Pistol;
    public List<Stack> Items = new List<Stack>();
    public int Occupied => Items.Count;
    public Loot Target { get; private set; }
    public Transform Refuge;
    public Transform View;
    public Transform Weapon;
    public float RefugeDistance => Refuge ? Vector3.Distance(transform.position, Refuge.position) : 0;
    public event Action Changed;
    public event Action<string, bool> Feedback;
    public event Action InventoryRequested;
    public event Action PauseRequested;
    public event Action<float> Damaged;
    CharacterController cc;
    float pitch, vertical, cooldown;
    bool exhausted;

    void Awake()
    {
        Instance = this;
        cc = GetComponent<CharacterController>();
        Items.Add(new Stack(ItemKind.Pistol, 1));
        Items.Add(new Stack(ItemKind.Bandage, 1));
        Items.Add(new Stack(ItemKind.Ammo, 6));
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1;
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

    bool Result(string s, bool ok)
    {
        Feedback?.Invoke(s, ok);
        Changed?.Invoke();
        return ok;
    }

    bool Add(ItemKind k, int n)
    {
        var s = Items.Find(x => x.kind == k);
        if (s != null)
        {
            s.count += n;
            return true;
        }
        if (Occupied >= Capacity)
            return false;
        Items.Add(new Stack(k, n));
        return true;
    }

    void Remove(ItemKind k, int n)
    {
        var s = Items.Find(x => x.kind == k);
        if (s == null)
            return;
        s.count -= n;
        if (s.count <= 0)
            Items.Remove(s);
    }

    public void SetMenuOpen(bool open)
    {
        InventoryOpen = open;
        SyncMenu();
    }

    public void SetPaused(bool open)
    {
        Paused = open;
        Time.timeScale = open ? 0 : 1;
        SyncMenu();
    }

    void SyncMenu()
    {
        MenuOpen = InventoryOpen || Paused;
        Cursor.lockState = MenuOpen || Dead || Won ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = MenuOpen || Dead || Won;
        Changed?.Invoke();
    }

    public bool Use(ItemKind k)
    {
        if (Dead || Won || Paused)
            return false;
        if (Count(k) == 0)
            return Result("Objet absent", false);
        switch (k)
        {
            case ItemKind.Water:
                if (Thirst >= 100)
                    return Result("Soif déjà satisfaite", false);
                Thirst = Mathf.Min(100, Thirst + 40);
                break;
            case ItemKind.Food:
                if (Hunger >= 100)
                    return Result("Faim déjà satisfaite", false);
                Hunger = Mathf.Min(100, Hunger + 35);
                break;
            case ItemKind.Bandage:
                if (Health >= 100 && !Bleeding)
                    return Result("Aucun soin nécessaire", false);
                Health = Mathf.Min(100, Health + 30);
                Bleeding = false;
                break;
            default:
                return Equip(k);
        }
        Remove(k, 1);
        return Result(NameOf(k) + " consommé", true);
    }

    public bool Equip(ItemKind k)
    {
        if (Dead || Won || Paused)
            return false;
        if (Count(k) == 0 || (k != ItemKind.Axe && k != ItemKind.Pistol))
            return Result("Objet non équipable", false);
        Equipped = k;
        return Result(NameOf(k) + " équipé", true);
    }

    public bool Craft()
    {
        if (Dead || Won || Paused)
            return false;
        if (Count(ItemKind.Wood) < 2 || Count(ItemKind.Stone) < 1)
            return Result("Il faut 2 bois et 1 pierre", false);
        if (!Add(ItemKind.Axe, 1))
            return Result("Sac plein", false);
        Remove(ItemKind.Wood, 2);
        Remove(ItemKind.Stone, 1);
        return Result("Hache fabriquée", true);
    }

    public bool Drop(ItemKind k)
    {
        if (Dead || Won || Paused || Count(k) == 0)
            return false;
        if (k == Equipped && Count(k) == 1)
            return Result("Objet équipé", false);
        Remove(k, 1);
        Loot.Spawn(k, 1, transform.position + transform.forward * 1.5f + Vector3.up * .3f);
        return Result("Objet déposé", true);
    }

    public bool Pickup()
    {
        if (Dead || Won || MenuOpen)
            return false;
        if (!Target)
            return Result("Aucun objet à portée", false);
        if (!Add(Target.Kind, Target.Quantity))
            return Result("Sac plein", false);
        string n = NameOf(Target.Kind);
        Destroy(Target.gameObject);
        Target = null;
        return Result(n + " ramassé", true);
    }

    public void Hurt(float n, bool bleed = false)
    {
        if (Dead || Won)
            return;
        Health = Mathf.Max(0, Health - n);
        Bleeding |= bleed;
        Damaged?.Invoke(n);
        Changed?.Invoke();
        if (Dead)
            SyncMenu();
    }

    public void Restart()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Reload()
    {
        if (Dead || Won || MenuOpen)
            return;
        if (Equipped != ItemKind.Pistol)
            return;
        int n = Mathf.Min(MagazineSize - Loaded, Count(ItemKind.Ammo));
        if (n <= 0)
        {
            Result("Recharge impossible : chargeur plein ou réserve vide", false);
            return;
        }
        Remove(ItemKind.Ammo, n);
        Loaded += n;
        Result("Arme rechargée", true);
    }

    void Attack()
    {
        if (cooldown > 0)
            return;
        cooldown = .5f;
        if (Equipped == ItemKind.Pistol)
        {
            if (Loaded == 0)
            {
                Result("Chargeur vide", false);
                return;
            }
            Loaded--;
        }
        if (Physics.Raycast(View.position, View.forward, out var hit,
                            Equipped == ItemKind.Pistol ? 45 : 2.5f))
        {
            var e = hit.collider.GetComponent<Threat>();
            if (e)
                e.Hit(Equipped == ItemKind.Pistol ? 35 : 50);
        }
        Result("Attaque", true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F5))
        {
            Restart();
            return;
        }
        if (Dead || Won)
            return;
        if (Input.GetKeyDown(KeyCode.Tab))
            InventoryRequested?.Invoke();
        if (Input.GetKeyDown(KeyCode.Escape))
            PauseRequested?.Invoke();
        if (Paused)
            return;
        float dt = Time.deltaTime;
        Hunger = Mathf.Max(0, Hunger - dt * .22f);
        Thirst = Mathf.Max(0, Thirst - dt * .35f);
        if (Hunger == 0 || Thirst == 0 || Bleeding)
            Hurt(dt * (Bleeding ? 1.2f : 0.6f));
        if (Dead)
            return;
        cooldown -= dt;
        if (!MenuOpen)
        {
            transform.Rotate(0, Input.GetAxis("Mouse X") * 2, 0);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2, -85, 85);
            View.localRotation = Quaternion.Euler(pitch, 0, 0);
            float x = Input.GetAxisRaw("Horizontal"), z = Input.GetAxisRaw("Vertical");
            if (Input.GetKey(KeyCode.Z))
                z = 1;
            if (Input.GetKey(KeyCode.Q))
                x = -1;
            var dir = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1);
            if (Stamina <= 0)
                exhausted = true;
            if (Stamina >= 25)
                exhausted = false;
            bool run = Input.GetKey(KeyCode.LeftShift) && !exhausted && dir.sqrMagnitude > .1f;
            Stamina = Mathf.Clamp(Stamina + dt * (run ? -18 : 12), 0, 100);
            if (cc.isGrounded)
            {
                vertical = -2;
                if (Input.GetKeyDown(KeyCode.Space))
                    vertical = 5;
            }
            vertical -= 18 * dt;
            cc.Move((dir * (run ? 7 : 4) + Vector3.up * vertical) * dt);
            Target = null;
            if (Physics.Raycast(View.position, View.forward, out var hit, 3))
                Target = hit.collider.GetComponent<Loot>();
            if (Input.GetKeyDown(KeyCode.E))
                Pickup();
            if (Input.GetMouseButtonDown(0))
                Attack();
            if (Input.GetKeyDown(KeyCode.R))
                Reload();
            if (Input.GetKeyDown(KeyCode.Alpha1))
                Equip(ItemKind.Pistol);
            if (Input.GetKeyDown(KeyCode.Alpha2))
                Equip(ItemKind.Axe);
            if (Input.GetKeyDown(KeyCode.H))
                Use(ItemKind.Bandage);
            if (Input.GetKeyDown(KeyCode.J))
                Use(ItemKind.Water);
            if (Input.GetKeyDown(KeyCode.K))
                Use(ItemKind.Food);
            if (Input.GetKeyDown(KeyCode.C))
                Craft();
        }
        else
            Target = null;
        if (Weapon)
        {
            Weapon.localScale = Equipped == ItemKind.Pistol ? new Vector3(.13f, .15f, .35f)
                                                            : new Vector3(.09f, .45f, .12f);
        }
        if (RefugeDistance < 3 && Refuge)
        {
            Won = true;
            SyncMenu();
        }
        Changed?.Invoke();
    }
}
