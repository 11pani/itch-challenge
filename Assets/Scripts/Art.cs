using System.Collections.Generic;
using UnityEngine;

// All pixel art lives here as text, so it is easy to edit by hand.
// Palette:  K outline   W white   P pink   p light pink   B black   R blush
//           Y yellow    G grey    V purple v light purple D dark purple
//           g ghost (half see-through)   E eye-white   M mint
public static class Art
{
    static Color32 C(int hex, byte a = 255) => new Color32((byte)(hex >> 16), (byte)(hex >> 8 & 255), (byte)(hex & 255), a);

    public static readonly Color32 Outline = C(0x3a1f4a);
    public static readonly Color32 White = C(0xfff6fb);
    public static readonly Color32 Pink = C(0xff9fd0);
    public static readonly Color32 HotPink = C(0xff4fa3);
    public static readonly Color32 LightPink = C(0xffd3ea);
    public static readonly Color32 Black = C(0x120a16);
    public static readonly Color32 Yellow = C(0xffe27a);
    public static readonly Color32 Lavender = C(0xc9b3ee);
    public static readonly Color32 Purple = C(0x9b6bd6);
    public static readonly Color32 DarkPurple = C(0x2a1338);
    public static readonly Color32 Mint = C(0xbff0e0);
    public static readonly Color32 LaceDim = C(0x6e2a55);
    public static readonly Color32 NightBlue = C(0x1c1a4a);

    static readonly Dictionary<char, Color32> pal = new Dictionary<char, Color32>
    {
        {'K', C(0x3a1f4a)}, {'W', C(0xfff6fb)}, {'P', C(0xff9fd0)}, {'p', C(0xffd3ea)},
        {'B', C(0x120a16)}, {'R', C(0xff6fa8)}, {'Y', C(0xffe27a)}, {'G', C(0xd9c8e8)},
        {'V', C(0x9b6bd6)}, {'v', C(0xc9a6f2)}, {'D', C(0x5b2a6e)}, {'g', C(0xe8f4ff)},
        {'E', C(0xffffff)}, {'M', C(0xbff0e0)}, {'O', C(0xff8a3d)},
        {'T', C(0xf6d2a8)}, {'n', C(0xc99566)}, {'N', C(0xc98f63)},
    };

    public static Color32 Col(char ch) => pal.TryGetValue(ch, out var c) ? c : new Color32(255, 0, 255, 255);
    public static float Alpha(char ch) => ch == 'g' ? 0.55f : 1f;

    // ---------------- KITTEN (16x16) ----------------
    public static readonly string[] CatIdle = {
        "................",
        "..K..........K..",
        ".KPK........KPK.",
        ".KPPK......KPPK.",
        ".KWWWKKKKKKWWWK.",
        "KWWWWWWWWWWWWWWK",
        "KWWWWWWWWWWWWWWK",
        "KWWBBWWWWWWBBWWK",
        "KWWBBWWWWWWBBWWK",
        "KWRWWWWKKWWWWRWK",
        "KWWWWWWWWWWWWWWK",
        ".KWWWWWWWWWWWWK.",
        "..KKWWWWWWWWKK..",
        "..KWWKWWWWKWWK..",
        "..KWWKKKKKKWWK..",
        "...KK......KK...",
    };
    public static readonly string[] CatBlink = {
        "................",
        "..K..........K..",
        ".KPK........KPK.",
        ".KPPK......KPPK.",
        ".KWWWKKKKKKWWWK.",
        "KWWWWWWWWWWWWWWK",
        "KWWWWWWWWWWWWWWK",
        "KWWWWWWWWWWWWWWK",
        "KWKKKWWWWWWKKKWK",
        "KWRWWWWKKWWWWRWK",
        "KWWWWWWWWWWWWWWK",
        ".KWWWWWWWWWWWWK.",
        "..KKWWWWWWWWKK..",
        "..KWWKWWWWKWWK..",
        "..KWWKKKKKKWWK..",
        "...KK......KK...",
    };
    public static readonly string[] CatEat = {
        "................",
        "..K..........K..",
        ".KPK........KPK.",
        ".KPPK......KPPK.",
        ".KWWWKKKKKKWWWK.",
        "KWWWWWWWWWWWWWWK",
        "KWWWWWWWWWWWWWWK",
        "KWWWWWWWWWWWWWWK",
        "KWKKKWWWWWWKKKWK",
        "KWRWWWKKKKWWWRWK",
        "KWWWWWKRRKWWWWWK",
        ".KWWWWWKKWWWWWK.",
        "..KKWWWWWWWWKK..",
        "..KWWKWWWWKWWK..",
        "..KWWKKKKKKWWK..",
        "...KK......KK...",
    };
    // The creepy stare: big black eyes, no mouth, no blush.
    public static readonly string[] CatStare = {
        "................",
        "..K..........K..",
        ".KPK........KPK.",
        ".KPPK......KPPK.",
        ".KWWWKKKKKKWWWK.",
        "KWWWWWWWWWWWWWWK",
        "KWWBBBWWWWBBBWWK",
        "KWBBBBBWWBBBBBWK",
        "KWBBEBBWWBBEBBWK",
        "KWBBBBBWWBBBBBWK",
        "KWWBBBWWWWBBBWWK",
        ".KWWWWWWWWWWWWK.",
        "..KKWWWWWWWWKK..",
        "..KWWKWWWWKWWK..",
        "..KWWKKKKKKWWK..",
        "...KK......KK...",
    };

