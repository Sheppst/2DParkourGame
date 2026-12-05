using System;
using UnityEngine;
using static GameManager;

/// <summary>Pose d'animation obtenue uniquement par scale et rotation.</summary>
[Serializable]
public struct ScaleRotClip
{
    /// <summary>Duree (one-shot) ou periode (boucle) en secondes.</summary>
    [Min(0.01f)] public float Duration;
    /// <summary>Scale visee au maximum de l'animation.</summary>
    public Vector2 Scale;
    /// <summary>Rotation Z visee au maximum de l'animation (degres, orientee vers l'avant).</summary>
    public float Angle;

    /// <summary>Cree un clip.</summary>
    public ScaleRotClip(float duration, Vector2 scale, float angle) { Duration = duration; Scale = scale; Angle = angle; }

    /// <summary>Pose interpolee entre le neutre (w = 0) et le clip (w = 1).</summary>
    public readonly (Vector2 scale, float angle) Pose(float w) => (Vector2.LerpUnclamped(Vector2.one, Scale, w), Angle * w);
}

/// <summary>Animation image par image du corps et de l'echarpe (environ 3 a 4 transitions de 2 images).</summary>
[Serializable]
public struct SpriteClip
{
    /// <summary>Duree d'affichage d'une image (s).</summary>
    [Min(0.01f)] public float FrameTime;
    /// <summary>Images du corps.</summary>
    public Sprite[] Body;
    /// <summary>Images de l'echarpe, une par image du corps (l'echarpe de repos est gardee s'il en manque).</summary>
    public Sprite[] Scarf;

    /// <summary>Vrai si le clip a au moins une image.</summary>
    public readonly bool IsValid => Body != null && Body.Length > 0 && Body[0] != null;
    /// <summary>Duree totale du clip (s).</summary>
    public readonly float Length => IsValid ? Body.Length * FrameTime : 0f;
}

/// <summary>Racine 2 : anime le pivot visuel du joueur par scale/rotation selon ses etats, et change les images du corps et de l'echarpe
/// (marche, course, prudence, sauts, chutes, reception, ecrasement, empalement).</summary>
[Serializable]
public class PlayerAnimator
{
    /// <summary>Type de l'animation image par image en cours.</summary>
    enum FrameKind
    {
        /// <summary>Aucune : images de repos.</summary>
        None,
        /// <summary>Boucle au sol (marche, course, prudence).</summary>
        Loop,
        /// <summary>Saut : derniere image gardee jusqu'au debut de la chute.</summary>
        Jump,
        /// <summary>Chute legere.</summary>
        FallLight,
        /// <summary>Chute forte (vitesse de chute au-dela de crashSpeed).</summary>
        FallStrong,
        /// <summary>Tomber sur le sol.</summary>
        Land,
        /// <summary>S'ecraser.</summary>
        Crash,
        /// <summary>Empale sur une pique de mur.</summary>
        Impale
    }

