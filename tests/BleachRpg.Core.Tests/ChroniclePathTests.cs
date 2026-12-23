using Adventure;
using Xunit;
using System.IO;

public sealed class ChroniclePathTests
{
    [Fact]
    public void OnlyActualCompletedSameRealmSitesOpenAndOldReceiptsReload()
    {
        string file=Path.GetTempFileName();
        try
        {
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"Realm":0}""");
            var j=Journey.Load(file);Assert.True(j.ChronicleOpen);
            for(int id=0;id<9;id++)Assert.False(j.ChroniclePathOpen(id));
            Assert.False(j.ChroniclePathOpen(-1));Assert.False(j.ChroniclePathOpen(9));
            foreach(int realm in new[]{0,1,2})
            {
                if(j.Realm!=realm)j.Travel(realm);
                Assert.Equal(realm,j.Realm);
                foreach(var site in SpiritChronicle.For(realm))
                {
                    Assert.False(j.ChroniclePathOpen(site.Id));
                    Assert.True(j.AdvanceChronicle(site.Id,0));Assert.False(j.ChroniclePathOpen(site.Id));
                    Assert.True(j.AdvanceChronicle(site.Id,1));Assert.False(j.ChroniclePathOpen(site.Id));
                    Assert.Empty(j.ResolveChronicle(site.Id,(site.Correct+1)%3));Assert.False(j.ChroniclePathOpen(site.Id));
                    Assert.NotEmpty(j.ResolveChronicle(site.Id,site.Correct));Assert.True(j.ChroniclePathOpen(site.Id));
                }
                Assert.True(j.Save(file));j=Journey.Load(file);
                for(int id=0;id<9;id++)Assert.Equal(id/3==realm,j.ChroniclePathOpen(id));
            }
            Assert.False(Journey.Begin(1).ChroniclePathOpen(0));
            j.Travel(0);Assert.Equal(9,j.ChronicleTotal);
            for(int id=0;id<9;id++)Assert.Equal(id<3,j.ChroniclePathOpen(id));
        }
        finally{File.Delete(file);}
    }
}
