using System;
using System.Collections.Generic;

namespace BioChemBitCodec.Core
{
    /// <summary>
    /// Eight trigrams (八卦) encoded bottom-to-top: bit 0 = bottom line, bit 1 = middle, bit 2 = top.
    /// 0 = Yin (陰), 1 = Yang (陽).
    /// </summary>
    public enum Trigram : byte
    {
        Kun = 0b000,   // ☷ 坤 Earth [0,0,0]
        Zhen = 0b001,  // ☳ 震 Thunder [1,0,0]
        Kan = 0b010,   // ☵ 坎 Water [0,1,0]
        Dui = 0b011,   // ☱ 兌 Lake [1,1,0]
        Gen = 0b100,   // ☶ 艮 Mountain [0,0,1]
        Li = 0b101,    // ☲ 離 Fire [1,0,1]
        Xun = 0b110,   // ☴ 巽 Wind [0,1,1]
        Qian = 0b111   // ☰ 乾 Heaven [1,1,1]
    }

    public static class TrigramInfo
    {
        public static string Symbol(Trigram t)
        {
            switch (t)
            {
                case Trigram.Qian: return "☰";
                case Trigram.Dui: return "☱";
                case Trigram.Li: return "☲";
                case Trigram.Zhen: return "☳";
                case Trigram.Xun: return "☴";
                case Trigram.Kan: return "☵";
                case Trigram.Gen: return "☶";
                case Trigram.Kun: return "☷";
                default: return "?";
            }
        }

        public static string NameZh(Trigram t)
        {
            switch (t)
            {
                case Trigram.Qian: return "乾";
                case Trigram.Dui: return "兌";
                case Trigram.Li: return "離";
                case Trigram.Zhen: return "震";
                case Trigram.Xun: return "巽";
                case Trigram.Kan: return "坎";
                case Trigram.Gen: return "艮";
                case Trigram.Kun: return "坤";
                default: return "?";
            }
        }

        public static string ElementEn(Trigram t)
        {
            switch (t)
            {
                case Trigram.Qian: return "Heaven";
                case Trigram.Dui: return "Lake";
                case Trigram.Li: return "Fire";
                case Trigram.Zhen: return "Thunder";
                case Trigram.Xun: return "Wind";
                case Trigram.Kan: return "Water";
                case Trigram.Gen: return "Mountain";
                case Trigram.Kun: return "Earth";
                default: return "?";
            }
        }
    }

    /// <summary>
    /// Immutable King Wen I Ching hexagram (1–64) with canonical bottom-to-top 6-bit value.
    /// Lower trigram = bits 0..2 (初二三爻); Upper trigram = bits 3..5 (四五上爻).
    /// </summary>
    public sealed class HexagramInfo
    {
        public int Number { get; }
        public byte Bits { get; }
        public string NameZh { get; }
        public string ThemeZh { get; }
        public string NameEn { get; }
        public string ThemeEn { get; }
        public Trigram Lower => (Trigram)(Bits & 0b111);
        public Trigram Upper => (Trigram)((Bits >> 3) & 0b111);

        /// <summary>Unicode I Ching hexagram glyph (U+4DC0 .. U+4DFF, King Wen order).</summary>
        public string UnicodeGlyph => char.ConvertFromUtf32(0x4DC0 + Number - 1);

        public string GetName(bool useEnglish) => useEnglish ? NameEn : NameZh;
        public string GetTheme(bool useEnglish) => useEnglish ? ThemeEn : ThemeZh;

        /// <summary>Line value (0=Yin, 1=Yang) for 1-based line index 1..6 (初爻..上爻).</summary>
        public int Line(int oneBasedLine)
        {
            if (oneBasedLine < 1 || oneBasedLine > 6)
                throw new ArgumentOutOfRangeException(nameof(oneBasedLine), "Line must be 1..6.");
            return (Bits >> (oneBasedLine - 1)) & 1;
        }

        public string BinaryStringBottomToTop()
        {
            char[] arr = new char[6];
            for (int i = 0; i < 6; i++)
                arr[i] = ((Bits >> i) & 1) == 1 ? '1' : '0';
            return new string(arr);
        }

        public HexagramInfo(
            int number, Trigram upper, Trigram lower,
            string nameZh, string themeZh,
            string nameEn = "", string themeEn = "")
        {
            Number = number;
            Bits = (byte)(((byte)upper << 3) | (byte)lower);
            NameZh = nameZh;
            ThemeZh = themeZh;
            NameEn = string.IsNullOrEmpty(nameEn) ? nameZh : nameEn;
            ThemeEn = string.IsNullOrEmpty(themeEn) ? themeZh : themeEn;
        }

        public override string ToString() => $"#{Number} {UnicodeGlyph} {NameZh}";
    }

    /// <summary>
    /// Verified 64 King Wen Hexagram lookup table (bijection between Number 1..64 and 6-bit pattern 0..63).
    /// Constructed structurally from (Upper, Lower) trigrams so line polarity can never drift out of sync.
    /// </summary>
    public static class HexagramTable
    {
        private static readonly HexagramInfo[] ByNumber = new HexagramInfo[65];
        private static readonly HexagramInfo[] ByBits = new HexagramInfo[64];