    // ---------------- EGG (12x14) ----------------
    public static readonly string[] Egg = {
        "....KKKK....",
        "..KKppppKK..",
        ".KppppppppK.",
        ".KpPPpppppK.",
        "KppPPppppppK",
        "KppppppvvppK",
        "KpppppppvppK",
        "KpvvpppppppK",
        "KpvvpppppppK",
        "KppppppppPpK",
        ".KppppppPPK.",
        ".KppppppppK.",
        "..KKppppKK..",
        "....KKKK....",
    };

    // ---------------- ITEMS ----------------
    public static readonly string[] Bowl = {
        "..OYOYO..",
        ".OYOYOYO.",
        "KKKKKKKKK",
        ".KPPPPPK.",
        "..KKKKK..",
    };
    public static readonly string[] Ball = {
        ".KKK.",
        "KPWPK",
        "KWPWK",
        "KPWPK",
        ".KKK.",
    };
    public static readonly string[] IconFood = {
        "..KKK..",
        ".KWWWK.",
        "KWWWWWK",
        "KWBBBWK",
        ".KKKKK.",
    };
    public static readonly string[] IconPlay = {
        ".KKKKK.",
        "KPWPWPK",
        "KWPWPWK",
        "KPWPWPK",
        ".KKKKK.",
    };
    public static readonly string[] IconSleep = {
        "..KKK..",
        ".KYYK..",
        "KYYK...",
        ".KYYK..",
        "..KKK..",
    };
    public static readonly string[] Heart = {
        ".R.R.",
        "RRRRR",
        ".RRR.",
        "..R..",
    };

