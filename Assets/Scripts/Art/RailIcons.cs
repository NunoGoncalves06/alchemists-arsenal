using System.Collections.Generic;
using UnityEngine;

namespace AlchemistsArsenal.Art
{
    /// <summary>The bench marks of the morning rail, the title menu marks and the clock flame, drawn pixel by pixel.</summary>
    public static class RailIcons
    {
        private const int Up = 5;   // upscaled then filtered, so art pixels stay even at any size

        private static readonly Dictionary<string, Sprite> Cache = new();

        private static readonly Dictionary<char, Color32> Palette = new()
        {
            { 'a', new Color32(26, 15, 10, 255) },
            { 'b', new Color32(95, 104, 115, 255) },
            { 'c', new Color32(224, 169, 60, 255) },
            { 'd', new Color32(255, 223, 138, 255) },
            { 'e', new Color32(154, 106, 36, 255) },
            { 'f', new Color32(185, 130, 80, 255) },
            { 'g', new Color32(232, 194, 90, 255) },
            { 'h', new Color32(169, 220, 240, 255) },
            { 'i', new Color32(141, 90, 49, 255) },
            { 'j', new Color32(79, 147, 196, 255) },
            { 'k', new Color32(90, 55, 29, 255) },
            { 'l', new Color32(185, 179, 166, 255) },
            { 'm', new Color32(168, 71, 47, 255) },
            { 'n', new Color32(111, 44, 31, 255) },
            { 'o', new Color32(255, 138, 42, 255) },
            { 'p', new Color32(255, 215, 90, 255) },
            { 'q', new Color32(99, 168, 60, 255) },
            { 'r', new Color32(166, 220, 106, 255) },
            { 's', new Color32(211, 218, 224, 255) },
            { 't', new Color32(154, 163, 173, 255) },
            { 'u', new Color32(127, 208, 74, 255) },
            { 'v', new Color32(122, 115, 144, 255) },
            { 'w', new Color32(74, 70, 88, 255) },
            { 'x', new Color32(216, 69, 47, 255) },
            { 'y', new Color32(192, 138, 82, 255) },
            { 'z', new Color32(207, 232, 242, 255) },
            { 'A', new Color32(142, 42, 30, 255) },
            { 'B', new Color32(239, 220, 174, 255) },
        };

        public static Sprite Counter() => Bake("Counter", new[]
        {
            "......................",
            "......................",
            "...aaaaaaaa...........",
            "..abbbbbbbba..........",
            "..abaaaaaaba..........",
            "..abaa....abaaa.......",
            "..ababa..accccca...a..",
            "..abba..acdccccca.ada.",
            "...aa...acdcccccaada..",
            ".......accdccccecaa...",
            "...a...acdccccceca....",
            "..ada..acdccccceca....",
            "...ada.acdccccceca....",
            "....a..acdccccceca....",
            "...aa.accccccccecca...",
            "..addaaccccccccccca...",
            "...aaaceeeeeeeeeeeca..",
            "......aaaaaadaaaaaa...",
            "..........addda.......",
            "...........ada........",
            "............a.........",
            "......................",
        });

        public static Sprite Steep() => Bake("Steep", new[]
        {
            "......................",
            "...............aaa....",
            ".............aafgga...",
            "............aggfgga...",
            "............aggaaa....",
            "............aafgga....",
            "......a....aggagga....",
            ".....aha...aggaaa.....",
            "....ahhha...afgga.....",
            "...aaaaaaaaafgggaaa...",
            "..afffffffffgffffffa..",
            "..aiijjhhhjgjjjjjiia..",
            "..aiiijjjjjjjjjjiiia..",
            "...aiiikiiikiikiiia...",
            "...aiiikiiikiikiiia...",
            "...abbbbbbbbbbbbbba...",
            "...aiiikiiikiikiiia...",
            "....aiikiiikiikiia....",
            "....aiikiiikiikiia....",
            "....aiiiiiiiiiiiia....",
            ".....aaaaaaaaaaaa.....",
            "......................",
        });

        public static Sprite Kiln() => Bake("Kiln", new[]
        {
            "................aa....",
            ".............aaalla...",
            "............alllaa....",
            ".............aaaaa....",
            "........aaaaammmmma...",
            ".......ammmmmmnnna....",
            ".....aammmmmmmmnna....",
            "....ammmmmmmmmmmma....",
            "....ammmmmnmmmmmma....",
            "...ammmmmmnmmmmmmma...",
            "..amnnnnnnnnnnnnnnma..",
            "..ammmmnmmmmmnmmmmma..",
            "..ammmmnmaaaanmmmmma..",
            "..amnnnnaaaoaannnnma..",
            "..ammnmaaaaoaaamnmma..",
            "..ammnmaaoaoaoamnmma..",
            "..amnnnaaoopooannnma..",
            "..ammmmaaoopooanmmma..",
            "..ammmmaoopoooanmmma..",
            "..ammmmaoopoooammmma..",
            "...aaaaaaaaaaaaaaaa...",
            "......................",
        });