        static HexagramTable()
        {
            void Add(int n, Trigram u, Trigram l, string nameZh, string themeZh, string nameEn, string themeEn)
            {
                var h = new HexagramInfo(n, u, l, nameZh, themeZh, nameEn, themeEn);
                if (ByNumber[n] != null) throw new InvalidOperationException($"Duplicate hexagram #{n}");
                if (ByBits[h.Bits] != null) throw new InvalidOperationException($"Duplicate bits {h.Bits} for #{n}");
                ByNumber[n] = h;
                ByBits[h.Bits] = h;
            }

            Add(1,  Trigram.Qian, Trigram.Qian, "乾為天", "創造表達", "The Creative", "Self-Expression");
            Add(2,  Trigram.Kun,  Trigram.Kun,  "坤為地", "方向包容", "The Receptive", "Direction & Yielding");
            Add(3,  Trigram.Kan,  Trigram.Zhen, "水雷屯", "開創秩序", "Difficulty at the Beginning", "Ordering");
            Add(4,  Trigram.Gen,  Trigram.Kan,  "山水蒙", "公式啟蒙", "Youthful Folly", "Formulization");
            Add(5,  Trigram.Kan,  Trigram.Qian, "水天需", "等待時機", "Waiting", "Fixed Rhythms");
            Add(6,  Trigram.Qian, Trigram.Kan,  "天水訟", "衝突調解", "Conflict", "Friction & Resolution");
            Add(7,  Trigram.Kun,  Trigram.Kan,  "地水師", "領導統御", "The Army", "Role of the Self");
            Add(8,  Trigram.Kan,  Trigram.Kun,  "水地比", "貢獻凝聚", "Holding Together", "Contribution");
            Add(9,  Trigram.Xun,  Trigram.Qian, "風天小畜", "專注聚焦", "Taming Power of the Small", "Focus");
            Add(10, Trigram.Qian, Trigram.Dui,  "天澤履", "自處行為", "Treading", "Behavior of the Self");
            Add(11, Trigram.Kun,  Trigram.Qian, "地天泰", "理想平衡", "Peace", "Ideas & Harmony");
            Add(12, Trigram.Qian, Trigram.Kun,  "天地否", "靜止緘默", "Standstill", "Caution & Stillness");
            Add(13, Trigram.Qian, Trigram.Li,   "天火同人", "聆聽見證", "Fellowship", "The Listener");
            Add(14, Trigram.Li,   Trigram.Qian, "火天大有", "掌握資源", "Possession in Great Measure", "Power Skills");
            Add(15, Trigram.Kun,  Trigram.Gen,  "地山謙", "謙遜節律", "Modesty", "Extremes & Rhythm");
            Add(16, Trigram.Zhen, Trigram.Kun,  "雷地豫", "熱情豫樂", "Enthusiasm", "Skills & Zeal");
            Add(17, Trigram.Dui,  Trigram.Zhen, "澤雷隨", "順勢跟隨", "Following", "Opinions");
            Add(18, Trigram.Gen,  Trigram.Xun,  "山風蠱", "修正除弊", "Work on What Has Been Spoiled", "Correction");
            Add(19, Trigram.Kun,  Trigram.Dui,  "地澤臨", "需求感知", "Approach", "Wanting & Sensitivity");
            Add(20, Trigram.Xun,  Trigram.Kun,  "風地觀", "觀察當下", "Contemplation", "The Now");
            Add(21, Trigram.Li,   Trigram.Zhen, "火雷噬嗑", "決斷掌控", "Biting Through", "Hunter & Control");
            Add(22, Trigram.Gen,  Trigram.Li,   "山火賁", "裝飾賁美", "Grace", "Openness");
            Add(23, Trigram.Gen,  Trigram.Kun,  "山地剝", "剝落放手", "Splitting Apart", "Assimilation");
            Add(24, Trigram.Kun,  Trigram.Zhen, "地雷復", "復始更新", "Return", "Rationalization");
            Add(25, Trigram.Qian, Trigram.Zhen, "天雷無妄", "無妄天真", "Innocence", "Spirit of the Self");
            Add(26, Trigram.Gen,  Trigram.Qian, "山天大畜", "蓄積大能", "Taming Power of the Great", "The Egoist");
            Add(27, Trigram.Gen,  Trigram.Zhen, "山雷頤", "頤養滋養", "Nourishment", "Caring");
            Add(28, Trigram.Dui,  Trigram.Xun,  "澤風大過", "承重過載", "Preponderance of the Great", "The Game Player");
            Add(29, Trigram.Kan,  Trigram.Kan,  "坎為水", "險難習坎", "The Abysmal", "Perseverance");
            Add(30, Trigram.Li,   Trigram.Li,   "離為火", "光明依附", "The Clinging Fire", "Recognition of Feelings");
            Add(31, Trigram.Dui,  Trigram.Gen,  "澤山咸", "感應影響", "Influence", "Leading");
            Add(32, Trigram.Zhen, Trigram.Xun,  "雷風恆", "恆常持續", "Duration", "Continuity");
            Add(33, Trigram.Qian, Trigram.Gen,  "天山遯", "退避遯世", "Retreat", "Privacy");
            Add(34, Trigram.Zhen, Trigram.Qian, "雷天大壯", "威力大壯", "Power of the Great", "Power");
            Add(35, Trigram.Li,   Trigram.Kun,  "火地晉", "晉升前進", "Progress", "Change");
            Add(36, Trigram.Kun,  Trigram.Li,   "地火明夷", "晦明養晦", "Darkening of the Light", "Crisis");
            Add(37, Trigram.Xun,  Trigram.Li,   "風火家人", "家人內治", "The Family", "Friendship");
            Add(38, Trigram.Li,   Trigram.Dui,  "火澤睽", "睽異分歧", "Opposition", "The Fighter");
            Add(39, Trigram.Kan,  Trigram.Gen,  "水山蹇", "蹇難知止", "Obstruction", "Provocation");
            Add(40, Trigram.Zhen, Trigram.Kan,  "雷水解", "解脫赦免", "Deliverance", "Aloneness");
            Add(41, Trigram.Gen,  Trigram.Dui,  "山澤損", "損減收縮", "Decrease", "Contraction");
            Add(42, Trigram.Xun,  Trigram.Zhen, "風雷益", "增益豐盛", "Increase", "Growth");
            Add(43, Trigram.Dui,  Trigram.Qian, "澤天夬", "決斷清除", "Breakthrough", "Insight");
            Add(44, Trigram.Qian, Trigram.Xun,  "天風姤", "姤遇警覺", "Coming to Meet", "Alertness");
            Add(45, Trigram.Dui,  Trigram.Kun,  "澤地萃", "萃聚集結", "Gathering Together", "The Gatherer");
            Add(46, Trigram.Kun,  Trigram.Xun,  "地風升", "升進紮根", "Pushing Upward", "Determination");
            Add(47, Trigram.Dui,  Trigram.Kan,  "澤水困", "困窘自處", "Oppression", "Realizing");
            Add(48, Trigram.Kan,  Trigram.Xun,  "水風井", "井源不竭", "The Well", "Depth");
            Add(49, Trigram.Dui,  Trigram.Li,   "澤火革", "革變重塑", "Revolution", "Principles");
            Add(50, Trigram.Li,   Trigram.Xun,  "火風鼎", "鼎新養賢", "The Cauldron", "Values");
            Add(51, Trigram.Zhen, Trigram.Zhen, "震為雷", "震動驚蟄", "The Arousing", "Shock");
            Add(52, Trigram.Gen,  Trigram.Gen,  "艮為山", "艮止安定", "Keeping Still", "Inaction");
            Add(53, Trigram.Xun,  Trigram.Gen,  "風山漸", "漸進啟程", "Development", "Beginnings");
            Add(54, Trigram.Zhen, Trigram.Dui,  "雷澤歸妹", "歸妹終始", "The Marrying Maiden", "Ambition");
            Add(55, Trigram.Zhen, Trigram.Li,   "雷火豐", "豐盛覺醒", "Abundance", "Spirit");
            Add(56, Trigram.Li,   Trigram.Gen,  "火山旅", "旅居歷練", "The Wanderer", "Stimulation");
            Add(57, Trigram.Xun,  Trigram.Xun,  "巽為風", "巽順滲透", "The Gentle Wind", "Intuitive Clarity");
            Add(58, Trigram.Dui,  Trigram.Dui,  "兌為澤", "兌悅活力", "The Joyous", "Aliveness");
            Add(59, Trigram.Xun,  Trigram.Kan,  "風水渙", "渙散離聚", "Dispersion", "Dissolving Barriers");
            Add(60, Trigram.Kan,  Trigram.Dui,  "水澤節", "節制守分", "Limitation", "Acceptance");
            Add(61, Trigram.Xun,  Trigram.Dui,  "風澤中孚", "中孚誠信", "Inner Truth", "Mystery");
            Add(62, Trigram.Zhen, Trigram.Gen,  "雷山小過", "小過細行", "Preponderance of the Small", "Detail");
            Add(63, Trigram.Kan,  Trigram.Li,   "水火既濟", "既濟完成", "After Completion", "Doubt & Closure");
            Add(64, Trigram.Li,   Trigram.Kan,  "火水未濟", "未濟轉化", "Before Completion", "Confusion & Transition");
        }

        public static HexagramInfo FromNumber(int number)
        {
            if (number < 1 || number > 64)
                throw new ArgumentOutOfRangeException(nameof(number), "Hexagram number must be 1..64.");
            return ByNumber[number];
        }

        public static HexagramInfo FromBits(byte bits) => ByBits[bits & 0b111111];

        public static HexagramInfo FromTrigrams(Trigram upper, Trigram lower) =>
            ByBits[((byte)upper << 3) | (byte)lower];

        public static IReadOnlyList<HexagramInfo> All
        {
            get
            {
                var list = new List<HexagramInfo>(64);
                for (int i = 1; i <= 64; i++) list.Add(ByNumber[i]);
                return list;
            }
        }
    }
}
