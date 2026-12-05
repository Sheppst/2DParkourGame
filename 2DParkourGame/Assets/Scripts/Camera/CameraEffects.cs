using System;
using Unity.Cinemachine;
using UnityEngine;
using static GameManager;

/// <summary>Proprietes du gel du temps.</summary>
[Serializable]
public struct FreezeSettings
{
    /// <summary>Duree du gel en temps reel (0 = desactive).</summary>
    [Min(0f)] public float Duration;
}

/// <summary>Proprietes du flash.</summary>
[Serializable]
public struct FlashSettings
{
    /// <summary>Duree du fondu du flash (0 = desactive).</summary>
    [Min(0f)] public float Duration;
    /// <summary>Couleur et opacite de depart du flash.</summary>
    public Color Color;
}

/// <summary>Combinaison libre des trois effets (un effet de duree 0 est ignore).</summary>
[Serializable]
public struct CameraEffect
{
    /// <summary>Gel du temps.</summary>
    public FreezeSettings Freeze;
    /// <summary>Vrai : joue le tremblement regle sur le CinemachineImpulseSource du SceneLinker.</summary>
    public bool Shake;
    /// <summary>Flash.</summary>
    public FlashSettings Flash;
}

/// <summary>Racine 2 : systeme auxiliaire d'effets de camera. Gel du temps et flash en temps reel ; tremblement par impulsion Cinemachine,
/// en temps du jeu (fige pendant la pause et le gel, puis repris).</summary>
[Serializable]
public class CameraEffects
{
    /// <summary>Vrai pendant un gel du temps.</summary>
    public bool IsFrozen => freezeTimer > 0f;
    /// <summary>Temps restant du gel.</summary>
    float freezeTimer;
    /// <summary>Temps restant du flash.</summary>
    float flashTimer;
    /// <summary>Flash en cours.</summary>
    FlashSettings flash;

    /// <summary>Initialisation independante de la scene.</summary>
    internal void Awake() => Stop();

    /// <summary>Liaison a la scene : les impulsions Cinemachine suivent le temps du jeu (figees quand Time.timeScale vaut 0).</summary>
    internal void Bind() { Stop(); CinemachineImpulseManager.Instance.IgnoreTimeScale = false; }

    /// <summary>Joue une combinaison d'effets.</summary>
    public void Play(CameraEffect e) { Play(e.Freeze); if (e.Shake) Shake(); Play(e.Flash); }

    /// <summary>Gele le temps (Time.timeScale a 0) pendant la duree.</summary>
    public void Play(FreezeSettings f)
    {
        if (f.Duration <= 0f) return;

        freezeTimer = Mathf.Max(freezeTimer, f.Duration); GM.RefreshTimeScale();
    }

    /// <summary>Fait trembler la camera avec les reglages du CinemachineImpulseSource (forme, duree, force = longueur de
    /// Default Velocity), dans une direction tiree au hasard a chaque fois.</summary>
    public void Shake()
    {
        CinemachineImpulseSource src = GM.Linker != null ? GM.Linker.ShakeSource : null;

        if (src == null)
        { Debug.LogWarning("[CameraEffects] Tremblement sans ShakeSource dans le SceneLinker."); return; }

        float force = src.DefaultVelocity.magnitude, angle = UnityEngine.Random.Range(0f, 2f * Mathf.PI);

        if (force <= 0f)
        { Debug.LogWarning("[CameraEffects] Default Velocity nulle sur la ShakeSource : aucun tremblement.", src); return; }

        src.GenerateImpulseWithVelocity(new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * force);
    }

    /// <summary>Lance un flash plein ecran (necessite FlashImage dans le SceneLinker).</summary>
    public void Play(FlashSettings f)
    {
        if (f.Duration <= 0f) return;

        if (GM.Linker == null || GM.Linker.FlashImage == null)
        { Debug.LogWarning("[CameraEffects] Flash sans FlashImage dans le SceneLinker."); return; }

        flash = f; flashTimer = f.Duration;
    }

    /// <summary>Frame : avance les minuteries en temps reel.</summary>
    internal void Tick()
    {
        float dt = Time.unscaledDeltaTime;

        if (freezeTimer > 0f && (freezeTimer -= dt) <= 0f)
        { freezeTimer = 0f; GM.RefreshTimeScale(); }

        if (flashTimer > 0f)
        { flashTimer = Mathf.Max(0f, flashTimer - dt); SetFlash(flash.Color.a * flashTimer / flash.Duration); }
    }

    /// <summary>Arrete tous les effets et retablit le temps.</summary>
    internal void Unbind() => Stop();

    /// <summary>Remet tous les effets a zero (tremblements en cours compris).</summary>
    void Stop()
    {
        freezeTimer = flashTimer = 0f;
        SetFlash(0f);
        CinemachineImpulseManager.Instance.Clear();

        if (GM != null) GM.RefreshTimeScale();
    }

    /// <summary>Applique l'opacite du flash a l'image.</summary>
    void SetFlash(float alpha)
    {
        var img = GM != null && GM.Linker != null ? GM.Linker.FlashImage : null;

        if (img == null) return;

        Color c = flash.Color; c.a = alpha; img.color = c;
        img.enabled = alpha > 0f;
    }
}
