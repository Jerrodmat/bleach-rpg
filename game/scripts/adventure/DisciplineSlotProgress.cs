using System;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    [JsonInclude] private string? SelectedTechnique { get; set; }
    internal DisciplineArt[] Disciplines => DisciplineArt.Routes[Route];
    internal static DisciplineArt? FindDiscipline(int route,int index) =>
        route is >=1 and <=5 && (uint)index<DisciplineArt.Routes[route].Length ? DisciplineArt.Routes[route][index] : null;
    internal int DisciplineIndex => SelectedTechnique==null || !Awakened ? -1 :
        Array.FindIndex(Disciplines,d=>d.Name==SelectedTechnique && d.Learned(this));
    internal DisciplineArt? ActiveDiscipline => FindDiscipline(Route,DisciplineIndex);
    internal bool ChooseDiscipline(int index)
    {
        if(!Awakened || FindDiscipline(Route,index) is not {} art || !art.Learned(this))return false;
        SelectedTechnique=art.Name;
        return true;
    }
    internal string DisciplineGuide(DisciplineArt skill) => skill.Move.AtHealth(BaseHp).Guide +
        (skill.Bind>0 ? $" · bind ordinary foes for {skill.Bind:0.#} s" : "");
}
