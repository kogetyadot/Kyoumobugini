using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>ステージごとの言葉・評価基準・記録。</summary>
    public class StageInfo
    {
        public string key, name, hint, weather, doneBig, doneSub, ending, place, calm = "みんな、朝から元気だ。";
        public int[] ranks; // ほぼ無事, 無事, 大変無事, 無敵 の下限
        public int Best { get => PlayerPrefs.GetInt("best_" + key, 0); set { PlayerPrefs.SetInt("best_" + key, value); PlayerPrefs.Save(); } }

        public static readonly StageInfo[] All = {
            new StageInfo { key = "commute", name = "朝の通勤", hint = "引きつけて、かわす。", weather = "くもりのち人", place = "交差点", doneBig = "駅に到着!", doneSub = "間に合った、はず。", ending = "駅には間に合った。今日も無事だ。", ranks = new[] { 9000, 25000, 50000, 90000 } },
            new StageInfo { key = "train", name = "満員電車", hint = "赤い人が、滑ってくる。", weather = "晴れときどき急停車", place = "車両", doneBig = "終点!", doneSub = "降りた。正確には、押し出された。", ending = "会社の駅で降りられた。今日も無事だ。", ranks = new[] { 9000, 25000, 50000, 90000 } },
            new StageInfo { key = "office", name = "職場", hint = "椅子は、跳ね返る。", weather = "書類ときどき椅子", place = "職場", doneBig = "昼休み!", doneSub = "仕事は減っていない。", ending = "席には一度も座れなかった。今日も無事だ。", calm = "みんな、仕事熱心だ。", ranks = new[] { 8000, 21000, 42000, 75000 } },
            new StageInfo { key = "lunch", name = "昼休み", hint = "こぼれた汁は、味方。", weather = "行列のちプリン", place = "食堂", doneBig = "完食!", doneSub = "何を食べたかは、覚えていない。", ending = "プリンは誰かが食べた。今日も無事だ。", calm = "みんな、お腹が空いていた。", ranks = new[] { 5000, 13000, 26000, 48000 } } };

        public static int Total { get { int t = 0; foreach (var s in All) t += s.Best; return t; } }

        public string Rank(int score) => score >= ranks[3] ? "無敵" : score >= ranks[2] ? "大変無事" : score >= ranks[1] ? "無事" : score >= ranks[0] ? "ほぼ無事" : "無事?";

        string Who(Kind k)
        {
            switch (k)
            {
                case Kind.Bike: return "自転車"; case Kind.Dog: return "犬"; case Kind.Owner: return "犬の飼い主"; case Kind.Big: return "大きな人"; case Kind.Crowd: return "人の波";
                case Kind.Chair: return "暴走椅子"; case Kind.Boss: return "上司"; case Kind.Paper: return "書類の束"; case Kind.Tray: return "ラーメンを運ぶ人";
                case Kind.Pack: return "リュック"; case Kind.Case: return "キャリーケース"; case Kind.Walker: return key == "train" ? "乗客" : key == "office" ? "同僚" : key == "lunch" ? "行列の人" : "通行人"; default: return key == "train" ? "駆け込み客" : key == "lunch" ? "空腹の人" : "学生";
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
            d.Add(s.maxChain >= 6 ? $"よけたら後ろで{s.maxChain}連鎖した。私は関係ない。" : s.nearMisses > 0 ? $"{s.nearMisses}回もすれ違った。誰も謝らない。" : "誰ともすれ違わなかった。それも人生。");
            d.Add(s.papers >= 3 ? $"紙一重が{s.papers}回。寿命は縮んだ。" : s.victims >= 20 ? $"この{place}だけで{s.victims}転倒。平日だ。" : calm);
            d.Add(ending); return d;
        }
    }
}
