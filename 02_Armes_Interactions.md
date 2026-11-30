# 2 · Interactions

**Ce que tu vas faire.** Construis une mission: émettre des impulsions, alimenter trois balises puis ouvrir la porte. La Console de Unity rend chacune de ces décisions visible. Pour une démonstration collective, utilise le test « un impact, un tir manqué, une demande refusée » après le branchement de l’émetteur.

## Obtenir la scène de départ

**Test avant la démo.** Clique dans la Game View, marche avec les flèches et tourne avec la souris. Quand tu regardes vers le haut, avancer doit te laisser sur le sol. En appuyant sur E, tu dois lire « Use : Performed » dans **Window → General → Console** (si ta touche est déjà remappée, fais F2 puis E). Arrête Play après le test.

**Commandes de la station.** Flèches pour marcher, souris pour tourner ; clic gauche pour tirer, R pour recharger et E pour interagir dès que l’émetteur et la mission sont installés. F2 change la liaison d’interaction. Sur manette : stick gauche pour marcher, stick droit pour viser, gâchette droite pour tirer, bouton ouest pour recharger et bouton sud pour interagir.

## Démo guidée · Un tir accepté peut manquer sa cible

Un tir accepté consomme une charge. Un impact touche un objet. Une progression exige que cet objet soit une balise encore éteinte. Essaie de garder ces trois décisions séparées : au cours suivant, elles produiront des retours différents.

```mermaid
stateDiagram-v2
    state "Prêt" as Pret
    state "Délai entre tirs" as Delai
    state "Recharge" as Recharge
    [*] --> Pret
    Pret --> Delai : tir accepté
    Delai --> Pret : délai écoulé
    Pret --> Recharge : place libre et réserve disponible
    Recharge --> Pret : transférer les charges
```

### Construire les cibles

Hors Play, ajoute des **cubes** à la scène. Les positions et échelles sont en coordonnées monde. Laisse leurs Box Colliders actifs, **Is Trigger** décoché, couche **Default**. La porte représente ici le passage de sortie.

| Objet | Position | Échelle |
|---|---|---|
| BaliseA | (−2, 1.4, 4) | (0.8, 0.8, 0.8) |
| BaliseB | (0, 1.4, 6) | (0.8, 0.8, 0.8) |
| BaliseC | (2, 1.4, 6) | (0.8, 0.8, 0.8) |
| ConsoleSortie | (−2, 1, 8) | (1, 2, 0.7) |
| Borne | (−4, 1, 2) | (1, 2, 1) |
| Porte | (0, 1.5, 10) | (2, 3, 0.4) |

Sélectionne **Player → Layer → Ignore Raycast** et applique aux enfants. Le masque du script ignore cette couche ; il garde le décor opaque. Si le personnage traverse un cube, vérifie ses colliders et les règles de collision dans les réglages Physics.

### Séparer configuration et état

Crée **EmitterConfig.cs**. Après compilation, utilise **Assets → Create → Station → Emitter Config**. Nomme l’asset **EmetteurStandard**. Cet asset contient les réglages partageables. Les charges restantes seront stockées sur le joueur pour que deux émetteurs puissent évoluer indépendamment.

```csharp
using UnityEngine;

[CreateAssetMenu(menuName = "Station/Emitter Config")]
public class EmitterConfig : ScriptableObject
{
    [Min(1)] public int capacity = 2;
    [Min(0)] public int startingReserve = 3;
    [Min(0.01f)] public float shotDelay = 0.25f, reloadTime = 1f;
}
```

Crée **StationTarget.cs**. Ajoute-le aux trois balises, à ConsoleSortie et à Borne. Choisis leur **Kind** respectif dans l’Inspector : **Beacon**, **Console** ou **Supply**. Laisse Porte sans script.