    /// <summary>Boucle : se deplacer.</summary>
    [SerializeField] ScaleRotClip move = new(0.35f, new(1f, 0.95f), 4f);
    /// <summary>Boucle : courir.</summary>
    [SerializeField] ScaleRotClip run = new(0.25f, new(1.05f, 0.9f), 8f);
    /// <summary>Boucle : avancer prudemment.</summary>
    [SerializeField] ScaleRotClip sneak = new(0.6f, new(1.05f, 0.8f), 2f);
    /// <summary>Maintien : tomber dans les airs.</summary>
    [SerializeField] ScaleRotClip fallAir = new(0.2f, new(0.85f, 1.15f), 0f);
    /// <summary>One-shot : sauter.</summary>
    [SerializeField] ScaleRotClip jump = new(0.2f, new(0.8f, 1.25f), 0f);
    /// <summary>One-shot : tomber sur le sol.</summary>
    [SerializeField] ScaleRotClip land = new(0.15f, new(1.2f, 0.8f), 0f);
    /// <summary>One-shot : s'ecraser.</summary>
    [SerializeField] ScaleRotClip crash = new(0.45f, new(1.5f, 0.45f), 0f);
    /// <summary>One-shot : interagir.</summary>
    [SerializeField] ScaleRotClip interact = new(0.2f, new(1.1f, 0.9f), 10f);
    /// <summary>One-shot maintenu : mourir.</summary>
    [SerializeField] ScaleRotClip die = new(0.4f, new(0f, 0f), 180f);
    /// <summary>Duree du retournement (scale X passe de 1 a -1).</summary>
    [SerializeField, Min(0.01f)] float turnDuration = 0.12f;
    /// <summary>Vitesse de fondu entre les poses de boucle.</summary>
    [SerializeField, Min(0f)] float blend = 15f;
    /// <summary>Images : saut sur place (la derniere image est gardee jusqu'au debut de la chute).</summary>
    [SerializeField] SpriteClip jumpInPlace = new() { FrameTime = 0.07f };
    /// <summary>Images : empale sur une pique de mur (la derniere image est gardee jusqu'a la reapparition).</summary>
    [SerializeField] SpriteClip impale = new() { FrameTime = 0.12f };
    /// <summary>Images : se deplacer (boucle).</summary>
    [SerializeField] SpriteClip walkFrames = new() { FrameTime = 0.1f };
    /// <summary>Images : courir (boucle).</summary>
    [SerializeField] SpriteClip runFrames = new() { FrameTime = 0.07f };
    /// <summary>Images : avancer prudemment (boucle).</summary>
    [SerializeField] SpriteClip sneakFrames = new() { FrameTime = 0.15f };
    /// <summary>Images : sauter en marche (la derniere image est gardee jusqu'au debut de la chute).</summary>
    [SerializeField] SpriteClip jumpWalkFrames = new() { FrameTime = 0.06f };
    /// <summary>Images : sauter en course (la derniere image est gardee jusqu'au debut de la chute).</summary>
    [SerializeField] SpriteClip jumpRunFrames = new() { FrameTime = 0.06f };
    /// <summary>Images : chute legere (T2 en boucle).</summary>
    [SerializeField] SpriteClip fallLightFrames = new() { FrameTime = 0.08f };
    /// <summary>Images : chute forte (memes 4 premieres images que la chute legere, T4 en boucle).</summary>
    [SerializeField] SpriteClip fallStrongFrames = new() { FrameTime = 0.08f };
    /// <summary>Images : tomber sur le sol (apres une chute legere), commandes bloquees des la 2e image.</summary>
    [SerializeField] SpriteClip landFrames = new() { FrameTime = 0.05f };
    /// <summary>Images : s'ecraser (apres une chute forte), commandes bloquees des la 2e image.</summary>
    [SerializeField] SpriteClip crashFrames = new() { FrameTime = 0.12f };
    /// <summary>Chute legere : numero de la premiere image de la boucle (1 = premiere image ; 3 = debut de T2).</summary>
    [SerializeField, Min(1)] int fallLightLoopImage = 3;
    /// <summary>Chute forte : numero de l'image de depart quand la chute legere devient forte (5 = debut de T3).</summary>
    [SerializeField, Min(1)] int fallStrongStartImage = 5;
    /// <summary>Chute forte : numero de la premiere image de la boucle (7 = debut de T4).</summary>
    [SerializeField, Min(1)] int fallStrongLoopImage = 7;
    /// <summary>Reception (tomber sur le sol, s'ecraser) : numero de l'image ou commence le blocage des commandes.</summary>
    [SerializeField, Min(1)] int receptionLockImage = 2;
    /// <summary>Duree du blocage des commandes apres une chute legere (s), independante de l'animation.</summary>
    [SerializeField, Min(0f)] float landStun = 0.25f;
    /// <summary>Duree du blocage des commandes apres un ecrasement (s), independante de l'animation.</summary>
    [SerializeField, Min(0f)] float crashStun = 0.84f;
    /// <summary>Hauteur du rebond du corps au passage de la 1re a la 2e image de l'ecrasement (unites).</summary>
    [SerializeField, Min(0f)] float crashBounceHeight = 0.15f;
    /// <summary>Duree du rebond du corps (s).</summary>
    [SerializeField, Min(0.01f)] float crashBounceTime = 0.15f;

