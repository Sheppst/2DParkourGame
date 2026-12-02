using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Un niveau de l'enchainement : sa scene et son numero d'ordre (a partir de 1).</summary>
[Serializable]
public struct LevelEntry
{
    /// <summary>Chemin de la scene (Assets/....unity), choisi dans l'Inspector par glisser-deposer de la scene.</summary>
    public string ScenePath;
    /// <summary>Numero d'ordre du niveau (1 = premier) ; les trous sont permis.</summary>
    [Min(1)] public int Number;

    /// <summary>Cree une entree.</summary>
    public LevelEntry(string scenePath, int number) { ScenePath = scenePath; Number = number; }

    /// <summary>Vrai si une scene est renseignee.</summary>
    public readonly bool IsValid => !string.IsNullOrEmpty(ScenePath);
}

/// <summary>Range la liste des niveaux par numero. Une entree modifiee qui prend un numero deja pris pousse d'une unite
/// toutes les autres entrees de ce numero ou d'un numero superieur. Les trous sont gardes.</summary>
public static class LevelOrder
{
    /// <summary>Range la liste (modifiee sur place) en la comparant a son etat precedent (null : inconnu).
    /// Retourne vrai si la liste a change.</summary>
    public static bool Resolve(List<LevelEntry> list, List<LevelEntry> before)
    {
        if (list == null) return false;

        var start = new List<LevelEntry>(list);

        for (int i = 0; i < list.Count; i++)
        { if (list[i].Number < 1) list[i] = new LevelEntry(list[i].ScenePath, 1); }

        if (before != null)
            for (int i = 0; i < list.Count; i++)
            { if (Changed(list, before, i) && Taken(list, i)) PushFrom(list, i); }

        StableSort(list);
        PushDuplicates(list);

        for (int i = 0; i < list.Count; i++)
        { if (!list[i].Equals(start[i])) return true; }

        return false;
    }

    /// <summary>Vrai si l'entree i est nouvelle ou a change depuis l'etat precedent.</summary>
    static bool Changed(List<LevelEntry> list, List<LevelEntry> before, int i) => i >= before.Count || !list[i].Equals(before[i]);

    /// <summary>Vrai si une autre entree porte deja le numero de l'entree i.</summary>
    static bool Taken(List<LevelEntry> list, int i)
    {
        for (int j = 0; j < list.Count; j++)
        { if (j != i && list[j].Number == list[i].Number) return true; }

        return false;
    }

    /// <summary>Pousse d'une unite toutes les autres entrees dont le numero est superieur ou egal a celui de l'entree i.</summary>
    static void PushFrom(List<LevelEntry> list, int i)
    {
        int n = list[i].Number;

        for (int j = 0; j < list.Count; j++)
        { if (j != i && list[j].Number >= n) list[j] = new LevelEntry(list[j].ScenePath, list[j].Number + 1); }
    }

    /// <summary>Tri stable par numero (l'ordre des numeros egaux est garde).</summary>
    static void StableSort(List<LevelEntry> list)
    {
        for (int i = 1; i < list.Count; i++)
        {
            LevelEntry e = list[i];
            int j = i - 1;

            while (j >= 0 && list[j].Number > e.Number)
            { list[j + 1] = list[j]; j--; }

            list[j + 1] = e;
        }
    }

    /// <summary>Doublons restants (etat precedent inconnu) : le second et tous ceux qui suivent sont pousses d'une unite.</summary>
    static void PushDuplicates(List<LevelEntry> list)
    {
        for (int i = 1; i < list.Count; i++)
        {
            if (list[i].Number > list[i - 1].Number) continue;

            for (int j = i; j < list.Count; j++) list[j] = new LevelEntry(list[j].ScenePath, list[j].Number + 1);
        }
    }
}