```csharp
using UnityEngine;

public class StationTarget : MonoBehaviour
{
    public enum TargetKind { Beacon, Console, Supply }
    public TargetKind kind;
    public bool Used { get; private set; }
    Vector3 originalScale;
    void Awake() { originalScale = transform.localScale; }
    public void Mark(bool used)
    {
        Used = used;
        transform.localScale = originalScale * (used ? 0.7f : 1f);
    }
}
```

Crée **StationMission.cs** et ajoute-le à Player. Ce script gère l’émetteur, la progression et la sélection de la cible. Sa méthode `Signal` est le point d’écoute du futur HUD.

```csharp
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class StationMission : MonoBehaviour
{
    [SerializeField] EmitterConfig config;
    [SerializeField] Transform aim;
    [SerializeField] GameObject door;
    [SerializeField] StationTarget[] targets;
    public enum WeaponState { Ready, Delay, Reloading }
    public WeaponState State { get; private set; }
    public int Ammo { get; private set; }
    public int Reserve { get; private set; }
    public int Lit { get; private set; }
    public int Capacity => config.capacity;
    public bool Open => !door.activeSelf;
    public event Action<string> Changed;
    public event Action<StationTarget> BeaconLit;
    public StationTarget Focus { get; private set; }
    StationControls controls;
    float remaining;

    void Awake() { controls = GetComponent<StationControls>(); }
    void Start() { ResetMission(); }

    void Update()
    {
        if (!controls.CanPlay) return;
        if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame)
        {
            ResetMission();
            return;
        }
        TickWeapon();
        Focus = FindTarget(2.5f);
        if (controls.Reload.WasPressedThisFrame()) TryReload();
        if (controls.Fire.WasPressedThisFrame()) TryFire();
        if (controls.Use.WasPressedThisFrame()) Interact(FindTarget(2.5f));
    }

    StationTarget FindTarget(float range)
    {
        if (Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, range,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return hit.collider.GetComponentInParent<StationTarget>();
        return null;
    }

    void TickWeapon()
    {
        if (State == WeaponState.Ready) return;
        remaining -= Time.deltaTime;
        if (remaining > 0f) return;
        bool reloaded = State == WeaponState.Reloading;
        State = WeaponState.Ready;
        if (!reloaded) return;
        int transfer = Mathf.Min(Capacity - Ammo, Reserve);
        Ammo += transfer;
        Reserve -= transfer;
        Signal("Recharge terminée");
    }

    void TryReload()
    {
        if (State != WeaponState.Ready || Ammo == Capacity || Reserve == 0) return;
        State = WeaponState.Reloading;
        remaining = config.reloadTime;
        Signal("Recharge en cours");
    }

    void TryFire()
    {
        if (State != WeaponState.Ready) return;
        if (Ammo == 0) { Signal("Vide"); return; }
        Ammo--;
        State = WeaponState.Delay;
        remaining = config.shotDelay;
        Signal("Impulsion");
        var target = FindTarget(30f);
        if (target == null || target.kind != StationTarget.TargetKind.Beacon || target.Used)
            return;
        target.Mark(true);
        Lit++;
        Signal("Balise alimentée");
        BeaconLit?.Invoke(target);
    }

    void Interact(StationTarget target)
    {
        if (target == null || target.Used) return;
        if (target.kind == StationTarget.TargetKind.Supply)
        {
            target.Mark(true);
            Reserve++;
            Signal("Charge récupérée");
        }
        if (target.kind != StationTarget.TargetKind.Console) return;
        if (Lit < 3) { Signal("Alimenter les trois balises"); return; }
        target.Mark(true);
        door.SetActive(false);
        Signal("Sortie ouverte");
    }

    void ResetMission()
    {
        foreach (var target in targets) target.Mark(false);
        door.SetActive(true);
        State = WeaponState.Ready;
        Ammo = Capacity;
        Reserve = config.startingReserve;
        Lit = 0;
        Focus = null;
        Signal("Station réinitialisée");
    }

    void Signal(string message)
    {
        Debug.Log($"{message} | charges {Ammo}/{Capacity}, réserve {Reserve}, balises {Lit}/3");
        Changed?.Invoke(message);
    }
}
```

