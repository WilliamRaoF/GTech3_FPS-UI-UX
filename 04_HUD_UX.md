# 4 · Permettre au joueur de comprendre la station

**Ce que tu vas faire.** Transforme les événements d’une station jouable en informations que le joueur peut comprendre sans lire les logs. Tu construiras le HUD, puis trois signaux sonores synthétisés. Pour une démonstration collective, le test « masquer, recharger, réafficher » permet de voir pourquoi une vue doit relire l’état du monde.

## Obtenir la scène de départ

**Si tu as déjà le projet de la station**, ouvre ta scène et fais le test ci-dessous.

**Test avant la démo.** Clique dans la Game View puis appuie sur **F5** pour annuler l’éventuel tir du premier clic. Vise le cube central, clique une fois et regarde **Window → General → Console**. Attendu : « Balise alimentée », 1/3 et une charge restante. Presse F5 : les balises reviennent à leur taille initiale et le compteur à 0/3. Arrête Play après le test.

**Commandes de la station.** Flèches pour marcher, souris pour tourner ; clic gauche pour tirer, R pour recharger et E pour interagir dès que l’émetteur et la mission sont installés. F2 change la liaison d’interaction. Sur manette : stick gauche pour marcher, stick droit pour viser, gâchette droite pour tirer, bouton ouest pour recharger et bouton sud pour interagir.

## Démo guidée · Construire un HUD qui raconte l’état du monde

Un compteur répond à « où en suis-je ? ». Un verbe près du réticule répond à « que puis-je faire ici ? ». Une confirmation brève répond à « mon action a-t-elle abouti ? ». Si une console verrouillée affiche « Activer », elle promet une action qu’elle va refuser. Affiche plutôt la condition manquante.

| Zone | Exemple en jeu | Quand le regarder |
|---|---|---|
| Haut gauche | Balises 2/3 | Pour choisir l’objectif suivant |
| Centre | + | Pour viser |
| Sous le réticule | Console verrouillée · reste 1 balise | Pour décider quoi faire ici |
| Bas droite | Charges 1/2 · Réserve 3 | Pour décider de recharger |
| Bas centre | Balise alimentée | Pour confirmer le résultat |

### Placer les cinq textes

1. Vérifie dans Package Manager que **Unity UI (uGUI)** est installé. Dans la hiérarchie, crée **GameObject → UI → Canvas**, nomme-le **HUD** et choisis **Screen Space – Overlay**. Sur son **Canvas Scaler**, sélectionne **Scale With Screen Size**, référence **1920 × 1080**, *Match Width Or Height*, Match **0.5**.
2. Sous HUD, crée **UI → Text - TextMeshPro**. Si Unity demande les ressources TMP, choisis **Import TMP Essentials**. En cas de texte absent, tu peux aussi le faire via **Window → TextMeshPro → Import TMP Essential Resources**. Duplique ce texte pour obtenir cinq enfants directs de HUD.
3. Pour chaque enfant, clique sur le carré **Anchor Presets** de Rect Transform. Maintiens **Alt + Maj** (Option + Maj sur Mac) en cliquant sur le préréglage pour appliquer ancre, pivot et position. Saisis ensuite les valeurs ci-dessous. Sur chaque composant texte, désactive **Raycast Target** et **Auto Size**. Choisis une couleur claire et une taille **30** ; utilise **42** pour le viseur.

   | Nom | Ancre | Pos X, Pos Y | Largeur × hauteur | Alignement du texte |
   |---|---|---|---|---|
   | Objectif | haut gauche | 24, −24 | 540 × 100 | haut gauche |
   | Viseur | centre | 0, 0 | 70 × 70 | centre |
   | Verbe | centre | 0, −90 | 900 × 120 | centre |
   | Charges | bas droite | −24, 24 | 560 × 100 | bas droite |
   | Retour | bas centre | 0, 145 | 850 × 100 | centre |
4. Dans le champ texte de **Viseur**, écris **+**. L’ancre indique où le rectangle s’attache au parent ; le pivot indique quel point du rectangle on place à cette position. Avec ancre et pivot en bas à droite, le compteur grandit vers la gauche.

### Relier les textes aux règles du jeu

