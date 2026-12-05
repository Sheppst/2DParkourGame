using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Racine 0 : unique MonoBehaviour pilote, singleton persistant qui relaie le cycle de vie Unity aux racines 1.</summary>
[DefaultExecutionOrder(-1000)]
public class GameManager : MonoBehaviour
{
    /// <summary>Instance unique accessible depuis toute la hierarchie (using static GameManager).</summary>
    public static GameManager GM { get; private set; }

    /// <summary>Nom de la scene du menu principal.</summary>
    [SerializeField] string menuScene = "MainMenu";

    /// <summary>Racine 1 : lecture des entrees joueur.</summary>
    [field: SerializeField] public InputManager Inputs { get; private set; }
    /// <summary>Racine 1 : gestion complete du joueur.</summary>
    [field: SerializeField] public PlayerManager Player { get; private set; }
    /// <summary>Racine 1 : gestion des entites (pieges, pieces, finish...).</summary>
    [field: SerializeField] public EntityManager Entities { get; private set; }
    /// <summary>Racine 1 : gestion du niveau et de la sauvegarde.</summary>
    [field: SerializeField] public LevelManager Level { get; private set; }
    /// <summary>Racine 1 : suivi et effets de camera.</summary>
    [field: SerializeField] public CameraManager Cam { get; private set; }
    /// <summary>Racine 1 : machine a etats des menus (pause, parametres, reassignation).</summary>
    [field: SerializeField] public MenuManager Menus { get; private set; }

    /// <summary>Liens vers les objets de la scene courante (null hors scene de jeu).</summary>
    public SceneLinker Linker { get; private set; }
    /// <summary>Vrai si le jeu est en pause (etat Pause ouvert dans le MenuManager).</summary>
    public bool IsPaused { get; private set; }
    /// <summary>Vrai si une scene de jeu est liee et prete.</summary>
    public bool InGame => Linker != null;

