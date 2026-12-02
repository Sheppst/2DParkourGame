using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static GameManager;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>Racine 1 : sauvegarde la progression et replace l'environnement (joueur, pieces) selon elle ; gere la fin du niveau
/// et l'enchainement des niveaux dans l'ordre de la liste.</summary>
[Serializable]
public class LevelManager
{
    /// <summary>Message affiche a la fin du niveau.</summary>
    [SerializeField] string finishMessage = "Niveau termine !";
    /// <summary>Duree d'affichage du message de fin avant le niveau suivant ou le menu (s, temps reel).</summary>
    [SerializeField, Min(0f)] float finishDelay = 2.5f;
    /// <summary>Niveaux enchaines, ranges par numero (1 s apres la derniere modification dans l'Inspector).</summary>
    [SerializeField] List<LevelEntry> levels = new();

    /// <summary>Demande d'appliquer la sauvegarde au prochain chargement de scene (bouton Continuer).</summary>
    public bool ContinueRequested { get; set; }
    /// <summary>Vrai si le niveau est termine.</summary>
    public bool IsFinished { get; private set; }
    /// <summary>Vrai si le joueur est dans au moins une zone bloquante.</summary>
    public bool IsBlocked => blockers.Count > 0;
    /// <summary>Chemin de la scene du premier niveau (null si la liste est vide).</summary>
    public string FirstLevel => ordered.Count > 0 ? ordered[0].ScenePath : null;

    /// <summary>Zones bloquantes contenant le joueur.</summary>
    readonly HashSet<BlockZone> blockers = new();
    /// <summary>Niveaux valides dans l'ordre de jeu (calcule a l'Awake).</summary>
    readonly List<LevelEntry> ordered = new();
    /// <summary>Derniere sauvegarde (en memoire ; position de depart tant qu'aucune n'est faite).</summary>
    SaveData last;
    /// <summary>Chemin de la scene courante.</summary>
    string scene;
    /// <summary>Rang de la scene courante dans la liste (-1 : hors liste, niveau de test, rien n'est ecrit sur le disque).</summary>
    int current = -1;
    /// <summary>Scene a charger a la fin du niveau (null : menu principal).</summary>
    string next;
    /// <summary>Position du joueur au pas physique precedent.</summary>
    Vector2 lastPos;
    /// <summary>Vrai si le joueur a bouge au pas precedent.</summary>
    bool movedBefore;
    /// <summary>Temps restant avant le niveau suivant ou le menu apres la fin.</summary>
    float finishTimer;

    /// <summary>Initialisation independante de la scene : sauvegarde vide et ordre des niveaux.</summary>
    internal void Awake()
    {
        last = new SaveData();
        ordered.Clear();

        foreach (LevelEntry e in levels ?? new List<LevelEntry>())
        {
            if (e.IsValid) ordered.Add(e);
            else Debug.LogWarning($"[LevelManager] Niveau {e.Number} sans scene : ignore.");
        }

        ordered.Sort((a, b) => a.Number.CompareTo(b.Number));

        if (ordered.Count == 0) Debug.LogWarning("[LevelManager] La liste des niveaux est vide.");
    }

    /// <summary>Vrai si la scene fait partie de la liste des niveaux.</summary>
    public bool Contains(string scenePath) => IndexOf(scenePath) >= 0;

    /// <summary>Scene a charger : celle de la sauvegarde pour Continuer (si elle est dans la liste), sinon le premier niveau.</summary>
    public string StartScene(bool continueSave)
        => continueSave && SaveSystem.TryLoad(out SaveData s) && Contains(s.Level) ? s.Level : FirstLevel;

    /// <summary>Rang d'une scene dans la liste (-1 si absente).</summary>
    int IndexOf(string scenePath)
    {
        if (string.IsNullOrEmpty(scenePath)) return -1;

        for (int i = 0; i < ordered.Count; i++)
        { if (ordered[i].ScenePath == scenePath) return i; }

        return -1;
    }