    /// <summary>One-shot en cours (null si aucun).</summary>
    ScaleRotClip? shot;
    /// <summary>Vrai si le one-shot reste sur sa pose finale (mort).</summary>
    bool shotHold;
    /// <summary>Temps ecoule du one-shot.</summary>
    float shotTime;
    /// <summary>Temps ecoule des boucles.</summary>
    float loopTime;
    /// <summary>Scale X liee a la direction (-1 a 1, anime lors du retournement).</summary>
    float facing = 1f;
    /// <summary>Pose de boucle lissee courante.</summary>
    Vector2 curScale = Vector2.one;
    /// <summary>Angle de boucle lisse courant.</summary>
    float curAngle;
    /// <summary>Clip d'images en cours (valide seulement si kind n'est pas None).</summary>
    SpriteClip clip;
    /// <summary>Type du clip d'images en cours.</summary>
    FrameKind kind;
    /// <summary>Temps ecoule du clip d'images.</summary>
    float clipTime;
    /// <summary>Boucle au sol en cours (0 marche, 1 course, 2 prudence, -1 aucune).</summary>
    int loopId = -1;
    /// <summary>Derniere image affichee du clip (-1 : aucune).</summary>
    int shownIndex = -1;
    /// <summary>Vrai une fois le blocage de la reception commence.</summary>
    bool stunStarted;
    /// <summary>Temps restant du blocage de la reception.</summary>
    float stunTimer;
    /// <summary>Temps restant du rebond de l'ecrasement.</summary>
    float bounceTimer;
    /// <summary>Position locale de repos du pivot visuel (le rebond s'y ajoute).</summary>
    Vector3 visualBase;
    /// <summary>Image de repos du corps (celle du prefab).</summary>
    Sprite idleBody;
    /// <summary>Image de repos de l'echarpe (celle du prefab).</summary>
    Sprite idleScarf;

    /// <summary>Initialisation independante de la scene.</summary>
    internal void Awake() => ResetState();

    /// <summary>Liaison a la scene.</summary>
    internal void Bind()
    {
        SceneLinker l = GM.Linker;
        idleBody = l.PlayerSprite != null ? l.PlayerSprite.sprite : null;
        idleScarf = l.ScarfSprite != null ? l.ScarfSprite.sprite : null;
        visualBase = GM.Player.Visual != null ? GM.Player.Visual.localPosition : Vector3.zero;

        if (l.PlayerSprite == null) Debug.LogWarning("[PlayerAnimator] PlayerSprite non assigne dans le SceneLinker : animations image par image desactivees.", l);

        ResetState();
    }

    /// <summary>Frame : choisit et applique la pose.</summary>
    internal void Tick()
    {
        PlayerController c = GM.Player.Controller;
        PlayerMechanism m = GM.Player.Mechanism;
        float dt = Time.deltaTime;

        ReadEvents(c, m, GM.Player.Death);

        int dir = GM.Player.Death.ImpaleSide != 0 ? GM.Player.Death.ImpaleSide : c.Facing;
        facing = Mathf.MoveTowards(facing, dir, 2f / turnDuration * dt);
        loopTime += dt;

        TickFrames(c, m, GM.Player.Death, dt);

        (Vector2 s, float a) = LoopPose(c);
        float k = 1f - Mathf.Exp(-blend * dt);
        curScale = Vector2.Lerp(curScale, s, k); curAngle = Mathf.Lerp(curAngle, a, k);

        (s, a) = shot.HasValue ? ShotPose(dt) : (curScale, curAngle);

        Transform v = GM.Player.Visual;
        v.localScale = new Vector3(s.x * facing, s.y, 1f);
        v.localRotation = Quaternion.Euler(0f, 0f, -a * dir);
        v.localPosition = visualBase + Vector3.up * Bounce(dt);
    }

    /// <summary>Lance les one-shots et les clips d'images selon les evenements (priorite : mort, ecrasement, atterrissage, saut, interaction).</summary>
    void ReadEvents(PlayerController c, PlayerMechanism m, PlayerDeath d)
    {
        if (shotHold) return;

        if (d.JustDied && d.ImpaleSide != 0 && impale.IsValid)
        { shot = null; shotHold = true; StartFrames(FrameKind.Impale, impale); }
        else if (d.JustDied && d.FellInVoid) { shot = null; shotHold = true; }
        else if (d.JustDied) Play(die, true);
        else if (m.JustCrashed)
        { Play(crash); StartFrames(FrameKind.Crash, crashFrames); }
        else if (m.JustLanded)
        { Play(land); StartFrames(FrameKind.Land, landFrames); }
        else if (c.JustJumped)
        { Play(jump); StartFrames(FrameKind.Jump, !c.IsMoving ? jumpInPlace : c.IsRunning ? jumpRunFrames : jumpWalkFrames); }
        else if (m.JustInteracted) Play(interact);
    }

