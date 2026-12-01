# 5 · Mettre le jeu en pause sans perdre le contrôle

**Ce que tu vas faire.** Suspends une station jouable, navigue dans ses options et reprends sans déclencher de tir. Pour une démonstration collective, suis « Voir la différence entre les deux horloges » après avoir installé le menu. Le test se fait au clavier et à la souris ; la manette permet aussi de vérifier la navigation.

## Obtenir la scène de départ

**Test avant la démo.** Clique dans la Game View puis presse **F5**. Le réticule doit être centré, le HUD doit afficher **Balises 0/3**, **Charges 2/2 · Réserve 3**. Vise le cube du milieu, clique et vérifie que le HUD passe à 1/3. Le menu Pause sera créé dans la démo ; à ce stade, P ne doit rien ouvrir. Arrête Play après le test.

**Commandes de la station.** Flèches pour marcher, souris pour tourner ; clic gauche pour tirer, R pour recharger et E pour interagir dès que l’émetteur et la mission sont installés. F2 change la liaison d’interaction. Sur manette : stick gauche pour marcher, stick droit pour viser, gâchette droite pour tirer, bouton ouest pour recharger et bouton sud pour interagir.

## Démo guidée · Construire le parcours de navigation

```mermaid
stateDiagram-v2
    state "En jeu" as Jeu
    state "Pause" as Pause
    state "Options" as Options
    [*] --> Jeu
    Jeu --> Pause : P ou Start
    Pause --> Options : choisir Options
    Options --> Pause : revenir sur Options
    Pause --> Jeu : choisir Reprendre
```

Le **focus** est le bouton qui recevra la prochaine validation. Il peut exister même sans pointeur. Le **contexte** détermine quelles commandes répondent : pendant la pause, la manette doit déplacer le focus sans tourner la caméra. Le monde et l’interface ont donc besoin d’horloges et de commandes distinctes.

### Créer les deux écrans

1. Hors Play, crée un deuxième **Canvas** appelé **MenuCanvas**. Choisis **Screen Space – Overlay**, mets **Sort Order** à **10** et reprends les réglages de Canvas Scaler du HUD (1920 × 1080, Match 0.5). Vérifie qu’il possède un **Graphic Raycaster**.
2. Sous MenuCanvas, crée **UI → Panel** nommé **PausePanel** et un second nommé **OptionsPanel**. Conserve leurs ancres étirées sur tout le parent. Mets leurs images de fond en gris très sombre et opaque ; ajoute un **Canvas Group** à chacun. Dans la hiérarchie, ne mets aucun panneau à l’intérieur de l’autre.
3. Dans les deux panneaux, utilise des **UI → Button - TextMeshPro** et un **UI → Text - TextMeshPro** pour le titre. Pour chaque objet du tableau, règle ancre et pivot au **centre**, Pos X à **0**, largeur à **800** et hauteur à **72**. Saisis la position Y indiquée. Centre les textes, décoche **Auto Size** et donne-leur une taille de **30**. Des enfants **Text (TMP)** sont déjà présents sous les boutons : utilise-les pour leurs libellés.

   | Parent | Objet | Type | Pos Y | Texte |
   |---|---|---|---:|---|
   | PausePanel | TitrePause | Texte | 155 | Pause |
   | PausePanel | Reprendre | Bouton | 45 | Reprendre |
   | PausePanel | Options | Bouton | −55 | Options |
   | OptionsPanel | TitreOptions | Texte | 200 | Options |
   | OptionsPanel | Taille | Bouton | 85 | Taille du texte |
   | OptionsPanel | Mouvement | Bouton | −15 | Réduire les animations |
   | OptionsPanel | Retour | Bouton | −115 | Retour |