    /// <summary>Prepare le niveau : joueur au PlayerStart, puis sauvegarde de Continuer si elle concerne ce niveau ;
    /// sinon la sauvegarde repart du depart de ce niveau.</summary>
    internal void Bind()
    {
        blockers.Clear(); IsFinished = false; movedBefore = false; finishTimer = 0f; next = null;
        scene = SceneManager.GetActiveScene().path; current = IndexOf(scene);

        PlaceAtStart();
        lastPos = GM.Player.Position;
        last = new SaveData { Level = scene, HasPosition = true, Position = lastPos };

        ShowFinish(false);

        if (ContinueRequested && SaveSystem.TryLoad(out SaveData s) && !s.Finished && s.Level == scene && s.HasPosition)
        { last = s; GM.Entities.LoadCoins(s.Coins); GM.Player.ResetTo(s.Position); lastPos = s.Position; }
        else if (current >= 0) SaveSystem.Write(last);
        else Debug.Log($"[LevelManager] {scene} n'est pas dans la liste des niveaux : niveau de test, aucune sauvegarde ecrite.");

        ContinueRequested = false;
    }

    /// <summary>Place le joueur sur le PlayerStart de la scene (le premier s'il y en a plusieurs).</summary>
    void PlaceAtStart()
    {
        PlayerStart[] starts = UnityEngine.Object.FindObjectsByType<PlayerStart>(FindObjectsSortMode.None);

        if (starts.Length == 0)
        { Debug.LogWarning("[LevelManager] Aucun PlayerStart dans la scene : le joueur garde sa position."); return; }

        if (starts.Length > 1) Debug.LogWarning($"[LevelManager] {starts.Length} PlayerStart dans la scene : seul {starts[0].name} est utilise.", starts[0]);

        GM.Player.ResetTo(starts[0].Position);
    }

    /// <summary>Physique : sauvegarde une seule fois, a la premiere frame ou la situation est adequate.</summary>
    internal void FixedTick()
    {
        Vector2 pos = GM.Player.Position;
        bool moved = (pos - lastPos).sqrMagnitude > 1e-6f;
        lastPos = pos;

        if (CanSave(moved)) Save();

        movedBefore = moved;
    }

    /// <summary>Au sol, immobile, a bouge juste avant, pas bloque, ni mort ni fini.</summary>
    bool CanSave(bool moved) => !moved && movedBefore && GM.Player.Controller.IsGrounded && !IsBlocked && !GM.Player.Death.IsDead && !IsFinished;

    /// <summary>Frame : compte a rebours de fin de niveau (temps reel, insensible a la pause), puis niveau suivant ou menu.</summary>
    internal void Tick()
    {
        if (!IsFinished || (finishTimer -= Time.unscaledDeltaTime) > 0f) return;

        IsFinished = false;

        if (next != null) GM.LoadLevel(next);
        else GM.LoadMenu();
    }

    /// <summary>Delie le niveau.</summary>
    internal void Unbind() { blockers.Clear(); IsFinished = false; }

    /// <summary>Sauvegarde la progression (niveau, position, pieces) en JSON ; en memoire seulement pour un niveau de test.</summary>
    public void Save()
    {
        GM.Entities.CommitCoins();

        last = new SaveData { Level = scene, HasPosition = true, Position = GM.Player.Position, Coins = new List<string>(GM.Entities.SavedCoinIds) };

        if (current >= 0) SaveSystem.Write(last);
    }

    /// <summary>Retour a la derniere sauvegarde : pieces non sauvegardees remises, joueur replace.</summary>
    public void ResetToSave()
    {
        GM.Entities.RevertCoins();
        GM.Player.ResetTo(last.Position);

        lastPos = last.Position; movedBefore = false;
    }

    /// <summary>Termine le niveau : message central, commandes bloquees. La sauvegarde passe au depart du niveau suivant,
    /// ou est marquee terminee apres le dernier niveau de la liste (Continuer verrouille).</summary>
    public void Finish()
    {
        if (IsFinished) return;

        IsFinished = true; finishTimer = finishDelay;
        GM.Player.Controller.Locked = true;
        next = current >= 0 && current + 1 < ordered.Count ? ordered[current + 1].ScenePath : null;

        if (current >= 0 && next != null) SaveSystem.Write(new SaveData { Level = next });
        else if (current >= 0) { last.Finished = true; SaveSystem.Write(last); }

        ShowFinish(true);
    }