Crée **StationHUD.cs** et ajoute-le sur **HUD**. Glisse **Player** dans Mission et Controls, puis chaque texte dans le champ correspondant. Le viseur est fixe, il n’a pas de référence à fournir.

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class StationHUD : MonoBehaviour
{
    [SerializeField] StationMission mission;
    [SerializeField] StationControls controls;
    [SerializeField] TMP_Text objective, ammo, prompt, notice;
    bool pad;
    float noticeLeft;

    void OnEnable()
    {
        mission.Changed += OnChange;
        notice.text = "";
        Refresh();
    }
    void OnDisable() { mission.Changed -= OnChange; }

    void OnChange(string message)
    {
        Refresh();
        notice.text = message == "Vide" ? "Chargeur vide · Recharger" : message;
        noticeLeft = 1.2f;
    }

    void Refresh()
    {
        objective.text = mission.Open ? "Sortie ouverte" : $"Balises {mission.Lit}/3";
        ammo.text = $"Charges {mission.Ammo}/{mission.Capacity} · Réserve {mission.Reserve}";
    }

    void LateUpdate()
    {
        var g = Gamepad.current;
        var k = Keyboard.current;
        var m = Mouse.current;
        if (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.1f ||
            g.rightStick.ReadValue().sqrMagnitude > 0.1f || g.buttonSouth.wasPressedThisFrame ||
            g.rightTrigger.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame)) pad = true;
        if ((k != null && k.anyKey.wasPressedThisFrame) ||
            (m != null && (m.delta.ReadValue().sqrMagnitude > 0f || m.leftButton.wasPressedThisFrame)))
            pad = false;
        if (g == null) pad = false;

        noticeLeft -= Time.deltaTime;
        if (noticeLeft <= 0f) notice.text = "";
        var target = mission.Focus;
        prompt.text = "";
        if (!controls.CanPlay || target == null || target.Used) return;
        string key = controls.Use.GetBindingDisplayString(pad ? 1 : 0);
        if (target.kind == StationTarget.TargetKind.Supply)
            prompt.text = $"[{key}] Prendre une charge";
        if (target.kind == StationTarget.TargetKind.Console)
            prompt.text = mission.Lit == 3 ? $"[{key}] Ouvrir la sortie"
                : $"Console verrouillée · Balises {mission.Lit}/3";
    }
}
```

**Vérifie.** Lance Play et tire. Désactive **HUD** avec la case en haut de son Inspector, recharge avec R, puis réactive-le. Le compteur doit afficher les charges actuelles : la vue relit les valeurs quand elle s’abonne. Le message transitoire, lui, n’a pas besoin de rejouer un événement passé. Pour faire ce test sans perdre les entrées clavier, désactive HUD, redonne le focus à Game en cliquant dans le vide, attends la fin du délai de tir puis presse R. Réactive HUD dans l’Inspector et lis le résultat avant de cliquer de nouveau dans Game.

### Choisir où dessiner l’interface

Le **Canvas Overlay** que tu viens de créer garde les charges visibles quand tu tournes le dos à la console. Un **Canvas World Space** conviendrait à un écran fixé sur la console : son texte changerait de taille apparente avec la distance et disparaîtrait de ton champ de vision. **Screen Space – Camera** associe l’interface à une caméra de rendu précise. Pour choisir, pose-toi cette question : « Où le joueur doit-il pouvoir lire cette information ? »

## Démo guidée · Écouter la différence entre commande et résultat

```mermaid
flowchart TD
    A["Pression sur Fire"] --> B{"Émission acceptée ?"}
    B -->|Chargeur vide| C["Clic grave et texte Recharger"]
    B -->|Oui| D["Bip local et compteur décrémenté"]
    D --> E{"Nouvelle balise ?"}
    E -->|Oui| F["Son à la balise et objectif +1"]
    E -->|Non| G["Objectif inchangé"]
```

Crée **StationSound.cs** et ajoute-le à Player. Le composant ajoute la source de commande automatiquement. Le bip de l’émetteur reste centré ; la confirmation de la balise est émise à sa position dans le monde. `PlayClipAtPoint` crée une source temporaire pour cette réponse.

```csharp
using UnityEngine;

[RequireComponent(typeof(AudioSource), typeof(StationMission))]
public class StationSound : MonoBehaviour
{
    StationMission mission;
    AudioSource local;
    AudioClip shot, empty, lit;

    void Awake()
    {
        mission = GetComponent<StationMission>();
        local = GetComponent<AudioSource>();
        local.playOnAwake = false;
        local.spatialBlend = 0f;
        shot = Tone(420f, 0.07f);
        empty = Tone(140f, 0.12f);
        lit = Tone(880f, 0.24f);
    }

    AudioClip Tone(float hz, float duration)
    {
        const int rate = 22050;
        int count = Mathf.RoundToInt(rate * duration);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float envelope = Mathf.Min(1f, t * 160f) * (1f - i / (float)count);
            samples[i] = 0.45f * envelope * Mathf.Sin(2f * Mathf.PI * hz * t);
        }
        var clip = AudioClip.Create("Signal " + hz, count, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void OnEnable() { mission.Changed += Command; mission.BeaconLit += Success; }
    void OnDisable() { mission.Changed -= Command; mission.BeaconLit -= Success; }
    void Command(string result)
    {
        if (result == "Impulsion") local.PlayOneShot(shot);
        if (result == "Vide") local.PlayOneShot(empty);
    }
    void Success(StationTarget target)
    {
        AudioSource.PlayClipAtPoint(lit, target.transform.position);
    }
    void OnDestroy() { Destroy(shot); Destroy(empty); Destroy(lit); }
}
```

**Essaie.** Approche-toi d’une balise sans la toucher, vise-la et tire une fois : bip d’émission puis confirmation aiguë, qui peuvent se chevaucher. Un second tir sur la même balise produit seulement le bip d’émission. Un troisième tir à vide produit le clic grave et « Recharger ». Si tout est silencieux, vérifie **Mute Audio** dans la Game View et l’Audio Listener de Main Camera.

## Vérifie ta compréhension

**Le compteur est correct pendant le jeu mais faux quand on réaffiche le HUD.** Quelle méthode permet de distinguer un événement manqué d’une erreur de calcul du chargeur ? Fais le test avant de lire la réponse.

<details>
<summary>Vérifier mon raisonnement</summary>

Masque le HUD, change les charges et compare la trace de StationMission à ce qu’affiche le HUD à sa réactivation. Une trace correcte localise le problème dans la vue. OnEnable doit réabonner OnChange et appeler Refresh immédiatement : l’événement de recharge a déjà eu lieu lorsque le HUD redevient actif.

</details>

## Diagnostiquer ton résultat

| Symptôme observé | Où regarder | Essai décisif |
|---|---|---|
| Un tir modifie les logs, mais pas les charges visibles | HUD → Station HUD | Vérifie les références Mission et Ammo, puis désactive et réactive HUD. |
| Tu entends le bip de commande, pas la balise | Position et état de la cible | F5, approche-toi et tire sur une balise éteinte. Une balise déjà alimentée ne rejoue pas le succès. |
| Le compteur sort du cadre en 4:3 | Rect Transform de Charges | Choisis ancre et pivot bas droite, puis ressaisis la marge (−24, 24). |
