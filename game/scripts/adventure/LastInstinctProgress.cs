namespace Adventure;

public sealed partial class Journey
{
    // Existing Vasto and character equipment gates own every edit.
    internal bool CanCompareInstincts=>HollowEvolutionComplete&&CanManageBattleSets&&!IsDraftRehearsal&&
        EquippedMutations==MutationSlots&&MutationBits==EquippedBits&&CanCaptureOriginGear;

    internal sealed class InstinctPair
    {
        readonly Journey owner;
        readonly OriginEquipment before,after;
        internal HollowMutation Give {get;}
        internal HollowMutation Take {get;}
        internal int Step {get;private set;}
        internal string Was {get;}
        internal string WouldBe {get;}

        internal static InstinctPair? Plan(Journey j,HollowMutation give)
        {
            if(!j.CanCompareInstincts||!j.HasMutation(give)||j.CurrentOriginGear() is not {} gear)return null;
            var take=Enum.GetValues<HollowMutation>().Single(m=>!j.HasMutation(m));
            var swap=gear with{Selection=(gear.Selection&~(1<<(int)give))|(1<<(int)take)};
            return j.ValidOriginGear(swap)?new(j,give,take,gear,swap):null;
        }

        static string Read(Journey j)=>
            $"Claws +{j.MutatedDamage(100,0)-100}%   ·   Damaging core arts +{j.MutatedDamage(100,1)-100}%\n"+
            $"Finisher +{j.MutationRecovery(0,3,false,false).Health} HP   ·   Air claw +{j.MutationRecovery(0,1,true,false).Spirit} SP";

        InstinctPair(Journey j,HollowMutation give,HollowMutation take,OriginEquipment current,OriginEquipment proposed)
        {
            owner=j;Give=give;Take=take;before=current;after=proposed;
            Was=Read(j);
            // The only write on this scratch copy is RestoreOriginGear's
            // route 3 scalar assignment. No shared list or array is touched.
            var model=(Journey)j.MemberwiseClone();
            model.RestoreOriginGear(after);
            WouldBe=Read(model);
        }

        internal bool Current(Journey j)=>ReferenceEquals(owner,j)&&j.CanCompareInstincts&&
            j.CurrentOriginGear()==before&&j.ValidOriginGear(after);

        internal static string Move(HollowMutation mutation)=>mutation switch
        {
            HollowMutation.Talons=>"Open on the ground with LMB",
            HollowMutation.Glands=>"Hit with Fang Shot, Rend or Rupture (F1 to bind)",
            HollowMutation.Marrow=>"Hold LMB through the third ground claw",
            _=>"Jump and land an air claw or parry and counter"
        };

        // The caller supplies one accepted positive primary. In particular,
        // one counter cannot also pay for the next beat of the pair.
        internal bool Contact(Journey j,int slot,int step,bool air,bool counter)
        {
            if(Step>=2||!Current(j))return false;
            bool matches=(Step==0?Give:Take) switch
            {
                HollowMutation.Talons=>slot==0&&step==1&&!air&&!counter,
                HollowMutation.Glands=>slot is 1 or 2 or 4,
                HollowMutation.Marrow=>slot==0&&step==3&&!air&&!counter,
                HollowMutation.Siphon=>slot==0&&(air||counter),
                _=>false
            };
            if(matches)Step++;
            return matches;
        }

        internal bool Exchange(Journey j)
        {
            if(Step!=2||!Current(j))return false;
            j.RestoreOriginGear(after);Step++;return true;
        }
    }
}