    /// <summary>Ajoute/retire une zone bloquante contenant le joueur.</summary>
    public void SetBlocked(BlockZone zone, bool inside) { if (inside) blockers.Add(zone); else blockers.Remove(zone); }

    /// <summary>Affiche/masque le message de fin.</summary>
    void ShowFinish(bool on)
    {
        var t = GM.Linker != null ? GM.Linker.FinishText : null;

        if (t == null)
        { if (on) Debug.Log($"[Level] {finishMessage}"); return; }

        t.text = finishMessage; t.gameObject.SetActive(on);
    }

#if UNITY_EDITOR
    /// <summary>Delai sans modification avant de ranger la liste des niveaux (s).</summary>
    const double EditorSortDelay = 1.0;

    /// <summary>Objet qui porte cette liste (GameManager), pour l'annulation et l'enregistrement.</summary>
    [NonSerialized] UnityEngine.Object editorOwner;
    /// <summary>Moment de la derniere modification de la liste.</summary>
    [NonSerialized] double editorChangedAt;
    /// <summary>Etat de la liste au dernier rangement (null : inconnu, apres une recompilation).</summary>
    [NonSerialized] List<LevelEntry> editorSnapshot;

    /// <summary>Editeur : une valeur a change dans l'Inspector ; le rangement attendra 1 s sans nouvelle modification.</summary>
    internal void EditorValidate(UnityEngine.Object owner)
    {
        editorOwner = owner; editorChangedAt = EditorApplication.timeSinceStartup;

        EditorApplication.update -= EditorWait;
        EditorApplication.update += EditorWait;
    }

    /// <summary>Editeur : attend la fin du delai, puis range la liste.</summary>
    void EditorWait()
    {
        if (editorOwner == null || EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorApplication.update -= EditorWait; return; }

        if (EditorApplication.timeSinceStartup - editorChangedAt < EditorSortDelay) return;

        EditorApplication.update -= EditorWait;
        EditorSort();
    }

    /// <summary>Editeur : range la liste (numeros pris pousses d'une unite, tri), puis ajoute ses scenes aux Build Settings.</summary>
    void EditorSort()
    {
        levels ??= new List<LevelEntry>();
        var copy = new List<LevelEntry>(levels);

        if (LevelOrder.Resolve(copy, editorSnapshot))
        {
            Undo.RecordObject(editorOwner, "Ordre des niveaux");
            levels.Clear(); levels.AddRange(copy);
            EditorUtility.SetDirty(editorOwner);

            if (PrefabUtility.IsPartOfPrefabInstance(editorOwner)) PrefabUtility.RecordPrefabInstancePropertyModifications(editorOwner);
        }

        editorSnapshot = new List<LevelEntry>(levels);
        EditorSyncBuild();
    }

    /// <summary>Editeur : met les scenes de la liste dans les Build Settings, dans l'ordre, apres les autres scenes (menu).</summary>
    void EditorSyncBuild()
    {
        var paths = new List<string>();

        foreach (LevelEntry e in levels)
        {
            if (!e.IsValid || paths.Contains(e.ScenePath)) continue;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(e.ScenePath) == null)
            { Debug.LogWarning($"[LevelManager] Scene introuvable pour le niveau {e.Number} : {e.ScenePath}"); continue; }

            paths.Add(e.ScenePath);
        }

        var build = new List<EditorBuildSettingsScene>();

        foreach (EditorBuildSettingsScene b in EditorBuildSettings.scenes) if (!paths.Contains(b.path)) build.Add(b);
        foreach (string p in paths) build.Add(new EditorBuildSettingsScene(p, true));

        if (SameBuild(build)) return;

        EditorBuildSettings.scenes = build.ToArray();
        Debug.Log("[LevelManager] Build Settings mis a jour avec la liste des niveaux.");
    }

    /// <summary>Vrai si la liste de scenes est identique aux Build Settings actuels.</summary>
    static bool SameBuild(List<EditorBuildSettingsScene> build)
    {
        EditorBuildSettingsScene[] cur = EditorBuildSettings.scenes;

        if (cur.Length != build.Count) return false;

        for (int i = 0; i < cur.Length; i++)
        { if (cur[i].path != build[i].path || cur[i].enabled != build[i].enabled) return false; }

        return true;
    }
#endif
}
