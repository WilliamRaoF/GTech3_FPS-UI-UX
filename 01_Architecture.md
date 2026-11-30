# 1 · Construire ton contrôleur FPS

**Ce que tu vas faire.** Construis un contrôleur FPS à partir d’un projet 3D vide dans Unity **6000.3.27f1**. À la fin, tu pourras avancer au clavier ou à la manette, regarder en hauteur sans décoller et changer la touche d’interaction. Tu as besoin de Unity et d’un éditeur de code. La manette est facultative.

**Premier repère.** Dans la barre d’outils, le triangle **Play** démarre la simulation. La fenêtre **Game** reçoit tes commandes ; **Hierarchy** contient les objets de la scène ; **Inspector** montre les composants de l’objet sélectionné. Les réglages effectués pendant Play sont généralement perdus quand tu arrêtes la simulation. Pour corriger le projet, arrête Play, fais le changement, puis relance.

**Parcours.** Construis la scène, réalise « Marcher et regarder », puis « Voir une entrée se former ». Pour une démonstration collective courte, suis la première démo jusqu’au test contre le mur. Le test et les scripts sont entièrement décrits ici.

## Du geste au mouvement

```mermaid
flowchart TD
    K["Clavier et souris"] --> A["Actions de jeu"]
    G["Manette"] --> A
    A -->|Move| M["Moteur du joueur"]
    M --> C["CharacterController et collisions"]
    A -->|Look| R["Regard"]
    R --> Y["Corps : tourner horizontalement"]
    R --> P["Pivot : regarder en hauteur"]
```

Le moteur reçoit une intention, par exemple « avancer à mi-vitesse ». Le périphérique et la touche qui ont produit cette intention appartiennent à la couche d’entrée. Le corps donne la direction de marche. Son enfant, le pivot de caméra, peut s’incliner indépendamment.

## Construis ta scène de départ

1. Dans Unity Hub, crée un projet **Universal 3D** ou **3D (Built-In)**. Dans **Window → Package Management → Package Manager**, sélectionne **Unity Registry**, cherche **Input System** et installe-le s’il manque. La version associée à cette révision est 1.20.1. Accepte le redémarrage demandé. Dans **Edit → Project Settings → Player → Other Settings → Active Input Handling**, choisis **Input System Package (New)**. Dans les réglages Input System, garde le traitement des événements en **Dynamic Update**.
2. Enregistre la scène sous **Assets/Station.unity**. Dans la fenêtre Project, crée **Assets/Scripts**. Pour chaque bloc C# de ces fiches, crée un script de **même nom que la classe**, remplace tout son contenu, sauvegarde et attends la fin de la compilation. Les nombres du code utilisent un point décimal.
3. Depuis **GameObject → 3D Object → Cube**, crée les objets du tableau. Renseigne leur Transform dans l’Inspector. Les cubes ont déjà un Box Collider. Conserve la lumière de la scène.
   
   | Objet | Position (X, Y, Z) | Scale (X, Y, Z) |
   |---|---|---|
   | Sol | (0, −0.5, 4) | (12, 1, 18) |
   | MurTest | (3, 1, 2) | (1, 2, 4) |
4. Crée un GameObject vide **Player** en (0, 0.05, −3). Ajoute **Character Controller**, hauteur 2, rayon 0.35, centre (0, 1, 0). Sous Player, crée un objet vide **ViewPivot** en position *locale* (0, 1.65, 0). Glisse la **Main Camera** existante sous ViewPivot et réinitialise son Transform local avec **Reset**. Garde une seule caméra et un seul Audio Listener.
5. Les scripts ci-dessous créent les actions en C#. Tu peux donc reproduire leurs noms et leurs liaisons sans asset de commandes à télécharger. **Play** désigne le bouton de lecture de l’éditeur. Pour conserver un changement dans la scène, quitte Play avant de l’effectuer.

## Démo guidée · Marcher et regarder

