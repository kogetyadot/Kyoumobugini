using UnityEngine;

namespace Bujini
{
    /// <summary>ぶつかり合い、連鎖、ニアミスと得点。</summary>
    public partial class Sim
    {
        Chain NewChain(Actor a)
        {
            var c = new Chain { byPlayer = a.owned, last = time, pos = a.p, starter = a.kind };
            chains.Add(c); return c;
        }

        void Close(Chain c)
        {
            if (c.closed) return; c.closed = true;
            if (!c.byPlayer || c.n < 3) return;
            Log(Ev.ChainEnd, c.starter, c.n);
            Emit(Ev.ChainEnd, c.pos, null, c.n, c.score, 0, c);
        }

        void Launch(Actor a, Vector2 v, float up)
        {
            a.st = St.Fly; a.v = v; a.vz = up; a.z = Mathf.Max(a.z, .01f);
            a.spin = (v.x >= 0 ? -1 : 1) * R(380, 760) * (a.kind == Kind.Big ? .5f : 1);
            a.squash = .6f; a.flash = 1; a.wind = 0; a.lunge = false; a.hasGoal = false;
            if (a.kind == Kind.Bike)
            {   // 乗り手と自転車が分離する
                a.kind = Kind.Walker; a.r = .3f; a.mass = 1;
                var b = Add(Kind.BikeBody, a.p, .4f, 1.5f); b.chain = a.chain; b.owned = a.owned;
                b.st = St.Fly; b.v = v * .7f + new Vector2(-v.y, v.x) * .25f; b.vz = up * .8f; b.spin = -a.spin * .8f; b.z = .01f;
            }
            if (a.kind == Kind.Chair)
            {   // 椅子から投げ出される
                a.kind = Kind.Walker; a.r = .3f; a.mass = 1; a.think = 0;
                var b = Add(Kind.ChairBody, a.p, .33f, .8f); b.chain = a.chain; b.owned = a.owned;
                b.st = St.Fly; b.v = new Vector2(-v.y, v.x) * .5f - v * .2f; b.vz = up * .7f; b.spin = -a.spin * .7f; b.z = .01f;
            }
            if (a.kind == Kind.Tray)
            {   // どんぶりが飛ぶ。落ちた所に汁がこぼれる
                a.kind = Kind.Walker; a.think = 0;
                var b = Add(Kind.Bowl, a.p + v.normalized * .3f, .2f, .5f); b.chain = a.chain; b.owned = a.owned;
                b.st = St.Fly; b.v = v * .6f; b.vz = 6; b.z = .95f; b.spin = a.spin * .5f;
            }
            if (a.kind == Kind.Trolley)
            {
                a.kind = Kind.Walker; a.r = .3f; a.mass = 1; a.think = 0;
                var b = Add(Kind.TrolleyBody, a.p + v.normalized * .4f, .4f, 1.6f); b.chain = a.chain; b.owned = a.owned; b.st = St.Fly; b.v = v * .8f; b.vz = up * .6f; b.spin = -a.spin * .6f; b.z = .01f;
            }
            if (a.kind == Kind.Tower)
            {   // 缶の山が崩れる
                a.dead = true; Emit(Ev.Burst, a.p, a);
                for (int i = 0; i < 12; i++)
                {
                    float an = i / 12f * 6.283f + R(-.2f, .2f); var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); var o = Add(Kind.Orange, a.p + d * .45f, .14f, .06f);
                    o.st = St.Fly; o.v = d * R(3, 6) + v * .35f; o.vz = R(2, 6); o.z = .1f + i % 3 * .3f; o.spin = R(-500, 500); o.chain = a.chain; o.owned = a.owned;
                }
            }
            if (a.kind == Kind.Paper) { a.dead = true; Emit(Ev.Papers, a.p, a); }
            if (a.kind == Kind.Cart && a.hits++ == 0)
            {
                Emit(Ev.Burst, a.p, a);
                for (int i = 0; i < 13; i++)
                {
                    float an = i / 13f * 6.283f + R(-.2f, .2f);
                    var o = Add(Kind.Orange, a.p + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * .5f, .15f, .06f);
                    o.st = St.Fly; o.v = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * R(3, 6) + v * .35f; o.vz = R(2, 6); o.z = .1f; o.spin = R(-500, 500);
                    o.chain = a.chain; o.owned = a.owned;
                }
            }
        }

