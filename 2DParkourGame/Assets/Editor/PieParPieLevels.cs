using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Outil editeur : prepare les scenes de Scenes/Levels pour creer un niveau (GameManager, sol en tiles, entites, lumiere,
/// Finish, PlayerStart), ajoute un PlayerStart a la scene de test Game, remplit la liste des niveaux et les Build Settings.
/// N'ecrase rien : ce qui existe deja dans une scene est garde.</summary>
public static class PieParPieLevels
{
    /// <summary>Dossier des scenes de niveau.</summary>
    const string LevelDir = "Assets/Scenes/Levels";
    /// <summary>Scene de test (hors liste et hors build).</summary>
    const string TestLevel = "Assets/Scenes/Game.unity";
    /// <summary>Scene du menu principal (premiere du build).</summary>
    const string MenuScene = "Assets/Scenes/MainMenu.unity";
    /// <summary>Prefab GameManager (joueur, camera, UI, EventSystem, SceneLinker).</summary>
    const string GameManagerPrefab = "Assets/Prefabs/GameManager.prefab";
    /// <summary>Prefab Finish (arche et portail).</summary>
    const string FinishPrefab = "Assets/Prefabs/Finish.prefab";
    /// <summary>Dossier des tiles du sol generees.</summary>
    const string TileDir = "Assets/Art/Generated/Tiles";
    /// <summary>Chemin serialise de la liste des niveaux dans le GameManager.</summary>
    const string LevelsField = "<Level>k__BackingField.levels";
    /// <summary>Sol de depart : premiere et derniere colonne, et nombre de lignes (le dessus en y = -1).</summary>
    const int FloorFrom = -3, FloorTo = 8, FloorRows = 3;
    /// <summary>Position du Finish dans un niveau neuf (pieds sur le sol de depart).</summary>
    static readonly Vector2 FinishPos = new(6f, 0f);

    /// <summary>Menu : prepare toutes les scenes de niveau.</summary>
    [MenuItem("PieParPie/Setup Levels")]
    public static void Run()
    {
        if (EditorApplication.isPlaying)
        { Debug.LogError("[PieParPieLevels] Quitter le Play Mode avant de preparer les niveaux."); return; }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Setup();
    }

    /// <summary>Point d'entree en batchmode (-executeMethod PieParPieLevels.RunBatch).</summary>
    public static void RunBatch() => Setup();

    /// <summary>Prepare les niveaux, la scene de test, la liste des niveaux puis les Build Settings.</summary>
    static void Setup()
    {
        List<string> levels = LevelScenes();

        if (levels.Count == 0)
        { Debug.LogError($"[PieParPieLevels] Aucune scene dans {LevelDir}."); return; }

        foreach (string p in levels) FillLevel(p);

        AddTestStart();
        FillLevelList(levels);
        SyncBuild(levels);

        AssetDatabase.SaveAssets();
        Debug.Log($"[PieParPieLevels] {levels.Count} niveaux prepares, PlayerStart ajoute a Game, liste des niveaux et Build Settings a jour.");
    }

    /// <summary>Scenes du dossier des niveaux, triees par le nombre de leur nom (Level 2 avant Level 10).</summary>
    static List<string> LevelScenes()
    {
        var r = new List<string>();

        foreach (string g in AssetDatabase.FindAssets("t:Scene", new[] { LevelDir })) r.Add(AssetDatabase.GUIDToAssetPath(g));

        r.Sort((a, b) => Number(a) != Number(b) ? Number(a).CompareTo(Number(b)) : string.CompareOrdinal(a, b));

        return r;
    }

    /// <summary>Nombre contenu dans le nom d'une scene (int.MaxValue s'il n'y en a pas).</summary>
    static int Number(string path)
    {
        Match m = Regex.Match(Path.GetFileNameWithoutExtension(path), @"\d+");

        return m.Success && int.TryParse(m.Value, out int n) ? n : int.MaxValue;
    }

    /// <summary>Remplit une scene de niveau avec ce qui lui manque, puis l'enregistre.</summary>
    static void FillLevel(string path)
    {
        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        RemoveLooseCameras(s);

        if (Find<GameManager>() == null) Instantiate(GameManagerPrefab, null, Vector2.zero);
        if (Find<Light2D>() == null) new GameObject("Global Light 2D").AddComponent<Light2D>().lightType = Light2D.LightType.Global;
        if (Find<Grid>() == null) CreateGround();

        Transform entities = Root(s, "Entities");

        if (entities == null) entities = new GameObject("Entities").transform;

        if (Find<Finish>() == null) Instantiate(FinishPrefab, entities, FinishPos);
        if (Find<PlayerStart>() == null) CreateStart(Vector2.zero);

        if (!EditorSceneManager.SaveScene(s)) Debug.LogError($"[PieParPieLevels] Enregistrement impossible : {path}");
    }

    /// <summary>Supprime les cameras posees seules dans la scene : celle du GameManager les remplace.</summary>
    static void RemoveLooseCameras(Scene s)
    {
        foreach (GameObject go in s.GetRootGameObjects())
        {
            if (!go.TryGetComponent(out Camera _) || PrefabUtility.IsPartOfPrefabInstance(go)) continue;

            Debug.Log($"[PieParPieLevels] {s.name} : camera '{go.name}' supprimee (celle du GameManager la remplace).");
            Object.DestroyImmediate(go);
        }
    }

    /// <summary>Cree la Grid et le Tilemap Ground (collisions fusionnees) avec un petit sol de depart.</summary>
    static void CreateGround()
    {
        var grid = new GameObject("Grid", typeof(Grid));
        var go = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D), typeof(Rigidbody2D), typeof(CompositeCollider2D));
        go.transform.SetParent(grid.transform, false);
        go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        go.GetComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;

        PaintFloor(go.GetComponent<Tilemap>());

        go.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
        go.GetComponent<CompositeCollider2D>().GenerateGeometry(); // sinon le composite est sauve vide (le joueur traverse le sol)
    }

    /// <summary>Peint le sol de depart : herbe sur le dessus, terre pleine dessous, bords sur les cotes, sans tuiles de bas (Notion).</summary>
    static void PaintFloor(Tilemap tm)
    {
        for (int y = -1; y > -1 - FloorRows; y--)
            for (int x = FloorFrom; x <= FloorTo; x++)
            {
                string side = x == FloorFrom ? "L" : x == FloorTo ? "R" : "";
                string mask = y == -1 ? "T" + side : side == "" ? "F" : side;
                Tile t = AssetDatabase.LoadAssetAtPath<Tile>($"{TileDir}/Ground_{mask}_{Mathf.Abs(x) % 3}.asset");

                if (t == null)
                { Debug.LogWarning($"[PieParPieLevels] Tile Ground_{mask} introuvable : lancer PieParPie > Generate Art."); return; }

                tm.SetTile(new Vector3Int(x, y), t);
            }
    }

    /// <summary>Ajoute a la scene de test Game un PlayerStart a la position actuelle du joueur (rien si elle en a deja un).</summary>
    static void AddTestStart()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TestLevel) == null)
        { Debug.LogWarning($"[PieParPieLevels] {TestLevel} introuvable : PlayerStart non ajoute."); return; }

        Scene s = EditorSceneManager.OpenScene(TestLevel, OpenSceneMode.Single);

        if (Find<PlayerStart>() != null) return;

        SceneLinker link = Find<SceneLinker>();

        if (link == null || link.PlayerRoot == null)
        { Debug.LogWarning("[PieParPieLevels] Joueur introuvable dans Game : PlayerStart non ajoute."); return; }

        CreateStart(link.PlayerRoot.position);
        EditorSceneManager.SaveScene(s);
    }

    /// <summary>Cree un PlayerStart a une position.</summary>
    static void CreateStart(Vector2 pos) => new GameObject("PlayerStart", typeof(PlayerStart)).transform.position = pos;

    /// <summary>Remplit la liste des niveaux du prefab GameManager (seulement si elle est vide), numerotee a partir de 1.</summary>
    static void FillLevelList(List<string> levels)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(GameManagerPrefab);

        try
        {
            if (!root.TryGetComponent(out GameManager gm))
            { Debug.LogError("[PieParPieLevels] Le prefab GameManager n'a pas de composant GameManager."); return; }

            var so = new SerializedObject(gm);
            SerializedProperty list = so.FindProperty(LevelsField);

            if (list == null)
            { Debug.LogError($"[PieParPieLevels] Champ introuvable : {LevelsField}"); return; }

            if (list.arraySize > 0)
            { Debug.Log("[PieParPieLevels] Liste des niveaux deja remplie : gardee telle quelle."); return; }

            list.arraySize = levels.Count;

            for (int i = 0; i < levels.Count; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative(nameof(LevelEntry.ScenePath)).stringValue = levels[i];
                e.FindPropertyRelative(nameof(LevelEntry.Number)).intValue = i + 1;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, GameManagerPrefab);
        }
        finally
        { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Build Settings : menu principal, puis les niveaux dans l'ordre ; la scene de test Game en est retiree.</summary>
    static void SyncBuild(List<string> levels)
    {
        var build = new List<EditorBuildSettingsScene> { new(MenuScene, true) };

        foreach (EditorBuildSettingsScene b in EditorBuildSettings.scenes)
        { if (b.path != MenuScene && b.path != TestLevel && !levels.Contains(b.path)) build.Add(b); }

        foreach (string p in levels) build.Add(new EditorBuildSettingsScene(p, true));

        EditorBuildSettings.scenes = build.ToArray();
    }

    /// <summary>Instancie un prefab a une position (signale un prefab manquant).</summary>
    static void Instantiate(string prefabPath, Transform parent, Vector2 pos)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (prefab == null)
        { Debug.LogError($"[PieParPieLevels] Prefab introuvable : {prefabPath}"); return; }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = pos;
    }

    /// <summary>Premier composant du type dans la scene ouverte, objets desactives compris.</summary>
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

    /// <summary>Objet racine de la scene portant ce nom (null si absent).</summary>
    static Transform Root(Scene s, string name)
    {
        foreach (GameObject go in s.GetRootGameObjects()) if (go.name == name) return go.transform;

        return null;
    }
}
