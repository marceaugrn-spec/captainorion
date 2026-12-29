using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel
{
    /// <summary>Chambres : confort, propreté, pannes, chauffage, énergie et neige accumulée.</summary>
    public partial class Jeu
    {
        double snowAcc;
        public double Dirt(string id) { double s = 0; foreach (var v in S.rooms[id].d.Values) s += v; return s / 8; }
        /// <summary>Confort de 0 à 100 : mobilier, sols, murs et usure.</summary>
        public double Comfort(string id)
        {
            var r = S.rooms[id]; double c = 0; var roles = new HashSet<string>(); var seen = new Dictionary<string, int>();
            foreach (var f in r.furn) { var d = Db.Furn[f.k]; seen.TryGetValue(f.k, out var n); seen[f.k] = ++n; c += d.c / Math.Sqrt(n); if (d.role != null) roles.Add(d.role); }
            c += Db.Floors[r.floor].c + Db.Walls[r.wall].c; foreach (var k in new[] { "bed", "lamp", "tv", "desk", "store" }) if (!roles.Contains(k)) c -= k == "bed" ? 40 : 5; return U.Clamp(12 + c * .95 - r.wear * 12, 0, 100);
        }
        public double Worth(string id) { var t = Plan.Rooms[id].type; double b = t == "std" ? 262 : t == "suite" ? 640 : 440; int n = (S.Built("nordique") ? 1 : 0) + (S.Built("sauna") ? 1 : 0) + (S.Built("restaurant") ? 1 : 0); return Math.Round(b * (.55 + Comfort(id) / 62) * (.75 + S.rep * .1) * (1 + .06 * n)); }
        public int Price(string id) => S.prices[Plan.Rooms[id].type];
        public bool FreeRoom(string id, int d0, int d1, Resa skip = null) => S.rooms[id].open && !S.res.Any(b => b != skip && b.room == id && b.st != "fini" && b.st != "annule" && b.d0 < d1 && b.d1 > d0);
        public string Status(string id)
        {
            var r = S.rooms[id]; int d = Temps.Day(S.t); if (!r.open) return "ruine"; if (r.guest != 0) return "occupee"; if (!r.radOk || !r.plumb) return "panne"; if (S.staff.Any(s => s.job != null && s.job.room == id && s.role == "menage" && s.st == "work")) return "nettoyage";
            if (Dirt(id) > .06) return "sale"; return S.res.Any(b => b.room == id && b.st == "prevu" && b.d0 == d) ? "reservee" : "libre";
        }
        /// <summary>Effectue une tâche de ménage. Renvoie null si c'est fait, « propre », ou le produit manquant.</summary>
        public string CleanTask(string id, string k, string by)
        {
            var r = S.rooms[id]; if (r.d[k] <= .02) return "propre"; var c = Db.Clean[k]; var m = Missing(c.use); if (m != null) return m;
            Use(c.use); r.d[k] = 0; if (by == "adam") S.Add("clean"); OnRoom?.Invoke(id); if (Dirt(id) < .02) OnRoomClean?.Invoke(id, by); return null;
        }
        void Dirty(string id, double a) { var d = S.rooms[id].d; foreach (var k in Db.CleanKeys) d[k] = U.Clamp(d[k] + a * U.Rnd(.6, 1.4)); OnRoom?.Invoke(id); }
        public bool Fix(string id, bool radiator) { if (!Use("pieces")) return false; var r = S.rooms[id]; if (radiator) r.radOk = true; else { r.plumb = true; r.temp = Math.Max(r.temp, 6); } r.wear = Math.Max(0, r.wear - .3); S.Add("repairs"); OnRoom?.Invoke(id); return true; }
        public double WindPower() { double w = Db.Weather[S.weather.k].wind; return w > .9 ? 2 : 1 + w * 5; }

        void StepRooms(double dt)
        {
            double o = Temps.OutTemp(S), iso = S.Built("isolation") ? .45 : 1, h = dt / 60, use = 1.2, heat = 0; var P = S.power; bool gen = P.cut > 0 && P.gen && P.tank > 0, wood = S.Stock("bois") > 0; bool cut = P.cut > 0; elec = !cut || gen; if (gen) P.tank = Math.Max(0, P.tank - h * 1.8);
            if (cut) { P.cut = Math.Max(0, P.cut - dt); if (P.cut <= 0) Note("Le courant est rétabli.", "bolt"); }
            foreach (var r in S.rooms.Values)
            {
                if (!r.open) continue; r.temp += (o - r.temp) * h * .07 * iso * (r.type == "chalet" ? 1.25 : 1);
                if (r.rad && r.radOk && (elec || wood)) { double g = r.set - r.temp; if (g > .2) { double s = U.Clamp(g) * (elec ? 1 : .55); r.temp += s * h * 6.5; heat += s * 2.1; r.wear += h * .0004; } }     // sans courant, la chaudière à bois tourne au ralenti
                if (r.temp < 3 && r.plumb && U.Rnd() < h * .12) { r.plumb = false; Note($"{Label(r.id)} : le froid a fait geler la canalisation.", "wrench"); OnRoom?.Invoke(r.id); }
                if (r.guest != 0) { P.water += h * 9; use += .25; if (U.Rnd() < h * .0016 * (1 + r.wear) * (iso < 1 ? .8 : 1)) BreakRoom(r); } if (r.light) use += .06;
            }
            if (heat > 0 && wood) { P.wood += heat * h * (elec ? .7 : 1) / 3; while (P.wood >= 1 && S.stock["bois"] > 0) { P.wood--; S.stock["bois"]--; } if (S.stock["bois"] <= 0) Note("Plus de bûches : le chauffage passe à l’électricité, plus chère.", "fire"); }
            use += heat * (wood ? .3 : 1); if (S.Built("restaurant")) use += .8; if (S.Built("nordique")) { use += 1; P.water += h * 14; } if (S.Built("sauna")) { use += 1.4; P.water += h * 10; }
            if (Temps.SunAlt(S.t) < .05) use += .7; if (S.Built("eolienne")) use -= WindPower(); if (elec && P.cut <= 0) P.kwh += Math.Max(0, use) * h; kw = use;
        }
        void BreakRoom(Room r) { bool rad = U.Rnd() < .55; if (rad ? !r.radOk : !r.plumb) return; if (rad) r.radOk = false; else r.plumb = false; Note($"{Label(r.id)} : {(rad ? "radiateur en panne" : "canalisation gelée dans la salle de bain")}.", "wrench"); OnRoom?.Invoke(r.id); }
        public string Label(string id) { var t = Plan.Rooms[id].type; return t == "chalet" ? "Chalet " + id.Substring(1) : (t == "suite" ? "Suite " : "Chambre ") + id; }
        public double TempScore(string id) => U.Clamp(1 - Math.Max(0, Math.Abs(S.rooms[id].temp - 21.5) - 2.5) / 9);

        // --- neige ---
        public double SnowAvg() { double a = 0; foreach (var v in S.snow) a += v; return a / S.snow.Length; }
        public double SnowAt(double x, double z) { int i = (int)Math.Floor((x - Plan.SnowX0) / Plan.SnowS), j = (int)Math.Floor((z - Plan.SnowZ0) / Plan.SnowS); return i < 0 || j < 0 || i >= Plan.SnowNx || j >= Plan.SnowNz ? 0 : S.snow[j * Plan.SnowNx + i]; }
        /// <summary>Déblaie autour d'un point et renvoie la quantité retirée.</summary>
        public double Sweep(double x, double z, double r, double amt)
        {
            double done = 0; for (int j = 0; j < Plan.SnowNz; j++) for (int i = 0; i < Plan.SnowNx; i++) { double cx = Plan.SnowX0 + (i + .5) * Plan.SnowS, cz = Plan.SnowZ0 + (j + .5) * Plan.SnowS; if (U.Hypot(cx - x, cz - z) > r) continue; int k = j * Plan.SnowNx + i; double t = Math.Min(S.snow[k], amt); if (t > 0) { S.snow[k] -= t; done += t; } }
            if (done > 0) { S.Add("snow", done); snowDirty = true; } return done;
        }
        void StepSnow(double dt)
        {
            double v = (Temps.OutTemp(S) > 3 ? -.006 : Db.Weather[S.weather.k].snow) * dt / 60 * 2.2; if (v == 0) return; snowAcc += v; if (Math.Abs(snowAcc) < .004) return;
            for (int i = 0; i < S.snow.Length; i++) { double q = Math.Abs(Math.Sin(i * 12.9898) * 43758.5453) % 1; S.snow[i] = U.Clamp(S.snow[i] + snowAcc * (.55 + .9 * q)); } snowAcc = 0; snowDirty = true;
        }
    }
}
