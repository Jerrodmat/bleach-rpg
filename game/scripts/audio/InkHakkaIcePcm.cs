using System;
using System.IO;
using System.IO.Compression;

namespace BleachRpg.GodotGame.Audio;

// Joseph Sardin, original CC0 crushed ice #2205. Distinct from #2208 used
// for Daiguren. Derived short acoustic cut only, public compressed preview,
// not anime/show sound. See FOLEY-CREDITS for exact provenance and processing.
internal static class InkHakkaIcePcm
{
    internal static byte[] Decode()
    {
        byte[] packed=Convert.FromBase64String(Crack);
        using var input=new MemoryStream(packed,false);
        using var decoded=new ZLibStream(input,CompressionMode.Decompress);
        var pcm=new byte[9790];
        decoded.ReadExactly(pcm);
        if(decoded.ReadByte()!=-1)throw new InvalidDataException("Unexpected Hakka ice PCM length");
        return pcm;
    }
    // Derived PCM SHA256 a11d99e89e3a6f418a2f41c75148398cced5bf3f16eb398d0cf1c58b931399f3.
    const string Crack=
        "eNqtmmd8VGXTxuc+ZzcJgVBDkVBCr1KlCYIi3UYvIgiKooIUUUAFRBTpSBEpAgpIk95BioBUQYpIE6TXAALp2ey55/3vgs/zfnm/vdlf" +
        "wnLKfc9cM3PNNbtH5NGP8iNixOE39N6RSImR3JKHv64ENKA+ySHZOXdPr/G6o2lcE8G5oD4IHwloQakoZSQv19zRq7yu6y1N0UjuMpKs" +
        "mZpLikpB7rmnZ/WYntEEjol4+pDrglpLPpBPpJlklTsciWJv1RM6T7/ScbpAd+jfajUfKxSTeHmCNbNJYXlKamDVEZ2qn+k0Xa1buKOy" +
        "LJbfZYp0k77yqbST8thUVeLkhq7T+bpVL2HXbv1JD2k0K6XzfqXuw844KSEF2DUHFp3k/AL9Xf3sVlhCfjWTDvKavCGdpDpo/aXH9bJm" +
        "aATeX9Rd+gur5pcW0oP9npQoeYj3F/ScHmXlA3qY35148Iv+yq4XuK8AV1XH9melpbSR56SU5MKfnGGshXfxUplXnGSA1EHdwyqH9S9N" +
        "BJUQlmmgVgCv4sUnt9j/Ctj8rnux6aamaihWHlfmk+JSUoqAVQFWKiKlQaue1JZKUkHKSn68fECcI+VPHaEztaUkyCjpp/uso1/rn+x3" +
        "GLxrS328T2HdGOkt22UuFk7X9RyfKO9gxzo9okaiQTGBd7N1kE5h954yEO8KyFuyRb5jp8X6PRZGEdelxHKJngZtS+wz2D0efO+Dzl6O" +
        "1JeOYFEYHOKlltTF6ku6SufwmoGF69mjjHSR8bJc1sq38jb+RMttVjtG3Mfru/o+eXAAbJ6SrkT+C+LfBAzyYUEMETlLPG7wdx2Z8pFm" +
        "0bK2hncsWNurbb/RWNPNqeuudRPcI25dt7XznjnKCtmlqXa0s716XimvvveDN84e1c1yUj6UKvICdkwhI17AkgTZLX4ppQvsfHvDVtVP" +
        "iXJWUG4iI+S8lDVNzFNGZR4xmKH1NE5L67PaQT+nSmZLJ3PS3DSLTHNzB9SOaS7tb2Otzz5jF9k8+oZO1MW6GWxTtZq8z47fEKXhMkBe" +
        "At+7xClBn5KPZSh52ZZ/Z8lkeU8aErMrYNaN++eSHQEyJzfXbCDPntfy4BUh7+k9W1/vakW5QIV9p9nA810wLylPk5GNiUB+YtBWWpP5" +
        "L+BJNWqoDRGtS/Wu0R/1Z/a+SJY/0CxkYmWq9g/dhN8h9J+FRSbipeiTRCRdS1G1OUEogVw+ojmkn+ySK/Kn/Ci95EVpJW+y9ytSjmw+" +
        "osO0rQ4lH45Sq5/qZKrzILtN1d+0hnwpn1Fj5cngWrxqyzPYWhG+ucUV3bWRvkVsg1qYmi3IfnHYu0TOEZu+VNdesnOe7sfi02ThCPhi" +
        "qi7UjXpb62FFbdmvH+pwzr6Ix5lkY6q2I4OaywF4oKVclat6xivi9bfUi0w31iTJUs0u881oZ7EZoy/YeP1OFIxy6bf2jC2qPbSYXJIH" +
        "MgPsquBtO6eWu9Bpb/JLpP5th8oq529ntSywc+0ZnQOu67Ud1k2QlfKqHJWbJs7k8M4Eot09OY9ETjh5fV6JNdH+fu1S3nmvbsd7Y7Z3" +
        "PleryNul8v+1csbujbdiu3c41fHNKlPsjusnA3WKV688PP6rmNxJY/fXXPL99nXydIO+L28p/35qi3Ozr+xIbJHku97jzPC/qt897+bN" +
        "tyj+fvmrNYfWXl9ygDQ923drjw3Xj95NreQvnbz56t6EbqZe3K9Pfdr40HPHyk+LKZW+JXm8Y3K+HP1i8geXN58vfLn4rXsP4+yJyN1Z" +
        "c2e54RX7p8OtJmknctctXa74hiwD7w+4knJ57K3qKZ6TEDUqIs43P/K57NNyrs4+OEe7XPFZZwSj7yffjv2nSErZ9DbpJ9IvpG1NayOz" +
        "cr5VuG/RsvnfiHo9sCFpTWLBxLWJd1L7BR6kPnHf3Fevde6ccVPznHNvpw5LP5s1rujNgkdN8F7ee10f5L91+MKs2839O/NVz+l3IuRQ" +
        "1Os5NKZe5BydlflB5rxAevqQzAWmtu8zeSfo8w7a8t7h4Lu+BtmHxvgdNyN7oKtM9XVyz3tPZOxJP5PxedrkpJVJEzJWOlmz9sp+Mesb" +
        "kXX80/0H/BG+IeZJaawXM8+mfPDwWmK7jPc1ztTQgl527weN9dWP2p+lddRH/lXOCKmvA7WcKeyeco84/WWw901gSnrX9LSMzZkJmTUy" +
        "KwTPquf+4B/lu+a85bhuJV8vvxtRxb/HeV97Bk8GOmde8K5LGeeANLRDgxLsEezoHbMrpY5T3WktVewxb752d4r4vne/NldgtK1aUB94" +
        "X3mNbYROtfW8T4OtvOaaJO+a+uY7s93Z4R5wc7gfOyOdA85Cx5pkGaA/e8uC54JHvC9sT7vTe8/LZttqEyrskK7QNtLKJJvr5jnTQjrq" +
        "KZtuJ2pV+vPT8o0+tOfsaq1p1jlfuD3cl5xe8qqN8jKDp7yNNrdm2F32uB2tt6Sjk81d4/xkvpdELGyoa+xN7xXvBW+mt8Kb4F3zSug9" +
        "+cip53ZwK7h53Hg3C/a9a2rLaxoJd1yyfe1f3ghvozfRHtZzUsr8JLHokbmSwzhmPWqhihyGLU7aJvZn7yNvpdfCJtmBcNogyWNmmlsm" +
        "0snnFHeKOv+Y9823skTT7DK7wv5hU22MFtHGMECKNpaP6GVfoxZ8VPRAXjPBcqN+qW20M4zWQJZRj1th3n5U6UcyWsbBvk1hX0EhFYYX" +
        "6/JbBP6zsOx1esx5tMBZGGypLtK18OQyuKapFtZ8WlW70lt3wplFYNXe8hW9Y76sgQ1/lZ9gt3fgwlLyD318m76ju20Fm8sOtY2JRV/z" +
        "tPOds9b5zLli0kHhQ5g1v16xPexJb6K3y3vJ3rGf0yGS5DOzxAwz5cxh8ImjQ+Sjj62U/vS/8XBSMy1A53sZxXOIrnJRu9OfbsskGDyJ" +
        "brRNy+k0+k4LWPc0PP2jlDctyYBKJsYckyGw6ho8CdqHNj+4L0QB1pcx8OtGOs+LdPz8YPKATv+LjiTa9ehAIX1xBo6tQ6esA293osdU" +
        "l7/h4tF09bXYkKA95C94ci5MnqKFpL3UlG3agvjE8VtNe9L3I+lDY+h8X8H/Q9BglekvD0E7iZX/QvGdhrcT0Q9RKLhm3L8KZLrYz2wV" +
        "LSklTdAMcPo4WcisefKbFiOvYvQ18C2iB+1Gm2BLa3065TVdLEGZIJeJeREw60rPKCPrJd78gXKMRhfl1glo32rgukxOi2NizSUZTL8U" +
        "/PmK6F63hfRjYj6Xjm3ke3nSvGNam0LmqkwjP+aST01ApQT4l9J+aMY0+kcJemtFqaTtvR2ZYzK3BSfaV2WTaee0cio6Tzj7TQnzQALm" +
        "lvuqv7n/snvTHNO73rjg/swDmQeDLW1TLaM9bYr3tn1ba8pm6WiKOAOdk6apjLIDvX5edVuCXr2OvjZJY2UT/l2XNDIku3PTnELHlUEx" +
        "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" +
        "rpldU35JJ2fcMdrCGyLjfQ19o01Vcxtlf827HOgSzNBr5jMzgWgUkUW2ePBBoFcw2ZaUDzTWfuudsX3McnevO9Ek2azWr9OZ3z80vfG8" +
        "t+Rz8riLnWumoTPHzXBPmaF2XbCe19uet1PtCi8qOD7wd6Cit0X/oKf3l2zmrHnW6eYMct527oDdcnRmbR0tx5k13hTXvhT8PPiNTZPf" +
        "zBZpq8/rcJkJg7YzG+DF3E4yWjGdHDpmHbvZ+8srbQfbdfaAPW1zURdHwp+J5SOjC6BE3jT1pAF1Ple6mFdMpNlLNW6js4013Z2BksXb" +
        "FJwuq7C8lEy2pYJx6VVTL2f0NHkiNeJjX9+I4VkzsszUf1IlI4szNHKz+zCjZeKRRM2oZka6L5uL3sTgcrvcme2/4b/ru+5L93V2hnr5" +
        "A50Dlb1k/VgW2z7Bi5lXvJ0mq3+a/1d3qZkoa+WSOewsN/PsM8Efg1n1ADxyztYJz4Enyeretrftr7/KBpPL2Wg2MkmV0HZUehmTzVzV" +
        "G3az/dV+YV+0q+xezZAvTSfzgRnvHHKHuO2ISm67zY5DnyxhxaX2Bzg3XT+kpo/Q4/uhGDJQqa/IRY2QnCaBWhio3ZnhqspSlNU2HYGS" +
        "O2z320Wa14jT14Q+PXScTGeOSYQN/vTeDfyYdjw9LdgaZR3tjveXjyqZpWZU1Yj97nPOh854Uyk4IWVS8sGMhnZScHjayNTmwfvOPncc" +
        "DLLRTff38A2mD9eNSPV/a7YE62WW92bSNaIynbT66T3sk768EY7/lNvPd8d/0v+T29q8BMNkk9/s3eDuzMuZfYNtgz0zOweKBapkNvNu" +
        "ahvnoFvNV8Dnub18g/2b/J+687Sk96PXHw572hsamJSREZjsrdbS5pLzue8fX3dfiluOv5+7A8x4vJxmj3jDgp0ytwWOBcZmvhb8PZjL" +
        "W+25+rcsdVLctb48/hr+Fb5kZ5Tssv2Z0r6ku5W2b3iveQXsPdsXDm9vPKesL6dvlXOTiTibrrdjyMPCtpP3Z/BdL0K/YoacTKX/JANN" +
        "Bae/U8xpzETeR+/aQba4LUOcV9ozNisZWxZOKG7iTStz2bzhdHb2mQzuu8rEMRKEfrJP2YK2k11vBd0cSXduoNGSIB+Y4aaNecEMMmNN" +
        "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";
}