    /// <summary>Avance le clip d'images : reception, saut, chute, boucle au sol ou repos. Mort : image figee (sauf empalement et chute dans le vide).</summary>
    void TickFrames(PlayerController c, PlayerMechanism m, PlayerDeath d, float dt)
    {
        clipTime += dt;

        if (d.IsDead)
        {
            c.Stunned = false;

            if (kind == FrameKind.Impale) Show(Once());
            else if (d.FellInVoid && !c.IsGrounded && c.Velocity.y < 0f) TickFall(c, m);

            return;
        }

        if ((kind == FrameKind.Land || kind == FrameKind.Crash) && TickReception(c, dt)) return;

        if (kind == FrameKind.Jump && TickJump(c)) return;

        if (!c.IsGrounded && c.Velocity.y < 0f)
        { TickFall(c, m); return; }

        TickGround(c);
    }

    /// <summary>Reception : blocage des commandes (landStun ou crashStun) a partir de receptionLockImage, rebond et tremblement
    /// au passage a la 2e image de l'ecrasement. Derniere image gardee tant que le blocage dure ; une fois libre, bouger l'interrompt.
    /// Retourne faux une fois terminee (ou si le joueur quitte le sol).</summary>
    bool TickReception(PlayerController c, float dt)
    {
        if (!c.IsGrounded)
        { EndReception(c); return false; }

        int i = Once();

        if (!stunStarted && i >= receptionLockImage - 1)
        { stunStarted = true; stunTimer = kind == FrameKind.Crash ? crashStun : landStun; }
        else if (stunStarted) stunTimer -= dt;

        c.Stunned = stunStarted && stunTimer > 0f;
        bool free = !c.Stunned, ended = clipTime >= clip.Length;

        if (free && (ended || (stunStarted && c.IsMoving)))
        { EndReception(c); return false; }

        if (kind == FrameKind.Crash && i >= 1 && shownIndex < 1) CrashImpact();

        Show(i);

        return true;
    }

    /// <summary>Fin de la reception : commandes rendues, images de repos.</summary>
    void EndReception(PlayerController c) { c.Stunned = false; StopFrames(); }

    /// <summary>Saut : derniere image gardee pendant la montee. Retourne faux quand la chute ou le sol prend le relais.</summary>
    bool TickJump(PlayerController c)
    {
        if (c.IsGrounded && !c.JustJumped && clipTime > clip.FrameTime)
        { StopFrames(); return false; }

        if (!c.IsGrounded && c.Velocity.y < 0f) return false;

        Show(Once());

        return true;
    }

    /// <summary>Chute : legere (T2 en boucle), puis forte des que la vitesse de chute depasse crashSpeed (depart a T3, T4 en boucle).</summary>
    void TickFall(PlayerController c, PlayerMechanism m)
    {
        bool strong = -c.Velocity.y >= m.CrashSpeed;

        if (strong && kind != FrameKind.FallStrong && fallStrongFrames.IsValid)
        { StartFrames(FrameKind.FallStrong, fallStrongFrames); clipTime = Mathf.Clamp(fallStrongStartImage - 1, 0, clip.Body.Length - 1) * clip.FrameTime; }
        else if (kind != FrameKind.FallLight && kind != FrameKind.FallStrong) StartFrames(FrameKind.FallLight, fallLightFrames);

        if (kind == FrameKind.None) return;

        Show(Looped((kind == FrameKind.FallStrong ? fallStrongLoopImage : fallLightLoopImage) - 1));
    }

    /// <summary>Au sol : boucle de marche, de course ou de prudence, ou repos a l'arret. En l'air sans chute : image courante gardee.</summary>
    void TickGround(PlayerController c)
    {
        if (!c.IsGrounded)
        { if (kind == FrameKind.Loop) StopFrames(); return; }

        if (!c.IsMoving)
        { if (kind != FrameKind.None) StopFrames(); return; }

        int id = c.IsSneaking ? 2 : c.IsRunning ? 1 : 0;

        if (kind != FrameKind.Loop || loopId != id)
        { StartFrames(FrameKind.Loop, id == 2 ? sneakFrames : id == 1 ? runFrames : walkFrames); loopId = id; }

        if (kind == FrameKind.Loop) Show(Looped(0));
    }

    /// <summary>Choc de l'ecrasement : tremblement de camera (regle sur la ShakeSource de la FollowCamera) et rebond du corps.</summary>
    void CrashImpact()
    {
        bounceTimer = crashBounceTime;

        if (GM.Cam != null && GM.Cam.Effects != null) GM.Cam.Effects.Shake();
        else Debug.LogWarning("[PlayerAnimator] Aucun CameraManager : tremblement de l'ecrasement ignore.");
    }

