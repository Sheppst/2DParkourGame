using System;
using UnityEngine;
using static GameManager;

/// <summary>Racine 1 : camera de jeu, pilote le suivi du joueur et les effets.</summary>
[Serializable]
public class CameraManager
{
    /// <summary>Racine 2 : pilotage de la CinemachineCamera (gel, retour au centre, glissement).</summary>
    [field: SerializeField] public CameraFollow Follow { get; private set; }
    /// <summary>Racine 2 : effets (gel, tremblement, flash).</summary>
    [field: SerializeField] public CameraEffects Effects { get; private set; }

    /// <summary>Camera liee (null hors scene de jeu).</summary>
    public Camera Camera { get; private set; }

    /// <summary>Instancie et initialise les racines 2.</summary>
    internal void Awake() { Follow ??= new(); Effects ??= new(); Follow.Awake(); Effects.Awake(); }

    /// <summary>Lie la camera de la scene.</summary>
    internal void Bind() { Camera = GM.Linker.MainCamera; Follow.Bind(); Effects.Bind(); }

    /// <summary>Frame : minuteries des effets.</summary>
    internal void Tick() { if (Camera != null) Effects.Tick(); }

    /// <summary>Apres le joueur : reglages du suivi, avant que le CinemachineBrain place la camera.</summary>
    internal void LateTick() { if (Camera != null) Follow.LateTick(); }

    /// <summary>Delie la camera (les effets en cours sont arretes).</summary>
    internal void Unbind() { Follow.Unbind(); Effects.Unbind(); Camera = null; }
}