        static bool Hard(Actor a) => a.st == St.Dash || a.st == St.Stumble || (a.st == St.Fly && a.v.sqrMagnitude > 4f);

        void Collide()
        {
            int n = actors.Count;
            for (int i = 0; i < n; i++)
            {
                var a = actors[i]; if (a.dead) continue;
                for (int j = i + 1; j < n; j++)
                {
                    var b = actors[j]; if (b.dead) continue;
                    var d = b.p - a.p; float R2 = a.r + b.r;
                    if (d.sqrMagnitude > R2 * R2) continue;
                    if (Mathf.Abs(a.z - b.z) > .9f) continue;
                    if (a.link == b || b.link == a) continue;
                    float L = Mathf.Max(d.magnitude, .001f); var nrm = d / L;
                    if (a == player) { HitPlayer(b, nrm, R2 - L); continue; }
                    bool ha = Hard(a), hb = Hard(b);
                    float rel = (a.v - b.v).magnitude;
                    bool orange = a.kind == Kind.Orange || b.kind == Kind.Orange;
                    if (orange) { Slip(a, b); continue; }
                    if ((ha || hb) && rel > 2.2f)
                    {
                        bool aHits = ha && (!hb || a.v.sqrMagnitude * a.mass >= b.v.sqrMagnitude * b.mass);
                        if (aHits) Impact(a, b, nrm, rel); else Impact(b, a, -nrm, rel);
                    }
                    else if (a.st != St.Fly && b.st != St.Fly && a.st != St.Down && b.st != St.Down && a.st != St.Tele && b.st != St.Tele)
                    {
                        float push = (R2 - L) * .5f; if (a.leave && b.Prop || b.leave && a.Prop) continue; // 帰る人が物に引っかからないように
                        if (a.Prop) b.p += nrm * push * 2; else if (b.Prop) a.p -= nrm * push * 2;
                        else { a.p -= nrm * push; b.p += nrm * push; }
                    }
                }
            }
        }

        void Slip(Actor a, Actor b)
        {
            if (a.kind == Kind.Orange && b.kind == Kind.Orange) return;
            var o = a.kind == Kind.Orange ? a : b; var h = o == a ? b : a;
            if (h.Prop || h.kind == Kind.Big || h.kind == Kind.Bike || h.st == St.Fly || h.st == St.Down || h.st == St.Tele || o.z > .5f) return;
            if (o.v.sqrMagnitude < 1.2f && h.v.sqrMagnitude < 5f) return;
            if (h.chain != null && h.chain == o.chain) return;
            var c = o.chain ?? h.chain ?? NewChain(h);
            h.chain = c; o.chain = c;
            o.st = St.Fly; o.v = -h.v * .4f + new Vector2(R(-2, 2), R(-2, 2)); o.vz = 4;
            Launch(h, h.v * .9f, 5.5f);
            Emit(Ev.Slip, h.p, h);
            Victim(c, h);
        }

        void Impact(Actor h, Actor o, Vector2 n, float rel)
        {
            var c = h.chain;
            if (c != null && c == o.chain) return;
            if (o.st == St.Down && o.kind != Kind.Player) return;
            if (c == null) c = h.chain = NewChain(h);
            float power = Mathf.Clamp(h.mass / o.mass, .35f, 1.5f);
            var dir = (h.v.normalized * .75f + n * .7f).normalized;
            o.chain = c;
            float sp = Mathf.Clamp(rel * .95f * power, 3.2f, 11f);
            Launch(o, dir * sp, 3.5f + sp * .38f);
            if (h.st != St.Fly)
            {
                h.hits++;
                bool heavy = h.kind == Kind.Big || (h.kind == Kind.Bike && h.hits < 3) || (h.kind == Kind.Case && h.hits < 4) || ((h.kind == Kind.Chair || h.kind == Kind.Trolley || h.kind == Kind.Sign || h.kind == Kind.Vac) && h.hits < 3) || (h.kind == Kind.Crowd && h.st == St.Dash && h.hits < 3) || (o.Prop && o.mass < 1f);
                if (heavy && h.hits < 9) { h.v *= .9f; h.squash = .3f; }
                else Launch(h, h.v * .5f - n * 1.2f, 5f);
            }
            else h.v *= .72f;
            Emit(Ev.Impact, (h.p + o.p) * .5f, o, c.n + 1, 0, 0, c);
            Victim(c, o);
        }