    /// <summary>Hauteur courante du rebond (aller-retour en cloche), 0 hors rebond.</summary>
    float Bounce(float dt)
    {
        if (bounceTimer <= 0f) return 0f;

        bounceTimer = Mathf.Max(0f, bounceTimer - dt);

        return crashBounceHeight * Mathf.Sin(Mathf.PI * (1f - bounceTimer / crashBounceTime));
    }

    /// <summary>Image courante d'un clip joue une fois (derniere image gardee).</summary>
    int Once() => Mathf.Min(clip.Body.Length - 1, Mathf.FloorToInt(clipTime / clip.FrameTime));

    /// <summary>Image courante d'un clip qui boucle a partir de l'image loopFrom (les images d'avant ne sont jouees qu'une fois).</summary>
    int Looped(int loopFrom)
    {
        int f = Mathf.FloorToInt(clipTime / clip.FrameTime), n = clip.Body.Length;

        if (loopFrom >= n || f < loopFrom) return Mathf.Min(f, n - 1);

        return loopFrom + (f - loopFrom) % (n - loopFrom);
    }

    /// <summary>Demarre un clip d'images (repos si le clip n'a pas d'image).</summary>
    void StartFrames(FrameKind k, SpriteClip c)
    {
        if (!c.IsValid)
        { StopFrames(); return; }

        clip = c; kind = k; clipTime = 0f; shownIndex = -1; loopId = -1; stunStarted = false; stunTimer = 0f;
    }

    /// <summary>Affiche une image du clip (images de repos si elle manque).</summary>
    void Show(int i)
    {
        shownIndex = i;
        bool scarf = clip.Scarf != null && i < clip.Scarf.Length && clip.Scarf[i] != null;

        SetSprites(clip.Body[i] != null ? clip.Body[i] : idleBody, scarf ? clip.Scarf[i] : idleScarf);
    }

    /// <summary>Arrete le clip d'images et remet les images de repos.</summary>
    void StopFrames()
    {
        kind = FrameKind.None; clipTime = 0f; shownIndex = -1; loopId = -1;

        SetSprites(idleBody, idleScarf);
    }

    /// <summary>Applique les images du corps et de l'echarpe (renderers absents ignores).</summary>
    static void SetSprites(Sprite body, Sprite scarf)
    {
        SceneLinker l = GM.Linker;

        if (l == null) return;

        if (l.PlayerSprite != null && body != null && l.PlayerSprite.sprite != body) l.PlayerSprite.sprite = body;
        if (l.ScarfSprite != null && scarf != null && l.ScarfSprite.sprite != scarf) l.ScarfSprite.sprite = scarf;
    }

    /// <summary>Demarre un one-shot.</summary>
    void Play(ScaleRotClip clip, bool hold = false) { shot = clip; shotHold = hold; shotTime = 0f; }

    /// <summary>Pose de boucle selon l'etat : en l'air, prudent, course, marche, ou neutre.</summary>
    (Vector2, float) LoopPose(PlayerController c)
    {
        if (!c.IsGrounded) return c.Velocity.y < 0f ? fallAir.Pose(1f) : (Vector2.one, 0f);

        if (!c.IsMoving) return (Vector2.one, 0f);

        ScaleRotClip l = c.IsSneaking ? sneak : c.IsRunning ? run : move;
        float w = Mathf.Sin(loopTime * Mathf.PI * 2f / l.Duration);
        (Vector2 s, _) = l.Pose(Mathf.Abs(w));

        return (s, l.Angle * w);
    }

    /// <summary>Pose du one-shot : aller-retour en cloche, ou maintien final pour la mort.</summary>
    (Vector2, float) ShotPose(float dt)
    {
        ScaleRotClip clip = shot.Value;
        float t = Mathf.Clamp01((shotTime += dt) / clip.Duration);

        if (!shotHold && t >= 1f) shot = null;

        return clip.Pose(shotHold ? t : Mathf.Sin(t * Mathf.PI));
    }

    /// <summary>Remet la pose a neutre (respawn).</summary>
    internal void ResetState()
    {
        shot = null; shotHold = false; shotTime = loopTime = curAngle = bounceTimer = 0f; facing = 1f; curScale = Vector2.one;

        if (kind != FrameKind.None) StopFrames();

        if (GM != null && GM.Player.IsBound)
        {
            GM.Player.Visual.localScale = Vector3.one; GM.Player.Visual.localRotation = Quaternion.identity;
            GM.Player.Visual.localPosition = visualBase;
        }
    }
}