    // ---------------- MIDNIGHT FORMS ----------------
    // 0 feed most: Greedy Ghost
    public static readonly string[] FormGreedy = {
        ".....KKKKKK.....",
        "...KKppppppKK...",
        "..KppppppppppK..",
        ".KppBBppppBBppK.",
        ".KppBBppppBBppK.",
        "KppppppppppppppK",
        "KpRppKKKKKKppRpK",
        "KpppKBBBBBBKpppK",
        "KpppKBRRRRBKpppK",
        "KppppKKKKKKppppK",
        "KppppppppppppppK",
        "KppppppppppppppK",
        ".KppppppppppppK.",
        ".KpKppKppKppKpK.",
        "..K.KK.KK.KK.K..",
        "................",
    };
    // 1 play most: Little Imp (bat wings)
    public static readonly string[] FormImp = {
        ".......K........K.......",
        "......KDK......KDK......",
        "......KDDKKKKKKDDK......",
        "KK...KVVVVVVVVVVVVK...KK",
        "KDK..KVVVVVVVVVVVVK..KDK",
        "KDDK.KVVYYVVVVYYVVK.KDDK",
        "KDDDKKVVYYVVVVYYVVKKDDDK",
        "KDDDDKVVVVVKKVVVVVKDDDDK",
        ".KDDDKVRVVKWWKVVRVKDDDK.",
        ".KDKDKVVVVVKKVVVVVKDKDK.",
        "..K.KKKVVVVVVVVVVKKK.K..",
        "......KVVKVVVVKVVK......",
        "......KVVKKKKKKVVK......",
        ".......KK......KK.......",
    };
    // 2 sleep most: Clear Ghost (see-through, eyes closed)
    public static readonly string[] FormClear = {
        "..K..........K..",
        ".KgK........KgK.",
        ".KggKKKKKKKKggK.",
        "KggggggggggggggK",
        "KggggggggggggggK",
        "KggKKggggggKKggK",
        "KggggggggggggggK",
        "KggggggKKggggggK",
        "KggggggggggggggK",
        "KggggggggggggggK",
        ".KggggggggggggK.",
        "..KggggggggggK..",
        "...KgggggggggK..",
        "....KgggggKgK...",
        ".....KggK..K....",
        "......KK........",
    };
    // 3 balanced: Little Angel
    public static readonly string[] FormAngel = {
        ".........YYYYYY.........",
        "........Y......Y........",
        ".........YYYYYY.........",
        ".......K........K.......",
        "......KPK......KPK......",
        ".WW...KWWKKKKKKWWK...WW.",
        "WWWW.KWWWWWWWWWWWWK.WWWW",
        "WGWWWKWWWWWWWWWWWWKWWWGW",
        ".WGWWKWWBBWWWWBBWWKWWGW.",
        "..WWWKWWBBWWWWBBWWKWWW..",
        "...WWKWRWWWKKWWWRWKWW...",
        ".....KWWWWWWWWWWWWK.....",
        "......KKWWWWWWWWKK......",
        ".......KWWKWWKWWK.......",
        "........KK.KK.KK........",
    };
    // 4 hidden ending icon: an eye
    public static readonly string[] FormEye = {
        "....KKKKKKKK....",
        "..KKEEEEEEEEKK..",
        ".KEEEEBBBBEEEEK.",
        "KEEEEBBBBBBEEEEK",
        "KEEEEBBEBBBEEEEK",
        ".KEEEEBBBBEEEEK.",
        "..KKEEEEEEEEKK..",
        "....KKKKKKKK....",
    };

    // ---------------- 3x5 FONT ----------------
    static readonly Dictionary<char, string> font = new Dictionary<char, string>
    {
        {'A',"010101111101101"},{'B',"110101110101110"},{'C',"011100100100011"},{'D',"110101101101110"},
        {'E',"111100110100111"},{'F',"111100110100100"},{'G',"011100101101011"},{'H',"101101111101101"},
        {'I',"111010010010111"},{'J',"001001001101010"},{'K',"101101110101101"},{'L',"100100100100111"},
        {'M',"101111111101101"},{'N',"110101101101101"},{'O',"010101101101010"},{'P',"110101110100100"},
        {'Q',"010101101110011"},{'R',"110101110101101"},{'S',"011100010001110"},{'T',"111010010010010"},
        {'U',"101101101101111"},{'V',"101101101101010"},{'W',"101101111111101"},{'X',"101101010101101"},
        {'Y',"101101010010010"},{'Z',"111001010100111"},
        {'0',"111101101101111"},{'1',"010110010010111"},{'2',"110001010100111"},{'3',"110001010001110"},
        {'4',"101101111001001"},{'5',"111100110001110"},{'6',"011100111101111"},{'7',"111001010010010"},
        {'8',"111101111101111"},{'9',"111101111001110"},
        {' ',"000000000000000"},{'.',"000000000000010"},{',',"000000000010100"},{'!',"010010010000010"},
        {'?',"110001010000010"},{'\'',"010010000000000"},{':',"000010000010000"},{'/',"001001010100100"},
        {'-',"000000111000000"},{'(',"001010010010001"},{')',"100010010010100"},{'<',"001010100010001"},
        {'>',"100010001010100"},{'*',"000101010101000"},{'@',"101111111010000"},{'_',"000000000000111"},
    };

    public static string Glyph(char c)
    {
        c = char.ToUpperInvariant(c);
        return font.TryGetValue(c, out var g) ? g : font['?'];
    }
}