        public static Sprite Prep() => Bake("Prep", new[]
        {
            "................aaa...",
            "...............aiiia..",
            "..............aiiiiia.",
            "..a...........aiiiiia.",
            ".aqaaaaa.....afiiiiia.",
            ".aqrqqqqa...afffiiia..",
            "..aqrqqqa...affffaa...",
            "..aqqrrqqa.affffa.....",
            "...aqqqrqaafffffa.....",
            "...aqqqqrqaffffaaa....",
            "..asssssssssssssssa...",
            "..atsttttttttttttta...",
            "...atstttttttttbta....",
            "...atstttttttttbta....",
            "...attstttttttbtta....",
            "...attstttttttbtta....",
            "....attstttttbtta.....",
            "....attstttttbttta....",
            ".....aatttttttaaa.....",
            ".....abbbbbbbbba......",
            "......aaaaaaaaa.......",
            "......................",
        });

        public static Sprite Cauldron() => Bake("Cauldron", new[]
        {
            ".........aaaa.a.......",
            "........addddada......",
            ".......adaaaaddda.....",
            "......ada....addda....",
            ".....ada..a.addddda...",
            ".....aua.auaadaaaa....",
            ".....aauaauuaaaua.....",
            "...aauuuuuuuuuuuuaa...",
            "..avvvvvvvvvvvvvvvva..",
            "..avvvvvvvvvvvvvvvva..",
            "...awwwwwwwwwwwuwwa...",
            "..awwwwwwwwwwwwuwwwa..",
            "..awwwwwwwwwwwwuwwwa..",
            "..awwvwwwwwwwwwwwwwa..",
            "..awwvwwwwwwwwwwwwwa..",
            "...awvwwwwwwwwwwwwa...",
            "....awvvwwwwwwwwwa....",
            ".....awwvwwwwwwwa.....",
            "....awwawwwwwwawwa....",
            "....awwaaawwaaawwa....",
            "....awwa.awwa.awwa....",
            ".....aa...aa...aa.....",
        });

        public static Sprite Bottling() => Bake("Bottling", new[]
        {
            "..........a...........",
            ".........axa..........",
            "........axxxa.........",
            "........axxxa...aaaaa.",
            ".......axxxxxa.afffffa",
            "........axxxa..ayyyyya",
            ".......aaaaaaa..ayyya.",
            "......asssssssa.ayyya.",
            ".......azzzzza..ayyya.",
            "......aazzzzzaa..aaa..",
            ".....azzzzzzzzza......",
            "....azzzzzzzzzzza.....",
            "....azszzzzzzzzza.....",
            "...azzszzzzzzzzzza....",
            "...azxsxxxxxxxxxza....",
            "...azxsxxxxxxxxxza....",
            "...azxxAxxxxxxxxza....",
            "....azxxAxxxxxxza.....",
            "....azzxxAxxxxzza.....",
            ".....azzxxxxxzza......",
            "......aazzzzzaa.......",
            "........aaaaa.........",
        });

        public static Sprite Delivery() => Bake("Delivery", new[]
        {
            "......................",
            ".........aaaaaa.......",
            ".......aakkkyyya......",
            "......akkaaayyya......",
            ".....akaa..azzzka.....",
            "....aka....azzzaka....",
            "....aka....azzzaka....",
            "...aka.....azxzaaka...",
            "...akaaaaaaazxzaaka...",
            "..affffffffffffffffa..",
            "..affffffffffffffffa..",
            "..aiffffffffffffffia..",
            "..aiffffffffffffffia..",
            "..aifffffccccffffffa..",
            ".aiiiiiffckkcffiiiiia.",
            ".aiiiiiiicccciiiiiiia.",
            ".aiiiiiiicccciiiiiiia.",
            ".aiiiiiiiiiiiiiiiiiia.",
            ".aiiiBiBiBiBiBiBiiiia.",
            "..aaiiiiiiiiiiiiiiaa..",
            "....aaaaaaaaaaaaaa....",
            "......................",
        });

