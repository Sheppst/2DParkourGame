using UnityEditor;
using UnityEngine;

/// <summary>Affiche une entree de la liste des niveaux sur une ligne : numero d'ordre, puis la scene (glisser-deposer).</summary>
[CustomPropertyDrawer(typeof(LevelEntry))]
public class LevelEntryDrawer : PropertyDrawer
{
    /// <summary>Largeur du champ du numero.</summary>
    const float NumberWidth = 40f;

    /// <summary>Dessine le numero et le champ de scene ; la scene est stockee par son chemin.</summary>
    public override void OnGUI(Rect r, SerializedProperty p, GUIContent label)
    {
        SerializedProperty path = p.FindPropertyRelative(nameof(LevelEntry.ScenePath)), num = p.FindPropertyRelative(nameof(LevelEntry.Number));

        if (path == null || num == null)
        { EditorGUI.LabelField(r, label.text, "[LevelEntryDrawer] Champs de LevelEntry introuvables."); return; }

        EditorGUI.BeginProperty(r, label, p);

        Rect a = new(r.x, r.y, NumberWidth, r.height), b = new(r.x + NumberWidth + 4f, r.y, r.width - NumberWidth - 4f, r.height);
        num.intValue = Mathf.Max(1, EditorGUI.IntField(a, num.intValue));

        var old = string.IsNullOrEmpty(path.stringValue) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path.stringValue);
        bool lost = old == null && !string.IsNullOrEmpty(path.stringValue);
        Color c = GUI.color;

        if (lost) GUI.color = Color.red;

        var now = (SceneAsset)EditorGUI.ObjectField(b, new GUIContent("", lost ? $"Scene introuvable : {path.stringValue}" : ""), old, typeof(SceneAsset), false);
        GUI.color = c;

        if (now != old) path.stringValue = now != null ? AssetDatabase.GetAssetPath(now) : "";

        EditorGUI.EndProperty();
    }
}