**Branche l’Inspector.** Sur Station Mission, glisse **EmetteurStandard** dans Config, **Main Camera** dans Aim et **Porte** dans Door. Mets la taille de **Targets** à **5** et glisse les trois balises, ConsoleSortie et Borne dans cinq cases distinctes.

**Essaie le tir.** En Play, clique dans Game puis presse F5 pour repartir à 2/2. Ensuite, vise le centre de BaliseB puis clique. Elle rétrécit et la Console affiche 1/3. Vise le vide, attends que le délai entre tirs soit écoulé, puis clique. Il reste zéro charge et toujours 1/3. Un troisième clic affiche « Vide ». Presse R : après la recharge, tu dois lire 2/2 et une réserve de 1. La touche F5 remet la mission à zéro.

## Démo guidée · Une console derrière un mur

Approche-toi de ConsoleSortie à moins de 2,5 unités, vise-la et presse ta touche Interagir (E à l’origine) ou le bouton sud de la manette. Avant la troisième balise, tu lis « Alimenter les trois balises ». Recule et presse à nouveau : hors de portée, la console ne répond plus.

Pour essayer l’occultation, quitte Play. Place un cube **Cloison** en (−2, 1, 7) d’échelle (2, 2, 0.2). Relance et approche-toi par le côté Z inférieur. Le rayon rencontre d’abord la cloison. Il ne trouve aucun StationTarget sur ce cube, donc la console reste inaccessible même si elle est à portée. Contourne la cloison : l’interaction redevient possible.

## Expériences à mener seul

1. **Essaie une recharge partielle.** Tire une fois, attends la fin du délai et recharge. **Attendu :** 2/2 et réserve 2. Essaie ensuite de recharger à plein, puis de tirer pendant une recharge. Explique chaque résultat avec le diagramme d’états.
2. **Teste la borne.** Vise Borne à proximité et interagis deux fois. **Attendu :** la réserve augmente d’une unité au total. Repère la condition qui protège des activations multiples. **Défi :** donne deux charges à la première utilisation sans changer la console.
3. **Termine la mission.** Alimente trois balises différentes, recharge en chemin et active ConsoleSortie. Passe à travers l’emplacement de Porte. Presse F5. **Attendu :** les cinq cibles retrouvent leur taille initiale, la porte est revenue et l’objectif indique 0/3.

**Si tu bloques.** Si tout tir manque, vérifie **Aim = Main Camera**, la couche des cibles et leurs colliders. Si F5 produit une erreur, déplie Targets et cherche une case vide. Une console qui se comporte comme une balise a probablement conservé **Kind = Beacon**. Enregistre ta scène.

## Vérifie ta compréhension

**Tu as 1/2 dans le chargeur et 3 en réserve.** Prédis les valeurs si tu appuies sur R puis sur Tir pendant la recharge. Vérifie en Play, puis indique la condition du code qui explique le résultat.

<details>
<summary>Vérifier mon raisonnement</summary>

La recharge transfère une charge : tu termines à 2/2 avec 2 en réserve. Le tir ne consomme rien parce que TryFire quitte la méthode lorsque State diffère de Ready. Si le transfert ne démarre pas, assure-toi que le délai du tir précédent est terminé avant d’appuyer sur R.

</details>

## Diagnostiquer ton résultat

| Symptôme observé | Où regarder | Essai décisif |
|---|---|---|
| Le premier clic consomme une charge sans allumer la balise | Aim et orientation de Main Camera | F5, place BaliseB au centre de la Game View, puis tire. |
| Toute la mission est bloquée dès Play | Player → Station Mission | Config, Aim, Door et les cinq éléments de Targets doivent être renseignés. |
| La console rétrécit quand on tire dessus | ConsoleSortie → Station Target | Règle Kind sur Console, relance et presse Interagir à portée. |

