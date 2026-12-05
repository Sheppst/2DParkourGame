using UnityEngine;

/// <summary>Racine independante : point de depart du joueur dans le niveau (position de ses pieds).
/// Affiche dans l'editeur un cadre a la taille du joueur et l'etiquette "Position Joueur". Le LevelManager y place le joueur.</summary>
public class PlayerStart : MonoBehaviour
{
    /// <summary>Taille du cadre, celle du collider du joueur (unites).</summary>
    [SerializeField] Vector2 size = new(0.5f, 0.90625f);
    /// <summary>Couleur du cadre et de l'etiquette.</summary>
    [SerializeField] Color color = new(0.2f, 0.8f, 1f, 1f);
    /// <summary>Etiquette affichee au-dessus du cadre.</summary>
    [SerializeField] string label = "Position Joueur";

#if UNITY_EDITOR
    /// <summary>Style de l'etiquette, cree une seule fois (couleur mise a jour a chaque dessin).</summary>
    static GUIStyle labelStyle;
#endif

    /// <summary>Position des pieds du joueur au depart.</summary>
    public Vector2 Position => transform.position;

    /// <summary>Dessine le cadre du joueur (pieds sur la position) et son etiquette.</summary>
    void OnDrawGizmos()
    {
        Vector3 center = transform.position + Vector3.up * (size.y * 0.5f);

        Gizmos.color = new Color(color.r, color.g, color.b, 0.25f); Gizmos.DrawCube(center, size);
        Gizmos.color = color; Gizmos.DrawWireCube(center, size);

#if UNITY_EDITOR
        labelStyle ??= new GUIStyle(UnityEditor.EditorStyles.boldLabel);
        labelStyle.normal.textColor = color;
        UnityEditor.Handles.Label(center + Vector3.up * (size.y * 0.5f + 0.4f), label, labelStyle);
#endif
    }
}
