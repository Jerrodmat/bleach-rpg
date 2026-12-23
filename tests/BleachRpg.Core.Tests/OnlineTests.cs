using Adventure;
using Xunit;

public sealed class OnlineTests
{
    [Theory]
    [InlineData("  127.0.0.1  ", "127.0.0.1",7788)]
    [InlineData("192.168.0.42:65535","192.168.0.42",65535)]
    [InlineData("coop-a.example.net:8965","coop-a.example.net",8965)]
    [InlineData("localhost","localhost",7788)]
    public void ParsesDirectInvites(string input,string host,int port)
    {
        Assert.True(OnlineRules.ReadEndpoint(input,out string actual,out int value));
        Assert.Equal(host,actual);
        Assert.Equal(port,value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("example.net:")]
    [InlineData("example.net:-1")]
    [InlineData("example.net:65536")]
    [InlineData("https://host.net")]
    [InlineData("-lobby.dev")]
    [InlineData("255.255.255.255")]
    [InlineData("0.0.0.0")]
    [InlineData("224.0.0.2")]
    [InlineData("127.1")]
    [InlineData("10.0.0.999")]
    [InlineData("127.0.0.1:0")]
    [InlineData("127.0.0.1:1:2")]
    [InlineData("::1")]
    public void RejectsInvalidDestinations(string input)
    {
        Assert.False(OnlineRules.ReadEndpoint(input,out _,out _));
    }

    [Fact]
    public void InvitationRequiresCorrectSessionAndChallenge()
    {
        Assert.True(OnlineRules.ValidCode(OnlineRules.NewCode()));
        Assert.False(OnlineRules.ValidCode("12345"));
        Assert.False(OnlineRules.ValidCode("abcdef"));
        const string code="000001";
        var challenge=new byte[OnlineRules.NonceLength];
        var proof=OnlineRules.Proof(code,challenge);
        Assert.True(OnlineRules.ValidProof(code,challenge,proof));
        Assert.False(OnlineRules.ValidProof("000002",challenge,proof));
        Assert.False(OnlineRules.ValidProof(code,challenge,[]));
        challenge[0]=1;
        Assert.False(OnlineRules.ValidProof(code,challenge,proof));
    }
}
