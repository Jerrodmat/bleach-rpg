using System;
using System.IO;
using System.IO.Compression;

namespace BleachRpg.GodotGame.Audio;

// Joseph Sardin's original CC0 crushed ice #2208, derived short physical
// foley cut only; public compressed preview, not anime/show audio. Exact
// source/processing hashes in FOLEY-CREDITS; lossless derived mono 44.1kHz.
internal static class InkIceCrackPcm
{
    internal static byte[] Decode()
    {
        byte[] packed=Convert.FromBase64String(Crack);
        using var input=new MemoryStream(packed,false);
        using var decoded=new ZLibStream(input,CompressionMode.Decompress);
        var pcm=new byte[14126];
        decoded.ReadExactly(pcm);
        if(decoded.ReadByte()!=-1)throw new InvalidDataException("Unexpected ice foley PCM length");
        return pcm;
    }
    // Derived PCM SHA256 69877e68a7da21425f4364cb167855e7b270430d253b378da932134924c977b7.
    const string Crack=
        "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" +
        "B0z+QGPFGNFZtBV9xSwxVOQie3vyQ7lU9pE1gU31ZVmZYz4yb5onzDXmUvMPs4I8KesBe4/SBtFd+aAUUHcq58Uk0URZrbhFf+En" +
        "RtO3QK/udAmZlcJrOZYNeUeelzX5Ch/gUZyfa5s39X6mDXMt5HzcQ5bncuIvJnMlL7B8Y7ukjedSxlZ5RPwi5tJpM8Jt6CWx4lzu" +
        "R6HKFpoAuxbIKG4oDiu6uKW0tla2VOX6eoxxw5wjP8p+srcx2z1fv8RrlI/iJq0WgepctYVqUQcqMWIGMj9CW2hZpGwzSxiTuIfY" +
        "JX/XKxg+chgPB4oPBcqVAAZ8x1XpncgSktdxcXhtJi9Ghc/mtugY60QbqiK/lC/YJlqL0/QGWJGEaP+JtQ7hKNTnKf5TJpvT5Xbq" +
        "JIJpNT+gDFrAm2UjrkbVgQOZwNCRwJaFwKjq/FZe5IOoVw/6/kqZVEN0EsXEFNrAQZwr/bk5bwNiTUIlpqBbHgU+LQCmvQGPyQBu" +
        "22gwvSYXbaCv0Sd+oonA5B1AsAnAsFnA37LoHRF4taXmVJe+wlYLrx7UDmwtG1h7AjHpy1N5Nj774ZozQMaeQBEXnxaVlebCn3by" +
        "ULKKFJpBqXwSTEGlCdwZSPqaj3MLLgr8vYZcms3d0edX0yZqDHT8lhbRd8CQ/Yj5KeB+PDr7J/b0xhvAlXNAxUbA0zCqTN1gdSgY" +
        "T0lgb2ng7Hv0hruonkPA371A1nh0Aw29oAS++wgP5EeUmiJ38uOKL7GmGpjNRD96h27r4SIehpqI8zT0Yx3+eo9sfQOP+3sxLgde" +
        "C0IH8XQbD67bgeEP0Bnc7OnZ+fGd5xw/4GQ5XJ8MhPYwHPJyMTe4xSscceE6iREF5UPv8nCqUMQuBuzTw3AkIuJCX0jEXgAsiINv" +
        "oqgKUNziZYtBWOc38FE5+D8EXSQvZeFYC3TcaNh1F+t+Bc4QDPwfwmWolIg3e+bucaxQUwIqBl5Q3jpOumzKQHW2cMh1+lbzCY01" +
        "g/U8rKh51dk0VLZjU5xS+4vlRoYxRQmzflQr0xTeDQSqiDzPb/xq/m0Ol125GFmUS2pTJQbsZinnVRS1qBglj8uFNJ7ey+kcK74R" +
        "+agTV2Ipn8oSPIxD+KY8z5NEjHJKBIqRdBuV8h4WBtA2LsHZsgmYWV3w41r8SjaGhwYhMkVoBJjKJOoKfqCieqYBlX4HNzkIrdCW" +
        "OoOZfEM/govc4/rcCqh1CpzlFDweg/xpCm9sAKMZj863hA8jvmnwbiC81xYZ0xDfV6VhfEbu5Vaol+/Q6dxApqkUJc7zPBmDvC9O" +
        "R/kn1IuN+vEKuRS2vxSJ8PqP4AMJlE9kchlwsW2wqi/Wl8RXSYdFDh5BV2gkqjSNuwE9a9F9ZH0CsiUeq6qFrT1NR/10pKeUjFob" +
        "xbc5F6hyEtn4hMqIp2BbhVGZLcEr0sBGGtBUsK+d9IKe0V5wr0vURhwVEtk7mM7QcnC5a3SWygk/JQooc1H52noqa/7D81fy3xv/" +
        "rnlkVq+OQwLyPLpY+VPbKjL2nqiUdS+ztjY4/46kS/vHHlzwaMK7Aolzsjvp7Y0E8yJ3dHZInxy6oMPtIUEtjkUH54m3q+KN0cW4" +
        "abwye5NQ92pRvmXy9rc8eaoeGX5y54uRrnLaWv1gdrrR3dLG1s0aaYlQl1KY3Ktfcc7M+T5rbWZ06rHPn539ir9qsaTl6tidYTst" +
        "G8wVzta5P+Z2d+bVr5n+lK2W9elm/Svrx7gazz99buAsnf0gaUb6fseu3AO5+eUWrYf1geWU9lipSF+ZZ9zTnO1yJmUucPmEdC3r" +
        "V6FxgVx7Nd/lYQsjTwV/trTnV8Yco7nZkP8Sn6mKs1F60cxHrhL6gNxRmZz+PL1gdg+9g9rAvsc+2N7Rx2GziYbOyMyxGTG5Ke4+" +
        "RqY+ylgue1Er9Ref8SENI5rnW5+nhs9lzbCEWyso+Xm22VuPcx11Fsltm7U+4+/0w6m9Er9P+Cu5S84i/bVsq7SwbrKVtEX5jAns" +
        "GPI5cLdvPvsPNmHLshxR64nSdJ7nmt2delbJ7NmOLe4oM5BUpY6yVtmt7lcbKfuQNU+RnVP5I6xNzFkpe/j08zto6SLnu5yuw+Zx" +
        "2cI1Pys6tzo7bGn+jQO/DqjmG6ct4Gp6Y1d9c69aTTmR0/GTf7JFLRB0webjXp5eOeMBu4Kdfo1dW3PuKqf9+vi7/SrYi6nnlEu8" +
        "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";
}