    /// <summary>Relache les objets du niveau, securise le singleton, instancie les racines 1 et relaie Awake.</summary>
    void Awake()
    {
        ReleaseChildren();

        if (GM != null && GM != this)
        { Destroy(gameObject); return; }

        GM = this;
        DontDestroyOnLoad(gameObject);

        Inputs ??= new(); Player ??= new(); Entities ??= new(); Level ??= new(); Cam ??= new(); Menus ??= new();
        Inputs.Awake(); Player.Awake(); Entities.Awake(); Level.Awake(); Cam.Awake(); Menus.Awake();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>Sort les enfants (joueur, camera, UI, SceneLinker...) dans la scene du niveau, avant DontDestroyOnLoad qui les emporterait,
    /// et meme si ce GameManager est un doublon. Un enfant desactive dans l'editeur est detruit : il n'existe pas dans ce niveau.</summary>
    void ReleaseChildren()
    {
        while (transform.childCount > 0)
        {
            Transform c = transform.GetChild(0);
            c.SetParent(null, true);

            if (!c.gameObject.activeSelf) Destroy(c.gameObject);
        }
    }

    /// <summary>Relaie OnEnable.</summary>
    void OnEnable() { if (GM == this) Inputs?.OnEnable(); }

    /// <summary>Lie la scene de depart si sceneLoaded ne l'a pas deja fait.</summary>
    void Start() { if (GM == this && Linker == null) BindScene(); }

    /// <summary>Relaie FixedUpdate (physique).</summary>
    void FixedUpdate()
    {
        if (GM != this || !InGame) return;

        Player.FixedTick();
        Level.FixedTick();
    }

    /// <summary>Relaie Update dans l'ordre : entrees, menus (aussi dans le menu principal), joueur, entites, niveau, camera.</summary>
    void Update()
    {
        if (GM != this) return;

        Inputs.Tick(IsPaused);
        Menus.Tick();

        if (!InGame) return;

        Player.Tick(); Entities.Tick(); Level.Tick(); Cam.Tick();
    }

    /// <summary>Relaie LateUpdate (camera apres le joueur).</summary>
    void LateUpdate() { if (GM == this && InGame) Cam.LateTick(); }

    /// <summary>Relaie OnDisable.</summary>
    void OnDisable() { if (GM == this) Inputs?.OnDisable(); }

    /// <summary>Relaie OnDestroy et libere le singleton.</summary>
    void OnDestroy()
    {
        if (GM != this) return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnbindScene(); Inputs?.OnDestroy();

        Time.timeScale = 1f; GM = null;
    }

    /// <summary>Relaie OnApplicationQuit.</summary>
    void OnApplicationQuit() { if (GM == this) Inputs?.OnDestroy(); }

    /// <summary>Appele par Unity a chaque chargement de scene.</summary>
    void OnSceneLoaded(Scene s, LoadSceneMode m) => BindScene();

    /// <summary>Cherche le SceneLinker de la scene et lie toutes les racines a ses objets (les menus, meme sans SceneLinker).</summary>
    void BindScene()
    {
        UnbindScene();

        Linker = FindAnyObjectByType<SceneLinker>();

        if (Linker != null && !Linker.IsValid(out string err))
        { Debug.LogError($"[GameManager] SceneLinker invalide : {err}", Linker); Linker = null; }

        Menus.Bind();

        if (Linker == null) return;

        Player.Bind(); Entities.Bind(); Level.Bind(); Cam.Bind();
    }

    /// <summary>Delie toutes les racines de la scene precedente.</summary>
    void UnbindScene()
    {
        if (Linker == null) return;

        Cam?.Unbind(); Level?.Unbind(); Entities?.Unbind(); Player?.Unbind();
        Linker = null;
    }

    /// <summary>Met en pause ou reprend le temps du jeu (appele par le MenuManager a l'entree et a la sortie de l'etat Pause).</summary>
    internal void SetPaused(bool paused) { IsPaused = paused; RefreshTimeScale(); }

    /// <summary>Recalcule Time.timeScale selon la pause et le gel camera.</summary>
    public void RefreshTimeScale() => Time.timeScale = IsPaused || (Cam != null && Cam.Effects.IsFrozen) ? 0f : 1f;

    /// <summary>Charge la scene du menu principal.</summary>
    public void LoadMenu() => LoadScene(menuScene);

    /// <summary>Lance la partie : niveau de la sauvegarde pour Continuer, sinon premier niveau de la liste
    /// (la sauvegarde est appliquee au Bind si demande).</summary>
    public void LoadGame(bool continueSave)
    {
        string scene = Level.StartScene(continueSave);

        if (!CanLoad(scene)) return;

        Level.ContinueRequested = continueSave;
        LoadScene(scene);
    }

    /// <summary>Nouvelle partie : la sauvegarde n'est effacee que si le premier niveau peut vraiment etre charge.</summary>
    public void NewGame()
    {
        if (!CanLoad(Level.FirstLevel)) return;

        SaveSystem.Delete();
        LoadGame(false);
    }

    /// <summary>Charge un niveau depuis son depart (enchainement apres un Finish).</summary>
    public void LoadLevel(string scenePath) { Level.ContinueRequested = false; LoadScene(scenePath); }

    /// <summary>Vrai si une scene de niveau est donnee et presente dans les Build Settings (sinon, erreur dans la console).</summary>
    bool CanLoad(string scene)
    {
        if (string.IsNullOrEmpty(scene))
        { Debug.LogError("[GameManager] Aucun niveau dans la liste des niveaux (LevelManager)."); return false; }

        if (InBuild(scene)) return true;

        Debug.LogError($"[GameManager] Scene '{scene}' absente des Build Settings.");

        return false;
    }

    /// <summary>Vrai si la scene (nom ou chemin) est dans les Build Settings.</summary>
    static bool InBuild(string scene)
        => !string.IsNullOrEmpty(scene) && (SceneUtility.GetBuildIndexByScenePath(scene) >= 0 || Application.CanStreamedLevelBeLoaded(scene));

    /// <summary>Charge une scene (nom ou chemin) apres avoir verifie qu'elle est dans les Build Settings.</summary>
    void LoadScene(string scene)
    {
        if (!InBuild(scene))
        { Debug.LogError($"[GameManager] Scene '{scene}' absente des Build Settings."); return; }

        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

#if UNITY_EDITOR
    /// <summary>Editeur : relaie les modifications de l'Inspector (rangement de la liste des niveaux, couleur de l'echarpe).</summary>
    void OnValidate() { Level?.EditorValidate(this); Player?.Scarf?.Refresh(); }
#endif

    /// <summary>Quitte vers le bureau (arrete le Play Mode dans l'editeur).</summary>
    public void QuitToDesktop()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
