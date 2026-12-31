using System.Collections.Generic;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// Eyes, mouth and side of the head of every portrait, as drawn. Every customer gets the same facts in the same order and
    /// words, so that having a line, or a longer one, never gives anyone away: only what the words say does.
    /// Format: "eye words|mouth word|side words"; "-" for eyes or mouth when the sentence (look_...) already says it. The side
    /// is never left out: "none" (nothing there) and "hidden" (hair or a hood covers it) are said like anything else.
    /// One word per colour in the drawing: iris 5f6868 is grey, 355271 blue, a96847 amber. Skin in the sentences: be9d86 and
    /// c5ac96 light, b68b74 and bb8a65 tan (medium on the posters), a4715d and 8f6b5a brown (darker), 8a5c54 and 6a454c dark.
    /// Words are the Lang keys eye_..., mouth_... and side_...
    /// The poster_ rows are the wanted list's pictures: grey, so no eye colours, but the same mouth words as at the counter.
    /// The augmented portraits are edited copies of ordinary ones: they use their twin's sentence (Twin) and differ
    /// here only, exactly where the drawing differs.
    /// </summary>
    internal static class FaceTable
    {
        public static readonly Dictionary<string, string> Twin = new Dictionary<string, string>
        {
            ["augbmfemale1"] = "femalemerc2", ["augbmfemale2"] = "femalebm3", ["augbmfemale3"] = "femalebm4",
            ["augbmmale1"] = "malebm2", ["augbmmale2"] = "malebm3", ["augbmmale3"] = "malebm4",
            ["augllfemale1"] = "femalelower1", ["augllfemale2"] = "femalelower2", ["augllfemale3"] = "femalelower3",
            ["augllmale1"] = "malelower1", ["augllmale2"] = "malelower2", ["augllmale3"] = "malelower5",
            ["augulfemale1"] = "femaleupper1", ["augulfemale2"] = "femaleupper2", ["augulfemale3"] = "femaleupper4",
            ["augulmale1"] = "maleupper1", ["augulmale2"] = "maleupper3", ["augulmale3"] = "maleupper6",
        };

        private const string Table = @"
augbmfemale1 dark,narrow,apart,hollow|covered|bead,bm
augbmfemale2 blue,half,bags,narrow,apart_slight|grin|headset,bm
augbmfemale3 hidden,hollow_below|thin|none
augbmmale1 dark,narrow,apart,hollow|covered|none
augbmmale2 dark,bloodshot,hollow|covered|strap,bm
augbmmale3 dark,wide,apart|grin|bm
augllfemale1 dark,bloodshot|grin|ll
augllfemale2 blue,wide,hollow|covered|ll
augllfemale3 dark,apart_slight,hollow|thin|hidden
augllmale1 dark,bags,bloodshot|grin|strap,ll
augllmale2 grey,wide,narrow,hollow|straight|none
augllmale3 blue,wide,hollow|thin|ll
augulfemale1 dark,bloodshot,hollow|thin|leaf,ul
augulfemale2 dark,wide,hollow|straight|ul
augulfemale3 dark,bloodshot|grin|silverleaf
augulmale1 dark,narrow,apart,hollow|smile|ul
augulmale2 dark,bloodshot|grin|hidden
augulmale3 grey,bags,narrow,apart_slight|thin|ul
admin dark|straight|headset
blackmailer hidden|smile|hidden
cartel_handler redbrown|straight|none
case_enjoyer grey|straight|none
courrier dark|straight|none
eleanor1 -|straight|earrings
eleanor2 -|straight|none
eleanor3 -|down|none
eleanor_rev -|straight|none
eleanor_scav -|straight|none
femalebm1 dark|covered|hidden
femalebm2 dark,half|covered|bead
femalebm3 blue,half,bags|straight|headset
femalebm4 hidden|down|none
femalebm5 blue|down|none
femalechef1 dark|straight|none
femalechef2 violet|straight|none
femaleeng1 green|straight|headset
femaleeng2 dark|straight|hidden
femalefarmer1 dark|down|none
femalefarmer2 dark|straight|none
femalelower1 blue|down|none
femalelower2 blue,half,bags|covered|none
femalelower3 dark|straight|hidden
femalelower4 dark|straight|none
femalelower5 amber,half,bags|straight|strap
femalelower6 teal|down|none
femalelower7 dark|straight|headphones,clip
femalelower8 dark|straight|none
femalelower9 dark|smile|hidden
femalelower10 -|smile|none
femalelower11 dark|straight|none
femalelower12 violet|covered|none
femalelower13 dark|straight|none
femalelower14 dark|down|none
femalemed1 dark|covered|strap
femalemed2 teal,bags|down|earring
femalemerc1 dark|down|headset
femalemerc2 dark,half|covered|bead
femalemerc3 dark|straight|none
femalemerc4 amber,one|down|goldstud
femalerev1 grey,half|straight|none
femalerev2 grey|straight|none
femalerev3 dark|straight|strap
femalerev4 dark|down|none
femalerev5 dark|down|none
femalerev6 green,one|down|strap
femalerev7 violet|straight|none
femalescav1 dark,half|straight|none
femalescav2 dark,half|straight|none
femalescav3 dark|straight|none
femalescav4 -|down|none
femalescav5 blue,half,bags|straight|hidden
femalescav6 dark|straight|strap
femalescav7 dark|down|strap
femalescav8 blue,half,one|straight|hidden
femalescav9 dark|straight|hidden
femalescav10 dark|straight|none
femalescav11 dark|down|none
femalescav12 blue|down|none
femalescav13 dark|straight|hidden
femalescav14 dark|straight|none
femalesci1 dark|straight|none
femalesci2 dark|straight|none
femalesec1 dark|down|none
femalesec2 dark|down|none
femalesec3 blue,half,bags|straight|none
femalesec4 dark|straight|none
femalesec5 grey|straight|none
femaleseccorpo1 blue,half,bags|straight|none
femaleseccorpo2 -|down|none
femalesecoff1 hidden|down|none
femalesecoff2 dark,half|down|none
femaleupper1 dark,bags|smile|leaf
femaleupper2 dark|straight|none
femaleupper3 teal|straight|clip
femaleupper4 dark|straight|silverleaf
femaleupper5 grey|smile|none
femaleupper6 dark|down|none
femaleupper7 dark|down|leaf
femaleupper8 dark|straight|none
femaleupper9 teal|straight|goldclip
femaleupper10 dark|straight|leaf
femaleupper11 grey|straight|earrings
femaleupper12 dark|smile|none
femaleupper13 dark,one|straight|headset
george dark|-|none
georgio_santa dark,bags|smile|none
georgio_space dark,bags|smile|none
grandpa_cheng dark,bags|-|none
greytide dark|covered|hidden
inventor hidden|straight|none
joe green,one|-|none
landlord dark|down|none
lou_sec blue|smile|none
malebm1 green|covered|none
malebm2 dark|covered|none
malebm3 dark|covered|strap
malebm4 dark|straight|none
malebm5 amber|down|none
malebm6 dark|covered|none
malechef1 dark|straight|none
malechef2 -|straight|none
malechef3 dark|smile|none
maleeng1 green|straight|strap
maleeng2 grey,bags|straight|none
maleeng3 dark|straight|none
maleeng4 dark,bags|straight|none
maleeng5 dark,one|straight|strap
maleeng6 grey|covered|none
malefarmer1 grey,bags|straight|none
malefarmer2 grey|straight|none
malefarmer3 dark|straight|none
malefarmer4 dark|covered|none
malelower1 dark,bags|straight|strap
malelower2 grey,bags|straight|none
malelower3 dark|straight|none
malelower4 hidden|straight|none
malelower5 blue|straight|none
malelower6 teal|down|hidden
malelower7 dark|straight|earrings
malelower8 grey|straight|none
malelower9 dark|smile|none
malelower10 -|down|none
malelower11 redbrown,one|straight|strap
malemed1 grey|covered|none
malemed2 dark|covered|none
malemerc1 dark|straight|none
malemerc2 dark,one|straight|strap
malemerc3 dark|down|none
malemerc4 amber|straight|none
malerev1 grey,bags|down|none
malerev2 green|straight|none
malerev3 dark|straight|none
malerev4 grey,bags|straight|none
malescav1 dark,bags|straight|none
malescav2 dark,one|straight|none
malescav3 dark|straight|none
malescav4 green|straight|none
malescav5 dark|straight|none
malescav6 dark|straight|none
malescav7 dark|covered|hidden
malescav8 dark|covered|none
malescav9 dark|straight|none
malescav10 dark|covered|hidden
malescav11 dark,bags|-|none
malescav12 dark|straight|none
malescav13 dark|smile|none
miner1 dark,bags|straight|none
miner2 dark,one|straight|none
malesci1 hidden|straight|none
malesci2 grey|straight|none
malesec1 dark,bags|straight|headset
malesec2 dark|straight|none
malesec3 dark|straight|none
malesec4 dark|straight|none
malesec5 hidden|down|none
malesec6 hidden|straight|none
maleseccorpo1 hidden|straight|none
maleseccorpo2 grey,bags|straight|none
malesecoff1 dark,bags|straight|hidden
malesecoff2 dark|straight|none
malesecoff3 -|straight|none
maleupper1 dark|smile|none
maleupper2 green|down|none
maleupper3 dark|smile|hidden
maleupper4 dark|straight|earrings
maleupper5 -|straight|none
maleupper6 grey,bags|straight|none
maleupper7 dark,bags|straight|none
maleupper8 -|straight|hidden
maleupper9 dark|-|none
mentor hidden|covered|hidden
merchant hidden|smile|none
nellis dark|-|none
officer_lun hidden|straight|headset
retired_aquafarmer dark|straight|none
retired_chemist violet|covered|none
retired_farmer green|straight|none
sawyer hidden|straight|earrings
sec hidden|straight|headset
sec1 hidden|straight|headset
sec2 hidden|straight|headset
sec3 hidden|straight|headset
sec4 hidden|straight|headset
sec5 hidden|straight|headset
sec6 hidden|straight|headset
serpico dark|straight|none
serpico_rev dark|straight|none
serpico_scav dark|straight|hidden
shadymerchant green,bags|straight|none
spy grey|down|hidden
trailer_rev1 -|straight|none
trailer_rev2 dark|straight|none
trailer_scav1 dark,half|straight|none
waffle_enjoyer dark|down|hidden
wanted1 blue,one|straight|strap
wanted2 redbrown|down|none
wanted3 dark|down|none
wanted4 dark|straight|earpiece
wanted5 blue|smile|none
wanted6 dark|straight|none
wanted7 dark,half|straight|earring
wanted8 dark|straight|none
wanted9 green|straight|none
poster_wanted1 one|straight|strap
poster_wanted2 -|down|none
poster_wanted3 -|down|none
poster_wanted4 -|straight|earpiece
poster_wanted5 -|smile|none
poster_wanted6 -|straight|none
poster_wanted7 half|straight|earring
poster_wanted8 -|straight|none
poster_wanted9 -|straight|none
";

        private static Dictionary<string, string> _rows;

        public static string Row(string key)
        {
            if (_rows == null)
            {
                _rows = new Dictionary<string, string>();
                foreach (var line in Table.Split('\n'))
                {
                    var t = line.Trim();
                    int sp = t.IndexOf(' ');
                    if (sp > 0) _rows[t.Substring(0, sp)] = t.Substring(sp + 1);
                }
            }
            return _rows.TryGetValue(key, out var r) ? r : null;
        }
    }
}
