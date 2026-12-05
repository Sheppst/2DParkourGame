using System.Collections.Generic;
using UnityEngine;
using static GameManager;

/// <summary>Racine independante : zone de mort (chute dans le vide). Cree son propre overlap, visible en gizmo rouge dans l'editeur
/// seulement. Au contact, tue le joueur : il continue de tomber, la camera se fige, puis retour a la sauvegarde apres voidDeathDelay.</summary>
public class DeathZone : MonoBehaviour
{
    /// <summary>Taille de la zone (unites monde).</summary>
    [SerializeField] Vector2 size = new(10f, 2f);
    /// <summary>Decalage du centre de la zone par rapport a l'objet.</summary>
    [SerializeField] Vector2 offset;
    /// <summary>Couleur du gizmo.</summary>
    [SerializeField] Color color = new(1f, 0f, 0f, 0.3f);

    /// <summary>Tampon de resultats partage (evite les allocations).</summary>
    static readonly List<Collider2D> hits = new();
    /// <summary>Filtre incluant les triggers.</summary>
    static readonly ContactFilter2D filter = new() { useTriggers = true };

    /// <summary>Centre monde de la zone.</summary>
    Vector2 Center => (Vector2)transform.position + offset;

    /// <summary>Teste l'overlap avec le joueur et demande sa mort au contact (PlayerDeath refuse les doublons).</summary>
    void FixedUpdate()
    {
        if (GM == null || !GM.InGame || GM.Player.Collider == null || GM.Player.Death.IsDead) return;

        if (Physics2D.OverlapBox(Center, size, 0f, filter, hits) > 0 && hits.Contains(GM.Player.Collider)) GM.Player.Death.Kill(this);
    }

    /// <summary>Represente la zone dans l'editeur (invisible en jeu).</summary>
    void OnDrawGizmos()
    {
        Gizmos.color = color; Gizmos.DrawCube(Center, size);
        Gizmos.color = new Color(color.r, color.g, color.b, 1f); Gizmos.DrawWireCube(Center, size);
    }
}
