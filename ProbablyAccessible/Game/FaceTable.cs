using System.Collections.Generic;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// Eyes and mouth of every portrait, as drawn. Every customer gets the same facts in the same order and words, so
    /// that having an eye description, or a longer line, never gives anyone away: only what the words say does.
    /// Format: "eye words|mouth word|beside the head"; "-" when the sentence (look_...) already says it.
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
augbmfemale1 dark,narrow,apart|covered|bm
augbmfemale2 dark,narrow,apart_slight|grin|bm
augbmfemale3 hidden,hollow_below|thin
augbmmale1 dark,narrow,apart,hollow|covered
augbmmale2 dark,bloodshot,hollow|covered|bm
augbmmale3 dark,wide,apart|grin|bm
augllfemale1 dark,bloodshot|grin|ll
augllfemale2 blue,wide,hollow|covered|ll
augllfemale3 dark,apart_slight,hollow|thin
augllmale1 dark,bloodshot|grin|ll
augllmale2 grey,wide,narrow,hollow|straight
augllmale3 blue,wide,hollow|thin|ll
augulfemale1 dark,bloodshot,hollow|smile|ul
augulfemale2 dark,wide,hollow|straight|ul
augulfemale3 dark,bloodshot|grin
augulmale1 dark,narrow,apart,hollow|straight|ul
augulmale2 dark,bloodshot|grin
augulmale3 dark,apart_slight|thin|ul
admin dark|straight
blackmailer hidden|straight
cartel_handler dark|straight
case_enjoyer dark|straight
courrier dark|straight
eleanor1 -|straight
eleanor2 -|straight
eleanor3 -|down
eleanor_rev -|straight
eleanor_scav -|straight
femalebm1 dark|covered
femalebm2 dark,half|covered
femalebm3 dark,bags|straight
femalebm4 hidden|down
femalebm5 blue|down
femalechef1 dark,bags|straight
femalechef2 violet|straight
femaleeng1 green|down
femaleeng2 dark|straight
femalefarmer1 dark|down
femalefarmer2 dark|straight
femalelower1 blue|down
femalelower2 blue,half|covered
femalelower3 dark|straight
femalelower4 dark|straight
femalelower5 dark|straight
femalelower6 blue|straight
femalelower7 dark|straight
femalelower8 dark|straight
femalelower9 dark|straight
femalelower10 -|straight
femalelower11 dark|straight
femalelower12 violet|covered
femalelower13 blue|straight
femalelower14 dark|down
femalemed1 dark|covered
femalemed2 teal,bags|down
femalemerc1 dark|down
femalemerc2 dark,half|covered
femalemerc3 blue|straight
femalemerc4 amber,one|down
femalerev1 dark,half|straight
femalerev2 dark|straight
femalerev3 dark|straight
femalerev4 dark|down
femalerev5 dark|down
femalerev6 green,one|straight
femalerev7 violet|straight
femalescav1 dark,half|straight
femalescav2 dark|straight
femalescav3 dark|straight
femalescav4 -|down
femalescav5 dark|straight
femalescav6 dark|straight
femalescav7 dark|down
femalescav8 dark,one|straight
femalescav9 dark|straight
femalescav10 dark|straight
femalescav11 dark|straight
femalescav12 blue|down
femalescav13 dark|straight
femalescav14 dark|straight
femalesci1 dark,bags|straight
femalesci2 dark|straight
femalesec1 dark|down
femalesec2 dark|down
femalesec3 blue|straight
femalesec4 dark|straight
femalesec5 dark|straight
femaleseccorpo1 dark|straight
femaleseccorpo2 -|down
femalesecoff1 hidden|down
femalesecoff2 dark|down
femaleupper1 dark,bags|smile
femaleupper2 dark|straight
femaleupper3 teal|straight
femaleupper4 dark|straight
femaleupper5 dark|smile
femaleupper6 dark|straight
femaleupper7 dark|straight
femaleupper8 dark|straight
femaleupper9 dark|straight
femaleupper10 dark|straight
femaleupper11 dark|straight
femaleupper12 dark|smile
femaleupper13 dark,one|straight
george dark|-
grandpa_cheng dark,bags|-
greytide dark|covered
inventor hidden|straight
joe green,one|-
landlord dark|down
lou_sec blue|smile
malebm1 green|covered
malebm2 dark|covered
malebm3 dark|covered
malebm4 dark|straight
malebm5 dark|down
malebm6 dark|covered
malechef1 dark,bags|straight
malechef2 -|straight
malechef3 dark|straight
maleeng1 green|straight
maleeng2 dark,bags|straight
maleeng3 dark|straight
maleeng4 dark,bags|straight
maleeng5 dark,one|straight
maleeng6 dark|covered
malefarmer1 dark,bags|straight
malefarmer2 dark|straight
malefarmer3 dark|straight
malefarmer4 dark|covered
malelower1 dark,bags|straight
malelower2 grey|straight
malelower3 dark|straight
malelower4 hidden|straight
malelower5 blue|straight
malelower6 dark|down
malelower7 dark|straight
malelower8 dark|straight
malelower9 dark|smile
malelower10 -|down
malelower11 dark,one|straight
malemed1 dark|covered
malemed2 dark|covered
malemerc1 dark|straight
malemerc2 dark,one|straight
malemerc3 dark|straight
malemerc4 amber|straight
malerev1 dark|down
malerev2 green|straight
malerev3 dark|straight
malerev4 dark,bags|straight
malescav1 dark,bags|straight
malescav2 dark,one|straight
malescav3 dark|straight
malescav4 green|straight
malescav5 dark|straight
malescav6 dark|straight
malescav7 dark|covered
malescav8 dark|covered
malescav9 dark|straight
malescav10 dark|covered
malescav11 dark|-
malescav12 dark|straight
malescav13 dark|straight
miner1 dark,bags|straight
miner2 dark,one|straight
malesci1 hidden|straight
malesci2 dark|straight
malesec1 dark|straight
malesec2 dark|straight
malesec3 dark|straight
malesec4 dark|straight
malesec5 hidden|down
malesec6 hidden|straight
maleseccorpo1 hidden|straight
maleseccorpo2 dark,bags|straight
malesecoff1 dark|straight
malesecoff2 dark|straight
malesecoff3 -|straight
maleupper1 dark,bags|straight
maleupper2 green|straight
maleupper3 dark|smile
maleupper4 dark|straight
maleupper5 -|straight
maleupper6 dark,bags|straight
maleupper7 dark|straight
maleupper8 -|straight
maleupper9 dark|-
mentor hidden|covered
merchant hidden|straight
nellis dark|-
officer_lun hidden|straight
retired_aquafarmer dark|straight
retired_chemist violet|covered
retired_farmer green|straight
sawyer hidden|straight
sec hidden|straight
sec1 hidden|straight
sec2 hidden|straight
sec3 hidden|straight
sec4 hidden|straight
sec5 hidden|straight
sec6 hidden|straight
serpico dark|straight
serpico_rev dark|straight
serpico_scav dark|straight
shadymerchant dark|straight
spy dark|straight
trailer_rev1 -|straight
trailer_rev2 dark|straight
trailer_scav1 dark,half|straight
waffle_enjoyer dark|straight
wanted1 blue,one|straight
wanted2 redbrown|down
wanted3 dark|down
wanted4 dark|straight
wanted5 blue|smile
wanted6 dark|straight
wanted7 grey,half|straight
wanted8 dark|straight
wanted9 green|straight
poster_wanted1 one|straight
poster_wanted2 -|down
poster_wanted3 -|down
poster_wanted4 -|straight
poster_wanted5 -|smile
poster_wanted6 -|straight
poster_wanted7 half|straight
poster_wanted8 -|straight
poster_wanted9 -|straight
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
