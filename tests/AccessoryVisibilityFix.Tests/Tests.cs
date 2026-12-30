using System;
using System.IO;
using AccessoryVisibilityFix;
using Xunit;

public class SessionTests
{
    private static VisibilitySession New(params ushort?[] masks) =>
        new VisibilitySession(masks.Length == 3 ? masks : new ushort?[3], (_, _) => { });

    [Fact]
    public void LoadoutsAreIndependent()
    {
        var s = New(8, 16, 40);
        Assert.Equal((ushort)16, s.Switch(1, 0, 8, false, true));
        Assert.Equal((ushort)40, s.Switch(2, 0, 16, false, true));
        Assert.Equal((ushort)8, s.Switch(0, 0, 40, false, true));
    }

    [Fact]
    public void HandshakeNeverOverwrites()
    {
        var s = New(8, null, null);
        Assert.Equal((ushort)8, s.Switch(0, 1023, 1023, true, false));
        Assert.Null(s.Switch(1, 1023, 0, false, false));
        Assert.Null(s.Get(1));
    }

    [Fact]
    public void ToggleSentBeforeCorrectionIsMerged()
    {
        var s = New(8 | 16, null, null);
        s.Switch(0, 0, 0, true, true);                       // cliente veía 0, se corrige a 24
        Assert.Equal((ushort)(8 | 16 | 32), s.ClientChanged(0, 32));
    }

    [Fact]
    public void ToggleAfterCorrectionIsAccepted()
    {
        var s = New(8, null, null);
        s.Switch(0, 0, 0, true, true);
        Assert.Equal((ushort)0, s.ClientChanged(0, 0));      // vuelve a mostrar el bit 3
        Assert.Equal((ushort)0, s.Get(0));
    }
}

public class StoreTests
{
    [Fact]
    public void SurvivesRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".sqlite");
        using (var store = new VisibilityStore(path))
        {
            store.Save("uuid-a", 0, 0, 8);
            store.Save("uuid-a", 0, 2, 40);
            store.Save("uuid-a", 0, 2, 48);
            store.Save("uuid-b", 0, 0, 512);
        }
        using (var store = new VisibilityStore(path))
        {
            Assert.Equal(new ushort?[] { 8, null, 48 }, store.Load("uuid-a", 0));
            Assert.Equal(new ushort?[] { 512, null, null }, store.Load("uuid-b", 0));
        }
        File.Delete(path);
    }
}
