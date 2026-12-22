using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>ステージごとの言葉・評価基準・記録。</summary>
    public class StageInfo
    {
        public string key, name, hint, weather, doneBig, doneSub, ending, place, calm = "みんな、朝から元気だ。", passerby = "通行人", youngster = "学生", finaleTitle, finaleSub;
        public float span = 16.2f; // 縦画面で映す横幅
        public int[] ranks; // ほぼ無事, 無事, 大変無事, 無敵 の下限
        public int Best { get => PlayerPrefs.GetInt("best_" + key, 0); set { PlayerPrefs.SetInt("best_" + key, value); PlayerPrefs.Save(); } }

        public static readonly StageInfo[] All = {
            new StageInfo { key = "commute", name = "朝の通勤", hint = "引きつけて、かわす。", weather = "くもりのち人", place = "交差点", doneBig = "駅に到着!", doneSub = "間に合ったはず。", ending = "電車に間に合った。今日も無事だ。", ranks = new[] { 9000, 25000, 50000, 90000 }, finaleTitle = "信号が青に!", finaleSub = "全員、急いでいる" },
            new StageInfo { key = "train", name = "満員電車", hint = "赤い人が、滑ってくる。", weather = "晴れときどき急停車", place = "車両", doneBig = "終点!", doneSub = "降りた。正確には押し出された。", ending = "会社の駅で降りられた。今日も無事だ。", ranks = new[] { 9000, 25000, 50000, 90000 }, passerby = "乗客", youngster = "駆け込み客", span = 14.3f, finaleTitle = "非常事態です", finaleSub = "運転士も急いでいる" },
            new StageInfo { key = "office", name = "職場", hint = "椅子が、壁で跳ね返る。", weather = "書類ときどき椅子", place = "職場", doneBig = "昼休み!", doneSub = "仕事は減っていない。", ending = "席には一度も座れなかった。今日も無事だ。", calm = "みんな、仕事熱心だ。", ranks = new[] { 8000, 21000, 42000, 75000 }, passerby = "同僚", span = 14.3f, finaleTitle = "昼休みまで、あと少し", finaleSub = "上司が仕事を押し付けに来る" },
            new StageInfo { key = "lunch", name = "昼休み", hint = "こぼれた汁で、走る人が滑る。", weather = "行列のちプリン", place = "食堂", doneBig = "完食!", doneSub = "何を食べたかは覚えていない。", ending = "プリンは誰かが食べた。今日も無事だ。", calm = "みんな、お腹が空いていた。", ranks = new[] { 5000, 13000, 26000, 48000 }, passerby = "行列の人", youngster = "空腹の人", finaleTitle = "プリンが残り1個", finaleSub = "全員、あなたの足元へ走る" },
            new StageInfo { key = "market", name = "スーパー", hint = "半額になると、客が飛びつく。", weather = "特売のち争奪", place = "スーパー", doneBig = "閉店!", doneSub = "買い物は忘れた。", ending = "誰にも買われなかった。今日も無事だ。", calm = "みんな、目が本気だった。", ranks = new[] { 5500, 14000, 28000, 50000 }, passerby = "買い物客", finaleTitle = "閉店のお知らせ", finaleSub = "あなたがさらに半額" },
            new StageInfo { key = "storm", name = "帰宅", hint = "傘も酔っ払いも、曲がってくる。", weather = "傘ときどき看板", place = "夜道", doneBig = "家が見えた!", doneSub = "傘を三本拾った。", ending = "家には着いた。今日も無事だ。", calm = "みんな、風のせいにした。", ranks = new[] { 5000, 13000, 26000, 48000 }, finaleTitle = "台風、上陸", finaleSub = "傘はもう凶器です" },
            new StageInfo { key = "home", name = "自宅", hint = "赤い円に、子どもが降ってくる。", weather = "親戚のち全員集合", place = "居間", doneBig = "おやすみ!", doneSub = "布団にたどり着いた。", ending = "家がいちばん危ない。今日も無事だった。", calm = "みんな、自分の家のようにくつろぐ。", ranks = new[] { 9000, 24000, 48000, 85000 }, passerby = "親戚", span = 13.4f, finaleTitle = "ピンポーン", finaleSub = "今日会った人が次々と来る" } };

        static readonly string[] RankName = { "無事?", "ほぼ無事", "無事", "大変無事", "無敵" };
        /// <summary>一日の総合評価。各ステージの基準点の合計と比べる。</summary>
        public static string DayRank(int total) { int n = 0; for (int i = 0; i < 4; i++) { int need = 0; foreach (var s in All) need += s.ranks[i]; if (total >= need) n = i + 1; } return RankName[n]; }

        public bool Played => PlayerPrefs.HasKey("best_" + key); // 0点で終えた日も一日に数える
        public static int Total { get { int t = 0; foreach (var s in All) t += s.Best; return t; } }

        public string Rank(int score) => score >= ranks[3] ? "無敵" : score >= ranks[2] ? "大変無事" : score >= ranks[1] ? "無事" : score >= ranks[0] ? "ほぼ無事" : "無事?";

        string Who(Kind k)
        {
            switch (k)
            {
                case Kind.Bike: return "自転車"; case Kind.Dog: return "犬"; case Kind.Owner: return "犬の飼い主"; case Kind.Big: return "大きな人"; case Kind.Crowd: return "人の波";
                case Kind.Trolley: return "買い物カート"; case Kind.Drunk: return "酔っ払い"; case Kind.Umbrella: return "飛んできた傘"; case Kind.Sign: return "飛んできた看板"; case Kind.Kid: return "子ども"; case Kind.Cat: return "猫"; case Kind.Vac: return "ロボット掃除機";
                case Kind.Chair: return "暴走椅子"; case Kind.Boss: return "上司"; case Kind.Paper: return "書類の束"; case Kind.Tray: return "ラーメンを運ぶ人";
                case Kind.Pack: return "リュック"; case Kind.Case: return "キャリーケース"; case Kind.Walker: return passerby; default: return youngster;
            }
        }

        /// <summary>今日の出来事を日記にする。</summary>
        public List<string> Diary(Sim s)
        {
            var d = new List<string>(); var c = new Dictionary<Kind, int>();
            foreach (var l in s.log) if (l.type == Ev.PlayerHit) { c.TryGetValue(l.kind, out int n); c[l.kind] = n + 1; }
            if (s.hits == 0) d.Add("誰にもぶつからなかった。奇跡だ。");
            else
            {
                Kind top = Kind.Student; int m = 0; foreach (var q in c) if (q.Value > m) { m = q.Value; top = q.Key; }
                d.Add(m > 1 ? $"{Who(top)}に{m}回はねられた。受け身は上達した。" : $"{Who(top)}にはねられた。謝ったのは私だ。");
            }
            d.Add(s.maxChain >= 6 ? $"かわしたら後ろで{s.maxChain}連鎖した。私は関係ない。" : s.nearMisses > 0 ? $"ニアミスが{s.nearMisses}回。誰も謝らない。" : "ニアミスは0回。それも人生。");
            d.Add(s.papers >= 3 ? $"紙一重が{s.papers}回。寿命は縮んだ。" : s.victims >= 20 ? $"この{place}だけで転倒{s.victims}件。平日だ。" : calm);
            d.Add(ending); return d;
        }
    }
}