4. Sur les cinq boutons, choisis **Transition → Color Tint**, un fond sombre en **Normal Color**, un bleu bien visible en **Selected Color**, et un texte clair. Garde **Navigation → Automatic** pour ces colonnes verticales. Vérifie que le composant Image de chaque bouton a **Raycast Target** activé.
5. Conserve exactement **un EventSystem** dans la scène. Dans son Inspector, s’il contient **Standalone Input Module**, utilise **Replace with InputSystemUIInputModule** ou remplace le composant manuellement. Sur **Input System UI Input Module**, utilise les actions UI par défaut (*Assign Default Actions* si les références sont vides). Vérifie en particulier **Move**, **Submit**, **Point** et **Left Click**. Laisse **Send Navigation Events** activé sur l’EventSystem. Ces actions pilotent les boutons ; la map Gameplay construite au cours 1 sera suspendue séparément.

### Donner un comportement aux boutons

Crée **StationMenu.cs**. Ajoute-le à **MenuCanvas**, qui doit toujours rester actif. Le script masque ses deux enfants au lancement. Les boutons sont raccordés par le script : laisse leurs listes **On Click()** vides dans l’Inspector.

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class StationMenu : MonoBehaviour
{
    [SerializeField] StationControls controls;
    [SerializeField] GameObject hud;
    [SerializeField] CanvasGroup pausePanel, optionsPanel;
    [SerializeField] Button resume, options, size, motion, back;
    [SerializeField] TMP_Text[] scalableTexts;
    [SerializeField] float fadeSeconds = 0.15f;

    enum Screen { Game, Pause, Options }
    Screen screen;
    CanvasGroup active;
    float previousScale;
    float[] baseSizes;
    bool reduceMotion, waitingForRelease;
    int sizeStep;

    void Awake()
    {
        baseSizes = new float[scalableTexts.Length];
        for (int i = 0; i < baseSizes.Length; i++)
            baseSizes[i] = scalableTexts[i].fontSize;
        sizeStep = Mathf.Clamp(PlayerPrefs.GetInt("station.size", 0), 0, 2);
        reduceMotion = PlayerPrefs.GetInt("station.motion", 0) == 1;
        ClosePanel(pausePanel);
        ClosePanel(optionsPanel);
        resume.onClick.AddListener(ResumeGame);
        options.onClick.AddListener(OpenOptions);
        size.onClick.AddListener(ChangeSize);
        motion.onClick.AddListener(ChangeMotion);
        back.onClick.AddListener(ReturnToPause);
        ApplySettings();
    }

    void Update()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        if (controls.Capturing) return;
        if (waitingForRelease)
        {
            bool held = (Mouse.current != null && Mouse.current.leftButton.isPressed)
                || (g != null && (g.buttonSouth.isPressed || g.rightTrigger.isPressed))
                || (k != null && (k.enterKey.isPressed || k.numpadEnterKey.isPressed ||
                                  k.spaceKey.isPressed));
            if (!held) { waitingForRelease = false; controls.SetPaused(false); }
            return;
        }
        bool toggle = (k != null && k.pKey.wasPressedThisFrame)
                   || (g != null && g.startButton.wasPressedThisFrame);
        bool cancel = (k != null && k.escapeKey.wasPressedThisFrame)
                   || (g != null && g.buttonEast.wasPressedThisFrame);
        if (screen == Screen.Game && toggle) OpenPause();
        else if (screen == Screen.Options && (toggle || cancel)) ReturnToPause();
        else if (screen == Screen.Pause && (toggle || cancel)) ResumeGame();

        if (active != null)
            active.alpha = reduceMotion || fadeSeconds <= 0f ? 1f
                : Mathf.MoveTowards(active.alpha, 1f, Time.unscaledDeltaTime / fadeSeconds);
    }

    void OpenPause()
    {
        controls.SetPaused(true);
        previousScale = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        hud.SetActive(false);
        screen = Screen.Pause;
        Show(pausePanel, resume);
    }

    void OpenOptions() { screen = Screen.Options; Show(optionsPanel, size); }
    void ReturnToPause() { screen = Screen.Pause; Show(pausePanel, options); }

    void Show(CanvasGroup panel, Button first)
    {
        if (active != null) ClosePanel(active);
        active = panel;
        panel.gameObject.SetActive(true);
        panel.alpha = reduceMotion ? 1f : 0f;
        panel.interactable = true;
        panel.blocksRaycasts = true;
        EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    void ClosePanel(CanvasGroup panel)
    {
        panel.interactable = false;
        panel.blocksRaycasts = false;
        panel.alpha = 0f;
        panel.gameObject.SetActive(false);
    }

    void ResumeGame()
    {
        if (screen == Screen.Game) return;
        screen = Screen.Game;
        EventSystem.current.SetSelectedGameObject(null);
        ClosePanel(active);
        active = null;
        hud.SetActive(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = previousScale;
        waitingForRelease = true;
    }

    void ChangeSize() { sizeStep = (sizeStep + 1) % 3; SaveSettings(); }
    void ChangeMotion() { reduceMotion = !reduceMotion; SaveSettings(); }
    void SaveSettings()
    {
        PlayerPrefs.SetInt("station.size", sizeStep);
        PlayerPrefs.SetInt("station.motion", reduceMotion ? 1 : 0);
        PlayerPrefs.Save();
        ApplySettings();
    }

    void ApplySettings()
    {
        float factor = 1f + 0.25f * sizeStep;
        for (int i = 0; i < baseSizes.Length; i++)
            scalableTexts[i].fontSize = baseSizes[i] * factor;
        size.GetComponentInChildren<TMP_Text>(true).text = $"Taille du texte : {factor * 100f:0} %";
        motion.GetComponentInChildren<TMP_Text>(true).text =
            reduceMotion ? "Réduire les animations : oui" : "Réduire les animations : non";
        if (reduceMotion && active != null) active.alpha = 1f;
    }

    void OnDestroy()
    {
        if (screen != Screen.Game) Time.timeScale = previousScale;
    }
}
```

**Branche l’Inspector avant Play.** Sur Station Menu, glisse **Player** dans Controls, **HUD** dans Hud, puis les deux panneaux dans leurs champs respectifs. Associe **Resume → Reprendre**, **Options → Options**, **Size → Taille**, **Motion → Mouvement**, **Back → Retour**. Dans **Scalable Texts**, mets **11** entrées : les quatre textes du HUD autres que Viseur, les deux titres et les cinq enfants Text (TMP) des boutons. Glisse les objets qui portent effectivement le composant texte. Ne laisse aucune case vide.

**Premier parcours.** Lance Play et appuie sur **P**. Reprendre doit être visiblement sélectionné. Descends avec la flèche bas ou la croix directionnelle, puis valide Options avec Entrée ou le bouton sud. Presse Échap ou le bouton est : le focus revient sur **Options**. Reprends le jeu avec le bouton Reprendre. La caméra ne doit pas tourner pendant la navigation et le clic de reprise ne doit consommer aucune charge.

## Démo guidée · Voir la différence entre les deux horloges

1. Hors Play, mets **Fade Seconds** à **1** sur Station Menu pour rendre le phénomène visible. Lance Play, ouvre Pause et vérifie que « Réduire les animations » est sur **non**.
2. Passe de Pause à Options. Le monde est figé et le nouveau panneau apparaît progressivement. Dans le code, remplace provisoirement **Time.unscaledDeltaTime** par **Time.deltaTime**, puis relance Play : à la première ouverture le panneau reste transparent. Presse P pour revenir au jeu ou arrête Play.
3. Restaure **Time.unscaledDeltaTime**. Active **Réduire les animations** et change d’écran. Le titre et le focus changent immédiatement. Ramène enfin Fade Seconds à **0.15**.

**Pourquoi trois réglages sur CanvasGroup ?** L’alpha décrit ce que tu vois. Interactable autorise les contrôles du groupe. Blocks Raycasts décide si le panneau intercepte les clics. Un panneau peut être transparent tout en interceptant le pointeur. Ici, la fermeture coupe les trois propriétés et désactive l’objet ; l’ouverture choisit explicitement le prochain focus.

## Expériences à mener seul

1. **Dessine les voisins.** Sans souris, navigue de Taille à Retour puis remonte. Sur ces trois boutons, passe **Navigation** à **Explicit**. Affecte les voisins Up/Down de façon à parcourir Taille → Mouvement → Retour, avec le chemin inverse en remontant. **Réussite :** chaque destination est prévisible et le retour vers Pause sélectionne toujours Options.
2. **Teste la lecture en conditions difficiles.** En 1024 × 768 et à 150 %, lis le libellé complet du mouvement réduit puis retourne près de la console. Si un texte est tronqué, agrandis son rectangle, autorise le retour à la ligne et recontrôle qu’il ne chevauche pas son voisin. Relance Play. **Réussite :** taille et mouvement réduit sont conservés, les textes entiers et la sélection visible.
3. **Vérifie le parcours hors éditeur.** Sauvegarde Station. Dans **File → Build Profiles**, active un profil desktop correspondant à ton poste, ajoute la scène ouverte dans **Scene List**, vérifie qu’elle est incluse et lance **Build And Run** dans un dossier de sortie distinct d’Assets. Si le module desktop manque, installe-le via Unity Hub ou réalise d’abord les mêmes essais en Play. Essaie trois parcours : finir sans son, ouvrir Options avec la manette seule, puis reprendre au milieu d’une recharge. **Réussite :** tu comprends le refus à vide, tu peux revenir au jeu sans clic parasite et la recharge se termine une seule fois après la reprise.

**Si tu bloques.** Des boutons cliquables mais impossibles à parcourir indiquent souvent des actions Move/Submit vides ou un focus absent. Si P ouvre un écran noir, vérifie les références des panneaux, l’alpha, le temps non mis à l’échelle et les erreurs de Console. Si un clic traverse le menu, vérifie Graphic Raycaster, le Canvas Group actif et que **HUD** et **MenuCanvas** sont deux objets distincts.

## Vérifie ta compréhension

**Le menu est transparent mais reçoit encore tes clics.** Avant de modifier le code, prédis lesquelles des trois propriétés du Canvas Group affectent la visibilité, les boutons et le passage du pointeur.

<details>
<summary>Vérifier mon raisonnement</summary>

Alpha détermine l’opacité. Interactable autorise les contrôles du groupe. Blocks Raycasts permet à ses éléments graphiques d’intercepter le pointeur. Dans Show et ClosePanel, repère où chaque propriété est réglée. Pour reproduire le symptôme, sur un panneau actif en Play, mets Alpha à zéro dans l’Inspector en mode mouvement réduit après avoir désactivé temporairement StationMenu pour que Update ne restaure pas l’alpha. Relance Play pour retrouver l’état d’origine.

</details>

## Diagnostiquer ton résultat

| Symptôme observé | Où regarder | Essai décisif |
|---|---|---|
| La souris clique mais les flèches ne changent rien | EventSystem et bouton sélectionné | Ouvre Pause avec P, vérifie que Reprendre est en surbrillance, puis presse la flèche bas. |
| Un texte reste petit alors que le réglage indique 150 % | MenuCanvas → Station Menu → Scalable Texts | Ajoute le bon enfant Text (TMP) ; relance puis change de taille. |
| Le panneau devient invisible en pause | Méthode Update de StationMenu | Vérifie que le fondu emploie unscaledDeltaTime, active le mouvement réduit et rouvre Options. |

<a id="demarrage"></a>
```

4. Attends la compilation. Dans la barre de menus de Unity, sélectionne **Station → Fiche 4 → 1 - Installer le point de départ**. Dans la fenêtre de sélection, choisis **ce même .md**. Unity en extrait les fichiers C# de l’annexe et les place dans le projet.
5. Une fois la seconde compilation terminée, clique **Station → Fiche 4 → 2 - Créer la scène** hors Play. Si Unity te propose d’enregistrer la scène courante, enregistre-la. Le constructeur crée une nouvelle scène dans Assets et l’ouvre, avec les références déjà renseignées.