        void Victim(Chain c, Actor o)
        {
            c.n++; c.last = time; c.pos = o.p;
            if (!c.byPlayer) return;
            victims++; maxChain = Mathf.Max(maxChain, c.n);
            int pts = (o.Prop ? 20 : o.kind == Kind.Boss ? 120 : 40) * Mathf.Min(c.n, 12) * Mult;
            score += pts; chainPts += pts; c.score += pts;
            if (combo > 0) comboT = Mathf.Max(comboT, 2.2f);
        }

        void Hurt(Actor by, Vector2 v)
        {
            by.scored = true; hits++; combo = 0; comboT = 0; Log(Ev.PlayerHit, by.kind);
            Launch(player, v, 8f); Emit(Ev.PlayerHit, player.p, by);
        }

        void HitPlayer(Actor b, Vector2 n, float depth)
        {
            if (player.st == St.Fly || player.st == St.Down)
                return; // 転んでいる間は追撃されない
            if (b.Charging && invuln <= 0 && !b.scored)
            {
                var v = b.v; Hurt(b, (v.normalized * .8f + -n * .5f).normalized * 7.5f);
                if (b.kind != Kind.Big && b.kind != Kind.Bike) { b.owned = false; b.chain = null; Launch(b, v * .25f + n * 2.5f, 5f); }
                return;
            }
            if (b.kind == Kind.Orange) { if (b.st == St.Idle) { b.st = St.Fly; b.v = n * 5f; b.vz = 2; b.z = .01f; b.owned = true; b.chain = null; } return; } // 蹴れる
            if (b.st == St.Walk || (b.st == St.Idle && !b.Prop)) { float k = Yield(b); b.p += n * depth * k; player.p -= n * depth * (1 - k); }
            else if (b.st == St.Idle) { player.p -= n * depth; }
        }

        // 人を押しのける割合。行列は押してもほとんど動かない
        float Yield(Actor b) => b.line > 0 ? .25f : stage != Stage.Commute ? .88f : .6f;

        void NearMissCheck()
        {
            if (player.st == St.Fly || player.st == St.Down) return;
            for (int i = 0; i < actors.Count; i++)
            {
                var a = actors[i];
                if (!a.Charging || a.scored || a.dead) continue;
                float gap = (a.p - player.p).magnitude - a.r - player.r;
                if (gap < a.minGap) { a.minGap = gap; continue; }
                if (gap < a.minGap + .05f || a.minGap > 1.6f) continue;
                a.scored = true;
                if (a.minGap > NearGap || invuln > .9f || time - lastMove > (a.lunge ? .6f : a.kind == Kind.Trolley ? 1.4f : 99)) continue; // 飛びつきは、動いてかわした時だけ得点になる
                Award(a, a.minGap);
            }
        }

        void Award(Actor a, float gap)
        {
            int tier = gap < PaperGap ? 2 : gap < TightGap ? 1 : 0;
            a.owned = true; if (a.chain != null) a.chain.byPlayer = true; if (a.link != null) a.link.owned = true;
            if (a.kind == Kind.Vac) a.t = time + 5; // 掃除機は続けて稼げない
            combo++; maxCombo = Mathf.Max(maxCombo, combo); comboT = ComboTime; nearMisses++; if (tier == 2) papers++;
            int pts = (tier == 2 ? 300 : tier == 1 ? 180 : 100) * Mult;
            score += pts; nearPts += pts;
            Log(Ev.NearMiss, a.kind, 0, tier);
            Emit(Ev.NearMiss, (a.p + player.p) * .5f, a, combo, pts, tier);
            if (tier >= 1 && a.kind != Kind.Owner && a.st == St.Dash)
            {
                if (a.amp > 0) a.aim = a.v.normalized; a.hasGoal = a.lunge = false;
                a.st = St.Stumble; a.t = a.kind == Kind.Big ? 1.8f : 1.15f; a.veer = 0;
                Emit(Ev.Stumble, a.p, a);
            }
        }
    }
}
