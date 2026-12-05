using System;
using System.Collections.Generic;
using UnityEngine;
using static GameManager;

/// <summary>Etat de la machine a etats des menus. La base (Jeu ou Principal) n'est jamais empilee.</summary>
public enum MenuState
{
    /// <summary>Base en jeu : aucun menu ouvert.</summary>
    Game,
    /// <summary>Base du menu principal.</summary>
    Main,
    /// <summary>Menu pause (au-dessus du jeu).</summary>
    Pause,
    /// <summary>Parametres (au-dessus de la pause ou du menu principal).</summary>
    Settings,
    /// <summary>Reassignation d'une touche en cours (au-dessus des parametres).</summary>
    Rebind
}

/// <summary>Racine 1 : machine a etats des menus, sous forme de pile. Jeu > Pause > Parametres > Reassignation, ou
/// Principal > Parametres > Reassignation. La touche de sortie revient toujours d'un seul niveau (en jeu, elle ouvre la pause).</summary>
[Serializable]
public class MenuManager
{
    /// <summary>Etat affiche : le haut de la pile, ou la base.</summary>
    public MenuState Current => stack.Count > 0 ? stack[^1] : Base;
    /// <summary>Base de la scene : Jeu dans une scene de jeu, Principal sinon.</summary>
    public MenuState Base => GM != null && GM.InGame ? MenuState.Game : MenuState.Main;

    /// <summary>Etats ouverts au-dessus de la base, du plus ancien au plus recent.</summary>
    readonly List<MenuState> stack = new();
    /// <summary>Menu pause de la scene (null si absent).</summary>
    PauseMenu pause;
    /// <summary>Menu des parametres de la scene (null si absent).</summary>
    SettingsMenu settings;

    /// <summary>Initialisation independante de la scene.</summary>
    internal void Awake() { stack.Clear(); pause = null; settings = null; }

    /// <summary>Liaison a une scene (jeu ou menu principal) : retrouve ses menus et repart de la base, sans pause.</summary>
    internal void Bind()
    {
        CloseAll();

        SceneLinker l = GM.Linker;
        pause = l != null ? l.Pause : null;
        settings = l != null ? l.Settings : UnityEngine.Object.FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include);
    }

    /// <summary>Frame : la touche de sortie revient d'un niveau (ignoree une fois le niveau termine).</summary>
    internal void Tick()
    {
        if (!GM.Inputs.ExitPressed || (GM.InGame && GM.Level.IsFinished)) return;

        Back();
    }

    /// <summary>Revient d'un niveau : ferme l'etat du haut ; en jeu sans menu ouvert, ouvre la pause.</summary>
    public void Back()
    {
        if (stack.Count > 0) Close(stack[^1]);
        else if (Base == MenuState.Game) Open(MenuState.Pause);
    }

    /// <summary>Ouvre un etat au-dessus de l'etat courant, seulement s'il en est un enfant autorise. Retourne vrai si c'est fait.</summary>
    public bool Open(MenuState state)
    {
        if (!Allowed(Current, state))
        { Debug.LogWarning($"[MenuManager] {state} ne peut pas s'ouvrir depuis {Current}."); return false; }

        if (!Show(state, true)) return false;

        stack.Add(state);

        return true;
    }

    /// <summary>Ferme un etat et tous ceux ouverts au-dessus (du plus recent au plus ancien). Sans effet s'il n'est pas ouvert.</summary>
    public void Close(MenuState state)
    {
        int index = stack.LastIndexOf(state);

        if (index < 0) return;

        while (stack.Count > index)
        {
            MenuState top = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            Show(top, false);
        }
    }

    /// <summary>Ferme tous les etats ouverts et retire la pause.</summary>
    internal void CloseAll()
    {
        if (stack.Count > 0) Close(stack[0]);

        if (GM != null && GM.IsPaused) GM.SetPaused(false);
    }

    /// <summary>Hierarchie des menus : enfants autorises de chaque etat.</summary>
    static bool Allowed(MenuState parent, MenuState child) => child switch
    {
        MenuState.Pause => parent == MenuState.Game,
        MenuState.Settings => parent == MenuState.Pause || parent == MenuState.Main,
        MenuState.Rebind => parent == MenuState.Settings,
        _ => false
    };

    /// <summary>Entree (on) ou sortie d'un etat : panneau, pause du jeu, reassignation. Faux si son menu manque a l'ouverture.</summary>
    bool Show(MenuState state, bool on)
    {
        switch (state)
        {
            case MenuState.Pause:
                if (pause != null) pause.Show(on);
                else if (on) Debug.LogWarning("[MenuManager] Aucun menu pause dans le SceneLinker : jeu en pause sans menu.");

                GM.SetPaused(on);
                return true;

            case MenuState.Settings:
                if (settings == null)
                { if (on) Debug.LogWarning("[MenuManager] Aucun menu des parametres dans la scene."); return !on; }

                settings.Show(on);
                return true;

            case MenuState.Rebind:
                if (!on) GM.Inputs.CancelRebind();

                return true;

            default:
                return false;
        }
    }
}
