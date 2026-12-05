using System;
using Unity.Cinemachine;
using UnityEngine;
using static GameManager;

/// <summary>Racine 2 : pilote la CinemachineCamera de la scene. Le suivi (zone morte, amortissement, anticipation selon la vitesse,
/// limite dure, decalage au-dessus de la tete) se regle sur son CinemachinePositionComposer. Ici : retour au centre apres
/// immobilite, camera figee pendant une chute dans une zone de mort, glissement sans limite dure jusqu'au joueur apres une mort.</summary>
[Serializable]
public class CameraFollow
{
    /// <summary>Temps d'immobilite au sol avant le retour au centre (s).</summary>
    [SerializeField, Min(0f)] float returnDelay = 1.5f;
    /// <summary>Amortissement du composer pendant le retour au centre (s, plus haut = plus lent).</summary>
    [SerializeField] Vector3 returnDamping = new(1.8f, 1.8f, 0f);
    /// <summary>Camera en perspective seulement : demi-hauteur visible utilisee pour savoir si le joueur est revenu dans la limite dure.</summary>
    [SerializeField, Min(0.01f)] float perspectiveHalfHeight = 5f;

    /// <summary>CinemachineCamera liee (null hors scene de jeu ou si absente).</summary>
    CinemachineCamera cam;
    /// <summary>Composer de position de la camera liee.</summary>
    CinemachinePositionComposer composer;
    /// <summary>Amortissement regle dans l'Inspector du composer.</summary>
    Vector3 baseDamping;
    /// <summary>Zone morte activee dans l'Inspector du composer.</summary>
    bool baseDeadZone;
    /// <summary>Limite dure activee dans l'Inspector du composer.</summary>
    bool baseHardLimits;
    /// <summary>Temps d'immobilite du joueur.</summary>
    float idle;
    /// <summary>Vrai pendant le glissement vers le joueur apres une mort (limite dure suspendue).</summary>
    bool regaining;
    /// <summary>Vrai pendant une chute dans une zone de mort (camera sans cible).</summary>
    bool frozen;
    /// <summary>Etat deja ecrit dans le composer : 0 normal, 1 retour au centre, 2 glissement, 3 les deux ; -1 a reecrire.</summary>
    int applied = -1;

    /// <summary>Initialisation independante de la scene.</summary>
    internal void Awake() { idle = 0f; regaining = frozen = false; applied = -1; }

    /// <summary>Lie la CinemachineCamera du SceneLinker, lui donne le joueur pour cible et la place directement dessus.</summary>
    internal void Bind()
    {
        Awake();
        cam = GM.Linker.FollowCamera; composer = null;

        if (cam == null)
        { Debug.LogWarning("[CameraFollow] Aucune FollowCamera dans le SceneLinker : la camera ne suit pas le joueur."); return; }

        if (!cam.TryGetComponent(out composer))
        { Debug.LogWarning("[CameraFollow] CinemachinePositionComposer manquant sur la FollowCamera.", cam); cam = null; return; }

        baseDamping = composer.Damping; baseDeadZone = composer.Composition.DeadZone.Enabled;
        baseHardLimits = composer.Composition.HardLimits.Enabled;

        cam.Follow = GM.Player.Root; cam.PreviousStateIsValid = false;
    }

    /// <summary>Apres le joueur : gel, retour au centre et glissement, appliques au composer avant le CinemachineBrain.</summary>
    internal void LateTick()
    {
        if (cam == null || composer == null) return;

        PlayerDeath d = GM.Player.Death;
        PlayerController c = GM.Player.Controller;
        bool freeze = d.IsDead && d.FellInVoid;

        if (d.IsDead) regaining = true;

        if (freeze != frozen)
        { frozen = freeze; cam.Follow = freeze ? null : GM.Player.Root; }

        if (freeze) return;

        idle = c.IsMoving || !c.IsGrounded ? 0f : idle + Time.deltaTime;

        if (regaining && Inside()) regaining = false;

        Apply(idle >= returnDelay, regaining);
    }

    /// <summary>Retour au centre : zone morte coupee et amortissement de retour. Glissement : limite dure coupee.
    /// Le composer n'est reecrit que si l'etat change.</summary>
    void Apply(bool back, bool gliding)
    {
        int state = (back ? 1 : 0) + (gliding ? 2 : 0);

        if (state == applied) return;

        applied = state;
        ScreenComposerSettings s = composer.Composition;

        s.DeadZone.Enabled = baseDeadZone && !back;
        s.HardLimits.Enabled = baseHardLimits && !gliding;

        composer.Composition = s;
        composer.Damping = back ? returnDamping : baseDamping;
    }

    /// <summary>Vrai si le point suivi (pieds + TargetOffset) est revenu dans la limite dure de l'ecran.</summary>
    bool Inside()
    {
        Camera unity = GM.Cam.Camera;

        if (unity == null) return true;

        float h = unity.orthographic ? unity.orthographicSize : perspectiveHalfHeight;
        Vector2 half = new(h * unity.aspect, h);
        ScreenComposerSettings s = composer.Composition;

        Vector2 target = (Vector2)(GM.Player.Root.position + composer.TargetOffset);
        Vector2 expected = (Vector2)unity.transform.position + Vector2.Scale(s.ScreenPosition + s.HardLimits.Offset, half * 2f);
        Vector2 d = target - expected, m = Vector2.Scale(s.HardLimits.Size, half);

        return Mathf.Abs(d.x) <= m.x && Mathf.Abs(d.y) <= m.y;
    }

    /// <summary>Rend au composer ses reglages de l'Inspector et delie la camera.</summary>
    internal void Unbind()
    {
        if (composer != null) Apply(false, false);

        cam = null; composer = null; applied = -1;
    }
}
