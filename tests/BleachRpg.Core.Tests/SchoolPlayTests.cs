using Adventure;
using System.Numerics;
using Xunit;

public sealed class SchoolPlayTests
{
    static readonly School[] All=SchoolCatalog.Routes.SelectMany(route=>route).ToArray();

    // Sample the actual hit test, rather than treating two different area names
    // or VFX motifs as evidence that the player has to aim differently.
    static string Mask(Area area)
    {
        var bits=new List<char>();
        for(int x=-8;x<=8;x++)
        for(int z=-8;z<=8;z++)
            bits.Add(SchoolPlay.Contains(area,new(0,0,5),new(x,0,z),8)?'1':'0');
        return new string(bits.ToArray());
    }

    [Fact]
    public void AllSchoolsHaveDistinctMovementFootprintsAndFollowUpTogether()
    {
        SchoolPlay[][] teams=[SchoolPlays.Blades,SchoolPlays.Bows,SchoolPlays.Hollows,SchoolPlays.Keepsakes,SchoolPlays.Masks];
        var masks=Enum.GetValues<Area>().ToDictionary(area=>area,Mask);
        Assert.Equal(8,masks.Values.Distinct().Count());
        var seen=new HashSet<(Footing,string,string,Trick)>();
        for(int route=1;route<=5;route++)
        {
            var roster=SchoolCatalog.Routes[route];
            Assert.Equal(roster.Select(s=>s.Name),teams[route-1].Select(p=>p.Name));
            foreach(var school in roster)
            {
                var p=school.Play;
                Assert.True(seen.Add((p.Footing,masks[p.Opener],masks[p.Finale],p.Trick)),school.Name);
                Assert.NotEmpty(p.Guide);
                Assert.True(p.Guide.Length<=100);
                if(school.Pattern==Pattern.Sting)
                {
                    Assert.Equal(Area.Point,p.Opener);
                    Assert.Equal(Area.Point,p.Finale);
                    Assert.False(p.Trick is Trick.Guard or Trick.Anchor);
                }
            }
        }
        Assert.Equal(All.Length,seen.Count);
    }

    [Fact]
    public void FootprintsRejectOutOfRangeAndRespectAimAndElevation()
    {
        bool Hit(Area area,float x,float z,float y=0)=>SchoolPlay.Contains(area,new(0,0,5),new(x,y,z),9);
        foreach(var area in Enum.GetValues<Area>())
        {
            Assert.False(Hit(area,0,10));
            Assert.False(Hit(area,float.NaN,2));
        }
        Assert.True(Hit(Area.Line,.8f,8));
        Assert.False(Hit(Area.Line,0,-2));
        Assert.False(Hit(Area.Line,0,3,3));
        Assert.True(Hit(Area.Cross,4,5));
        Assert.False(Hit(Area.Cross,4,3));
        Assert.True(Hit(Area.Fan,2,4));
        Assert.False(Hit(Area.Fan,3,4));
        Assert.True(Hit(Area.Ring,5,0));
        Assert.False(Hit(Area.Ring,0,1));
        Assert.True(Hit(Area.Fork,3,5));
        Assert.False(Hit(Area.Burst,3,5));
        Assert.True(Hit(Area.Sweep,0,-5));
    }

    [Fact]
    public void CoverageCannotMultiplyDamageWithoutBound()
    {
        foreach(var s in All)
        foreach(int id in new[]{11,12})
        {
            var area=s.Play.AreaFor(id);
            var art=id==11?s.Starter:s.Finale;
            int primary=art.Damage(100);
            for(int n=1;n<=4;n++)
            {
                int extra=SchoolPlay.Splash(area,art,primary,n);
                Assert.Equal(area==Area.Point,extra==0);
                Assert.True(extra*n<=primary*1.2+n*.5,s.Name);
                int cap=CoopStrikeProgress.LimitTechnique(art,int.MaxValue,43,0,true,false,s,n);
                Assert.True(cap*n<=CoopStrikeProgress.LimitTechnique(art,int.MaxValue,43,0,true,true,s)*1.2+2,s.Name);
            }
        }
    }

    [Fact]
    public void HostBindsOnlyTheConfirmedFoeOnceAndOnlyInsideTheSetup()
    {
        var host=new CoopStrikeProgress();
        object a=new(), b=new();
        var snare=All.First(s=>s.Play.Trick==Trick.Snare);
        host.SchoolContact(11,snare,a,1);
        Assert.False(host.SpendBind(b,2));
        Assert.True(host.SpendBind(a,2));
        Assert.False(host.SpendBind(a,3));
        host.SchoolContact(11,snare,a,10);
        Assert.False(host.SpendBind(a,15));
        host.SchoolContact(11,snare,a,20);
        host.SchoolContact(12,snare,a,21);
        Assert.False(host.SpendBind(a,22));
    }

    [Fact]
    public void QuickdrawRefundRequiresABasicAndCannotRepeatPerOpener()
    {
        var host=new CoopStrikeProgress();
        var hornet=SchoolCatalog.Routes[1][0];
        object enemy=new();
        bool Open(float now)=>host.AcceptTechnique(now,11,School.Offset,1,43,3,false,3,out _);
        Assert.True(Open(0));
        host.SchoolContact(11,hornet,enemy,0);
        host.SchoolContact(0,null,enemy,.5f);
        host.SchoolContact(0,null,enemy,1);
        Assert.False(Open(2.25f));
        Assert.True(Open(3));
    }
}
