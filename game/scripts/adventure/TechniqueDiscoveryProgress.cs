using System;
using System.Collections.Generic;
using System.Linq;
namespace Adventure;

/// <summary>Session-only review of newly eligible optional race arts. Never equips or changes a save.</summary>
internal sealed class TechniqueDiscoveries
{
    Journey? owner;
    int route=-1;
    readonly HashSet<string> known=new(StringComparer.Ordinal);
    readonly List<string> unread=[];

    internal int Count=>unread.Count;

    internal void Observe(Journey j)
    {
        bool baseline=!ReferenceEquals(owner,j)||route!=j.Route;
        bool quiet=j.OpeningActive||j.IsTestRun||j.Route==0;
        if(baseline||quiet)
        {
            owner=j;route=j.Route;
            known.Clear();unread.Clear();
        }
        var available=new HashSet<string>(StringComparer.Ordinal);
        foreach(var art in j.Disciplines)
        {
            if(!art.Learned(j))continue;
            available.Add(art.Name);
            if(known.Add(art.Name)&&!baseline&&!quiet)unread.Add(art.Name);
        }
        // Defensive: a changed eligibility cannot advertise an unavailable art.
        unread.RemoveAll(name=>!available.Contains(name));
    }

    internal bool IsNew(Journey j,int index)
    {
        if(!ReferenceEquals(owner,j)||route!=j.Route||
            Journey.FindDiscipline(j.Route,index) is not {} art || !art.Learned(j))return false;
        return unread.Contains(art.Name);
    }

    internal int Next(Journey j)
    {
        if(!ReferenceEquals(owner,j)||route!=j.Route)return -1;
        foreach(string name in unread)
        {
            int i=Array.FindIndex(j.Disciplines,a=>a.Name==name&&a.Learned(j));
            if(i>=0)return i;
        }
        return -1;
    }

    internal bool Review(Journey j,int index)
    {
        if(!IsNew(j,index))return false;
        return unread.Remove(j.Disciplines[index].Name);
    }
}