        public static Sprite NewGame() => Bake("NewGame", new[]
        {
            "......................",
            "....aaaa..............",
            "...addddaaaa..a.......",
            "..acccccccxxaaBaaaaa..",
            "..accaaaccaaxxBBBBBBa.",
            ".acca...accaaaBABBBBa.",
            ".acca...accaaBBBBBBBa.",
            ".acca...accaaBBBBBBa..",
            "..accaaacdcaaBBBBBBa..",
            "..acccccccdcaaaaaaBa..",
            "...aaccccccdca....a...",
            ".....aaaacccdca.......",
            ".........acccdca......",
            "..........acccdca.....",
            "...........aeccdca....",
            "..........aeacccdca...",
            "...........a.acccdca..",
            "............accccccca.",
            "...........acccaccca..",
            "............aca.aca...",
            ".............a.aeea...",
            "................aa....",
        });

        public static Sprite Settings() => Bake("Settings", new[]
        {
            "......................",
            "........aaaaaa........",
            "......aaoooooxaa......",
            ".....aooxxxxxxxxa.....",
            "....aoxxxxAAxxxxxa....",
            "...aoxxxxaAAaxxxxxa...",
            "..aoxxxaaaAAaaaxxxxa..",
            "..aoxxa..aAAa..axxxa..",
            ".aoxxxa..atta..axxxxa.",
            ".aoxxaaaastttaaaaxxxa.",
            ".axxAAAAttbbttAAAAxxa.",
            ".axxAAAAttbbttAAAAxxa.",
            ".axxxaaaattttaaaaxxxa.",
            ".axxxxa..atta..axxxxa.",
            "..axxxa..aAAa..axxxa..",
            "..axxxxaaaAAaaaxxxxa..",
            "...axxxxxaAAaxxxxxa...",
            "....axxxxxAAxxxxxa....",
            ".....axxxxxxxxxxa.....",
            "......aaxxxxxxaa......",
            "........aaaaaa........",
            "......................",
        });

        public static Sprite Credits() => Bake("Credits", new[]
        {
            "...................a..",
            "................aaaBa.",
            "...............aBBeBa.",
            ".............aaBBeBa..",
            "............aBBBeBBa..",
            "...........aBaBeBBBa..",
            "...........aBBBeBBa...",
            "..........aBBBeBBa....",
            "..........aBBeBBBa....",
            ".........aBBeBaBa.....",
            ".........aBeBBBa......",
            "......aaaBeBBaa.......",
            ".....abbbbbba.........",
            ".....abbbbbba.........",
            "....awwwwwwwwa........",
            "...awvwwwwwwwwa.......",
            "...awvwwwwwwwwa.......",
            "..awwvwwwwwwwwwa.a....",
            "..awwvwwwwwwwwwaawa...",
            "..awwwwwwwwwwwwawwa...",
            "...aaaaaaaaaaaa.aa....",
            "......................",
        });

        public static Sprite Quit() => Bake("Quit", new[]
        {
            "...........a..........",
            "..........ala.a.......",
            "...........alala......",
            "...........alala......",
            "..........alala.......",
            ".........ala.a........",
            ".........ala..........",
            "..........ala.........",
            ".........aka..........",
            "........aakaa.........",
            ".......aBBBBBa........",
            "......aBBBBByBa.......",
            "......aBBBBByBa...a...",
            "......aBBBBByBa..aca..",
            "......aBBBBByBa...aca.",
            "......aBBBBByBa....aca",
            "....aaaBBBBByBaaa..aca",
            "...addddddddddddda.aca",
            "...acccccccccccccaaca.",
            "....aaaeeeeeeeaaaaca..",
            "......aeeeeeeea...a...",
            ".......aaaaaaa........",
        });

        public static Sprite Flame() => Bake("Flame", new[]
        {
            "...o....",
            "...oo...",
            "..ooo...",
            "..oooo..",
            "..opoo..",
            ".oopooo.",
            ".opppoo.",
            ".opppoo.",
            "..oppo..",
            "..oooo..",
            "........",
        });

        private static Sprite Bake(string name, string[] rows)
        {
            if (Cache.TryGetValue(name, out Sprite s) && s != null) return s;
            if (Look.On && Look.Sprite("rail_" + name) is Sprite own) return Cache[name] = own;
            int w = rows[0].Length * Up, h = rows.Length * Up;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char c = rows[rows.Length - 1 - y / Up][x / Up];
                    if (Palette.TryGetValue(c, out Color32 col)) px[y * w + x] = col;
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "rail_" + name };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Cache[name] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
