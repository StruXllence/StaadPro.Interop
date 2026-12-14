using System.ComponentModel;

namespace StaadPro.Interop.Enums.SteelDesignCommands
{
    /// <summary>Bentley OpenSTAAD steel-design code identifiers.</summary>
    public enum StaadSteelDesignCode
    {
        /// <summary>Identifies AASHTO ASD in the STAAD.Pro steel design command catalog.</summary>
        [Description("AASHTO ASD")] AashtoAsd = 1001,
        /// <summary>Identifies AISC ASD in the STAAD.Pro steel design command catalog.</summary>
        [Description("AISC ASD")] AiscAsd = 1002,
        /// <summary>Identifies AS 4100-1998 in the STAAD.Pro steel design command catalog.</summary>
        [Description("AS 4100-1998")] As4100_1998 = 1003,
        /// <summary>Identifies BS 5950-1:2000 in the STAAD.Pro steel design command catalog.</summary>
        [Description("BS 5950-1:2000")] Bs5950Part1_2000 = 1004,
        /// <summary>Identifies BS 5400:Part 3:1982 in the STAAD.Pro steel design command catalog.</summary>
        [Description("BS 5400:Part 3:1982")] Bs5400Part3_1982 = 1005,
        /// <summary>Identifies CAN/CSA-S16-01 in the STAAD.Pro steel design command catalog.</summary>
        [Description("CAN/CSA-S16-01")] CanCsaS16_01 = 1006,
        /// <summary>Identifies French CM66 1977 in the STAAD.Pro steel design command catalog.</summary>
        [Description("French CM66 1977")] FrenchCm66_1977 = 1007,
        /// <summary>Identifies DIN 18 800 Part 1 in the STAAD.Pro steel design command catalog.</summary>
        [Description("DIN 18 800 Part 1")] Din18800Part1 = 1008,
        /// <summary>Identifies IS 800 1984, ASD in the STAAD.Pro steel design command catalog.</summary>
        [Description("IS 800 1984, ASD")] Is800_1984Asd = 1009,
        /// <summary>Identifies Japan AIJ 2002 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Japan AIJ 2002")] JapanAij2002 = 1010,
        /// <summary>Identifies AISC LRFD in the STAAD.Pro steel design command catalog.</summary>
        [Description("AISC LRFD")] AiscLrfd = 1011,
        /// <summary>Identifies Norway NS 3472 2001 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Norway NS 3472 2001")] NorwayNs3472_2001 = 1012,
        /// <summary>Identifies Norway NPD 1993 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Norway NPD 1993")] NorwayNpd1993 = 1014,
        /// <summary>Identifies API 2A-WSD in the STAAD.Pro steel design command catalog.</summary>
        [Description("API 2A-WSD")] Api2AWsd = 1016,
        /// <summary>Identifies ASCE 10-97 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ASCE 10-97")] Asce10_97 = 1020,
        /// <summary>Identifies Russia SNiP 2.23-81* 1990 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Russia SNiP 2.23-81* 1990")] RussiaSnip2_23_81_1990 = 1025,
        /// <summary>Identifies Canada S136-94 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Canada S136-94")] CanadaS136_94 = 1027,
        /// <summary>Identifies IS 801 1975 in the STAAD.Pro steel design command catalog.</summary>
        [Description("IS 801 1975")] Is801_1975 = 1028,
        /// <summary>Identifies IS 802 1995 in the STAAD.Pro steel design command catalog.</summary>
        [Description("IS 802 1995")] Is802_1995 = 1029,
        /// <summary>Identifies Mexico NTC 1987 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Mexico NTC 1987")] MexicoNtc1987 = 1030,
        /// <summary>Identifies IS 800 2007, LSD in the STAAD.Pro steel design command catalog.</summary>
        [Description("IS 800 2007, LSD")] Is800_2007Lsd = 1032,
        /// <summary>Identifies BS 5950-5:1998 in the STAAD.Pro steel design command catalog.</summary>
        [Description("BS 5950-5:1998")] Bs5950Part5_1998 = 1033,
        /// <summary>Identifies South Africa SANS 10162-1:2011 in the STAAD.Pro steel design command catalog.</summary>
        [Description("South Africa SANS 10162-1:2011")] Sans10162Part1_2011 = 1034,
        /// <summary>Identifies AASHTO LRFD in the STAAD.Pro steel design command catalog.</summary>
        [Description("AASHTO LRFD")] AashtoLrfd = 1044,
        /// <summary>Identifies ANSI/AISC 360-05 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ANSI/AISC 360-05")] Aisc360_05 = 1045,
        /// <summary>Identifies ASME NF 3000 1989 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ASME NF 3000 1989")] AsmeNf3000_1989 = 1046,
        /// <summary>Identifies ASME NF 3000 1998 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ASME NF 3000 1998")] AsmeNf3000_1998 = 1047,
        /// <summary>Identifies ASME NF 3000 1974 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ASME NF 3000 1974")] AsmeNf3000_1974 = 1048,
        /// <summary>Identifies ASME NF 3000 1977 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ASME NF 3000 1977")] AsmeNf3000_1977 = 1049,
        /// <summary>Identifies Norway NORSOK N-004 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Norway NORSOK N-004")] NorwayNorsokN004 = 1050,
        /// <summary>Identifies ASME NF 3000 2004 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ASME NF 3000 2004")] AsmeNf3000_2004 = 1051,
        /// <summary>Identifies IS 800 2007, WSD in the STAAD.Pro steel design command catalog.</summary>
        [Description("IS 800 2007, WSD")] Is800_2007Wsd = 1052,
        /// <summary>Identifies ASME NF 3000 2001 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ASME NF 3000 2001")] AsmeNf3000_2001 = 1053,
        /// <summary>Identifies ASCE 52 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ASCE 52")] Asce52 = 1060,
        /// <summary>Identifies ANSI/AISC 360-10 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ANSI/AISC 360-10")] Aisc360_10 = 1061,
        /// <summary>Identifies Canadian S16-09 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Canadian S16-09")] CanadianS16_09 = 1062,
        /// <summary>Identifies Russia SP 16.13330.2011 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Russia SP 16.13330.2011")] RussiaSp16_13330_2011 = 1063,
        /// <summary>Identifies South Africa SANS 10162-1:1993 in the STAAD.Pro steel design command catalog.</summary>
        [Description("South Africa SANS 10162-1:1993")] Sans10162Part1_1993 = 1064,
        /// <summary>Identifies Canadian S16-14 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Canadian S16-14")] CanadianS16_14 = 1065,
        /// <summary>Identifies NZS 3404:1997 in the STAAD.Pro steel design command catalog.</summary>
        [Description("NZS 3404:1997")] Nzs3404_1997 = 1066,
        /// <summary>Identifies ANSI/AISC 360-16 in the STAAD.Pro steel design command catalog.</summary>
        [Description("ANSI/AISC 360-16")] Aisc360_16 = 1067,
        /// <summary>Identifies AISI S100 2016 in the STAAD.Pro steel design command catalog.</summary>
        [Description("AISI S100 2016")] AisiS100_2016 = 1068,
        /// <summary>Identifies Canadian S16-19 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Canadian S16-19")] CanadianS16_19 = 1069,
        /// <summary>Identifies AISC Castellated in the STAAD.Pro steel design command catalog.</summary>
        [Description("AISC Castellated")] AiscCastellated = 1102,
        /// <summary>Identifies AISC N690 1994 in the STAAD.Pro steel design command catalog.</summary>
        [Description("AISC N690 1994")] AiscN690_1994 = 1202,
        /// <summary>Identifies AISC N690 1984 in the STAAD.Pro steel design command catalog.</summary>
        [Description("AISC N690 1984")] AiscN690_1984 = 1204,
        /// <summary>Identifies Japan AIJ 2005 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Japan AIJ 2005")] JapanAij2005 = 1210,
        /// <summary>Identifies BS EN 1993-1-1:2005 in the STAAD.Pro steel design command catalog.</summary>
        [Description("BS EN 1993-1-1:2005")] BsEn1993Part1_1_2005 = 1220,
        /// <summary>Identifies Russia SP 16.13330.2017 in the STAAD.Pro steel design command catalog.</summary>
        [Description("Russia SP 16.13330.2017")] RussiaSp16_13330_2017 = 1221
    }
}