Crée **StationControls.cs**. La map rassemble les actions qu’on pourra suspendre d’un seul geste au cours 4. Les deux actions de regard sont séparées car la souris fournit une distance par image, tandis que le stick exprime une vitesse souhaitée.

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-200)]
public class StationControls : MonoBehaviour
{
    public InputActionMap Game { get; private set; }
    public InputAction Move, MouseLook, StickLook, Fire, Reload, Use, Scan;
    public bool Capturing { get; private set; }
    public bool Paused { get; private set; }
    public bool CanPlay => !Paused && !Capturing && Time.frameCount > resumeFrame;
    int resumeFrame = -1;
    InputActionRebindingExtensions.RebindingOperation capture;
    const string Key = "station.use.binding";

    void Awake()
    {
        Game = new InputActionMap("Gameplay");
        Move = Game.AddAction("Move", InputActionType.Value);
        Move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        Move.AddBinding("<Gamepad>/leftStick");
        MouseLook = Game.AddAction("MouseLook", InputActionType.Value, "<Mouse>/delta");
        StickLook = Game.AddAction("StickLook", InputActionType.Value, "<Gamepad>/rightStick");
        Fire = Button("Fire", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
        Reload = Button("Reload", "<Keyboard>/r", "<Gamepad>/buttonWest");
        Use = Button("Use", "<Keyboard>/e", "<Gamepad>/buttonSouth");
        Scan = Game.AddAction("Scan", InputActionType.Button,
                              "<Keyboard>/space", interactions: "hold(duration=0.5)");
        if (PlayerPrefs.HasKey(Key))
            Game.LoadBindingOverridesFromJson(PlayerPrefs.GetString(Key));
    }

    InputAction Button(string name, string keyboardOrMouse, string pad)
    {
        var action = Game.AddAction(name, InputActionType.Button, keyboardOrMouse);
        action.AddBinding(pad);
        return action;
    }

    void OnEnable() { if (!Paused) Game.Enable(); }
    void OnDisable() { capture?.Cancel(); Game.Disable(); }

    void Update()
    {
        if (CanPlay && Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
        {
            Capturing = true;
            Game.Disable();
            capture = Use.PerformInteractiveRebinding(0)
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnCancel(_ => FinishCapture(false))
                .OnComplete(_ => FinishCapture(true));
            capture.Start();
            Debug.Log("Appuie sur une touche pour Interagir. Échap annule.");
        }
    }

    void FinishCapture(bool save)
    {
        if (save)
        {
            PlayerPrefs.SetString(Key, Game.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
        capture.Dispose();
        capture = null;
        Capturing = false;
        resumeFrame = Time.frameCount;
        if (isActiveAndEnabled && !Paused) Game.Enable();
        Debug.Log("Interagir : " + Use.GetBindingDisplayString(0));
    }

    public void SetPaused(bool value)
    {
        Paused = value;
        if (value) Game.Disable();
        else { Game.Enable(); resumeFrame = Time.frameCount; }
    }
}
```

Crée **StationMotor.cs** et ajoute les deux scripts à **Player**. Dans le champ **Pivot** du moteur, glisse **ViewPivot** depuis la hiérarchie. Les autres composants se trouvent automatiquement sur Player.

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController), typeof(StationControls))]
public class StationMotor : MonoBehaviour
{
    [SerializeField] Transform pivot;
    [SerializeField] float speed = 4f, mouseSensitivity = 0.12f, stickSpeed = 90f;
    CharacterController body;
    StationControls controls;
    float pitch, vertical;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        controls = GetComponent<StationControls>();
    }

    void Start() { Cursor.lockState = CursorLockMode.Locked; }
    void Update()
    {
        if (!controls.CanPlay) return;
        Vector2 look = controls.MouseLook.ReadValue<Vector2>() * mouseSensitivity
                     + controls.StickLook.ReadValue<Vector2>() * stickSpeed * Time.deltaTime;
        transform.Rotate(0f, look.x, 0f);
        pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
        pivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        Vector2 move = Vector2.ClampMagnitude(controls.Move.ReadValue<Vector2>(), 1f);
        Vector3 flat = transform.right * move.x + transform.forward * move.y;
        if (body.isGrounded && vertical < 0f) vertical = -2f;
        vertical -= 18f * Time.deltaTime;
        body.Move((flat * speed + Vector3.up * vertical) * Time.deltaTime);
    }
}
```

**Essaie.** Lance Play et clique dans la Game View. Les flèches déplacent le joueur, la souris oriente la caméra. Sur une manette, utilise les deux sticks. Avance contre le mur, puis vise son sommet : tu dois rester au sol. Quitte Play avant de continuer.

## Démo guidée · Voir une entrée se former

Crée **StationTrace.cs** et ajoute-le à Player. Ouvre **Window → General → Console**. Une pression courte sur Espace produit un début et une annulation. Un maintien de plus de 0,5 s ajoute une validation. Cette différence permet par exemple de remplir une jauge avant de déclencher un scan.

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

public class StationTrace : MonoBehaviour
{
    StationControls controls;
    void OnEnable()
    {
        controls = GetComponent<StationControls>();
        controls.Scan.started += Trace;
        controls.Scan.performed += Trace;
        controls.Scan.canceled += Trace;
        controls.Use.performed += Trace;
    }
    void OnDisable()
    {
        controls.Scan.started -= Trace;
        controls.Scan.performed -= Trace;
        controls.Scan.canceled -= Trace;
        controls.Use.performed -= Trace;
    }
    void Trace(InputAction.CallbackContext ctx)
    {
        Debug.Log(ctx.action.name + " : " + ctx.phase + " via " + ctx.control.displayName);
    }
}
```

## Expériences à mener seul

1. **Mesure ton déplacement.** Sans tourner, pars de Z = −3, avance jusqu’à Z = 5 et regarde le Transform en Play. À 4 unités/s, le trajet fait environ deux secondes. Retire temporairement la limite de norme *et* passe le composite 2D Vector en mode numérique non normalisé (`.AddCompositeBinding("2DVector(mode=1)")`). Compare la distance en diagonale puis restaure le code. **Indice :** le vecteur (1, 1) a une norme de √2.
2. **Compare deux sensibilités.** Dans l’Inspector, double seulement **Stick Speed**. À amplitude maximale, le stick doit tourner environ deux fois plus vite ; le même geste de souris ne change pas. Sans manette, double **Mouse Sensitivity**, vérifie l’effet à la souris et explique pourquoi seul le calcul du stick utilise deltaTime.
3. **Réaffecte Interagir.** En Play, presse F2, puis F. Vérifie dans la Console que F déclenche Use et que E ne le fait plus. Relance Play et réessaie. Lance une autre capture et annule avec Échap : F doit rester actif. Pour retrouver la liaison d’origine, fais F2 puis E.

**Si tu bloques.** Une capsule qui tombe sans fin indique souvent un sol sans collider ou mal placé. Une erreur sur `pivot.localRotation` signifie que le champ Pivot est vide. En cas d’erreur sur `UnityEngine.InputSystem`, vérifie d’abord le package. Enregistre **Station** avec Player, ViewPivot, la caméra et les trois scripts en place.

## Vérifie ta compréhension

**Pourquoi un stick à moitié incliné doit-il faire marcher plus lentement ?** Fais une prédiction, puis compare les valeurs de `Vector2.ClampMagnitude` et de `.normalized` pour une entrée (0.5, 0). Tu peux utiliser temporairement `Debug.Log(move.magnitude);` juste après la ligne qui calcule `move` dans StationMotor.

<details>
<summary>Vérifier mon raisonnement</summary>

ClampMagnitude garde (0.5, 0), car sa longueur est déjà inférieure à 1. Normaliser donnerait (1, 0) : une légère inclinaison ferait avancer à pleine vitesse. Au clavier, les deux comportements se ressemblent ; le défaut devient évident avec une entrée analogique.

</details>

## Diagnostiquer ton résultat

| Symptôme observé | Où regarder | Essai décisif |
|---|---|---|
| Le mur ne bloque pas le joueur | MurTest → Box Collider | Active le collider, décoche Is Trigger et avance droit dessus. |
| Le personnage bouge, le regard reste figé | Player → Station Motor → Pivot | Glisse ViewPivot dans Pivot, clique dans Game puis déplace la souris. |
| Une pression produit plusieurs lignes identiques | Player → Station Trace | Garde une seule instance du script et vérifie que OnDisable retire les quatre abonnements. |
