using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel
{
    public class Shift { public string n; public int a, b; public Shift(string n, int a, int b) { this.n = n; this.a = a; this.b = b; } }

    /// <summary>Employés autonomes : horaires, fatigue, expérience et tâches réelles avec déplacements.</summary>
    public partial class Jeu
    {
        public static readonly Shift[] Shifts = { new Shift("Jour, 7 h à 16 h", 7, 16), new Shift("Soir, 14 h à 23 h", 14, 23), new Shift("Long, 8 h à 20 h", 8, 20), new Shift("Nuit, 22 h à 7 h", 22, 7) };
        static readonly int[] Lv = { 0, 12, 35, 80, 160 }; readonly Dictionary<string, double> warned = new Dictionary<string, double>();
        static readonly Dictionary<string, Pt> Home = new Dictionary<string, Pt> { ["reception"] = Plan.Clerk, ["cuisine"] = Plan.Stove, ["service"] = Plan.Pass, ["menage"] = new Pt(-8.4, 1.6), ["technique"] = new Pt(-10, 9), ["mecano"] = new Pt(-33, 24), ["entretien"] = new Pt(-11, 14.2) };
        static readonly string[] CleanOrder = { "trash", "bed", "dust", "toilet", "shower", "sink", "supply", "floor" };

        void RefreshPool()
        {
            var used = new HashSet<string>(S.staff.Select(s => s.name)); var names = Db.StaffNames.Where(n => !used.Contains(n[0])).OrderBy(_ => U.Rnd()).ToArray(); S.pool = new List<Cand>(); int i = 0;
            foreach (var r in Db.Roles.Values) for (int j = 0; j < 2; j++) { var n = names[i++ % names.Length]; int lv = U.IRnd(1, j > 0 ? 3 : 2); S.pool.Add(new Cand { role = r.k, name = n[0], sex = n[1], lv = lv, look = U.IRnd(0, 1000000), wage = (int)Math.Round(r.wage * (1 + (lv - 1) * .14) / 5) * 5 }); }
        }
        public bool Hire(Cand c)
        {
            var q = Db.Roles[c.role].req; if (q != null && !S.Built(q)) return false; S.pool.RemoveAll(x => x.name == c.name);
            S.staff.Add(new Staff { id = S.nextId++, role = c.role, name = c.name, sex = c.sex, look = c.look, lv = c.lv, wage = c.wage, xp = Lv[c.lv - 1], shift = c.role == "service" || c.role == "cuisine" || c.role == "reception" ? 2 : 0, x = Plan.StaffDoor.x, z = Plan.StaffDoor.z }); OnHired?.Invoke(); Note($"{c.name} rejoint l'équipe.", "team"); return true;
        }
        public void Fire(int id)
        {
            var s = S.staff.Find(x => x.id == id); if (s == null) return; Pay(-s.wage * 2, "Salaires", $"Indemnité {s.name}"); if (s.hold != null) DropCrate(s.hold);
            if (s.job != null && s.job.food != 0) { var f = S.food.Find(x => x.id == s.job.food); if (f != null) { f.by = f.by2 = 0; if (f.st == "porte") f.st = "pret"; } } S.staff.Remove(s);
        }
        public double Eff(Staff s) => (.62 + s.lv * .16) * (1 - .4 * s.fat);
        public bool OnShift(Staff s) { double h = Temps.Hour(S.t); var k = Shifts[s.shift]; return s.on && (k.a < k.b ? h >= k.a && h < k.b : h >= k.a || h < k.b); }
        void Xp(Staff s) { s.xp++; if (s.lv < 5 && s.xp >= Lv[s.lv]) { s.lv++; s.wage = (int)Math.Round(s.wage * 1.08 / 5) * 5; Note($"{s.name} passe au niveau {s.lv}.", "team"); } }
        void Warn(string k, string t) { if (!warned.TryGetValue(k, out var w) || w < S.t) { warned[k] = S.t + 240; Note(t, "box"); } }

        /// <summary>Cherche la prochaine tâche utile d'un employé.</summary>
        Job FindJob(Staff s)
        {
            bool Taken(string k) { foreach (var o in S.staff) if (o != s && o.job != null && o.job.key == k) return true; return false; }
            Job J(string key, string k, Pt p, double t) => new Job { key = key, k = k, x = p.x, z = p.z, t = t };
            switch (s.role)
            {
                case "reception": { var g = Front(); if (g == null || deskBusy == g.id || U.Hypot(s.x - Plan.Clerk.x, s.z - Plan.Clerk.z) >= 1) return null; var j = J("g" + g.id, "desk", new Pt(s.x, s.z), 6); j.g = g.id; return j; }
                case "menage":
                    foreach (var id in Plan.RoomIds)
                    {
                        var r = S.rooms[id]; if (!r.open || r.guest != 0 || Dirt(id) < .02 || Taken("m" + id)) continue;
                        foreach (var k in CleanOrder) if (r.d[k] > .02) { var m = Missing(Db.Clean[k].use); if (m != null) { Warn(m, $"{s.name} manque de {Db.Products[m].name.ToLowerInvariant()}."); continue; } var j = J("m" + id, "clean", Plan.CleanSpot(id, k, r.furn), Db.Clean[k].time); j.room = id; j.c = k; return j; }
                    }
                    { var g = S.guests.Find(x => x.req != null && S.Stock(x.req.k) > 0 && !Taken("r" + x.id) && x.act != null && !x.act.away); if (g == null) return null; var j = J("r" + g.id, "req", new Pt(g.x, g.z), 2); j.g = g.id; return j; }
                case "technique":
                    if (S.power.cut > 0 && !Taken("cut")) return J("cut", "cut", new Pt(Plan.Fuse.x, Plan.Fuse.z + 1), 45);
                    foreach (var id in Plan.RoomIds) { var r = S.rooms[id]; if (!r.open || r.radOk && r.plumb || Taken("t" + id)) continue; if (S.Stock("pieces") <= 0) { Warn("pieces", $"{s.name} attend des pièces détachées."); return null; } var j = J("t" + id, "fix", r.plumb ? Plan.Rooms[id].heatAt : Plan.Rooms[id].At(Plan.Rooms[id].bath.sink), 24); j.room = id; return j; }
                    return null;
                case "mecano": { var v = S.veh.Find(x => x.hp < 82 && U.Hypot(x.x + 25, x.z - 24) < 32 && driving != x.id && !Taken("v" + x.id)); if (v == null) return null; if (S.Stock("pieces") <= 0) { Warn("pieces", $"{s.name} attend des pièces détachées."); return null; } var j = J("v" + v.id, "veh", new Pt(v.x + 1.6, v.z), 30); j.v = v.id; return j; }
                case "entretien":
                    {
                        var c = S.crates.Find(x => !Taken("c" + x.id)); if (c != null) { var j = J("c" + c.id, "crate", new Pt(c.x, c.z), .6); j.crate = c.id; return j; } if (S.weather.k == "tempete" || SnowAvg() < .1) return null; int bi = -1; double bv = .16;
                        for (int i = 0; i < S.snow.Length; i++) { double x = Plan.SnowX0 + (i % Plan.SnowNx + .5) * 2, z = Plan.SnowZ0 + (i / Plan.SnowNx + .5) * 2; if (!nav.Free(x, z)) continue; double v = S.snow[i] - U.Hypot(x - s.x, z - s.z) * .008 + (Math.Abs(x) < 4 ? .1 : 0); if (v > bv && !Taken("s" + i)) { bv = v; bi = i; } }
                        return bi < 0 ? null : J("s" + bi, "snow", new Pt(Plan.SnowX0 + (bi % Plan.SnowNx + .5) * 2, Plan.SnowZ0 + (bi / Plan.SnowNx + .5) * 2), 4);
                    }
                case "cuisine": { var f = S.food.Find(x => x.st == "todo" && x.by == 0); if (f == null) return null; f.by = s.id; var j = J("f" + f.id, "cook", Plan.Stove, Db.Recipes[f.k].time); j.food = f.id; return j; }
                case "service": { var f = S.food.Find(x => x.st == "pret" && x.by2 == 0); if (f == null) return null; f.by2 = s.id; var j = J("w" + f.id, "plate", Plan.Pass, .6); j.food = f.id; return j; }
            }
            return null;
        }
        void Finish(Staff s)
        {
            var j = s.job; s.job = null; s.st = "idle"; void Next(double x, double z, double t, string k) { j.k = k; j.x = x; j.z = z; j.t = t; s.job = j; s.st = "go"; Goto(s, x, z); }
            switch (j.k)
            {
                case "desk":
                    {
                        var g = S.guests.Find(x => x.id == j.g); if (g == null || g.st != "queue" || deskBusy == g.id) return; if (g.q == "out") { CheckOut(g, "equipe"); break; } var b = ResOf(g);
                        var rs = RoomsFor(g).OrderBy(a => Dirt(a) > .06).ThenByDescending(a => a == b.room).ThenBy(a => Math.Abs(Price(a) - g.budget * .7)).ToList(); if (rs.Count == 0) Refuse(g); else CheckIn(g, rs[0], "equipe"); break;
                    }
                case "clean": CleanTask(j.room, j.c, "equipe"); break;
                case "req": { var g = S.guests.Find(x => x.id == j.g); if (g != null && g.req != null) { if (U.Hypot(g.x - s.x, g.z - s.z) > 3) { Next(g.x, g.z, 1, "req"); return; } if (Use(g.req.k)) DoReq(g, "equipe"); } break; }
                case "cut": if (S.power.cut > 0) { S.power.cut = 0; Note($"{s.name} a rétabli le courant.", "bolt"); } break;
                case "fix": Fix(j.room, S.rooms[j.room].plumb); break;
                case "veh": { var v = S.veh.Find(x => x.id == j.v); if (v != null && Use("pieces")) { v.hp = 100; S.Add("repairs"); } break; }
                case "crate": { var c = S.crates.Find(x => x.id == j.crate); if (c == null) return; S.crates.Remove(c); s.hold = c.k; OnCrates?.Invoke(); Next(Plan.Store.x, Plan.Store.z, .8, "store"); return; }
                case "store": if (s.hold != null) { StoreCrate(s.hold); s.hold = null; } break;
                case "snow": Sweep(s.x, s.z, 2.6, .5); break;
                case "cook": { var f = S.food.Find(x => x.id == j.food); if (f != null && f.st == "todo") CookDone(f); break; }
                case "plate": { var f = S.food.Find(x => x.id == j.food); if (f == null || f.st != "pret") return; f.st = "porte"; s.plate = f.k; var t = Plan.Tables[f.table]; bool dx = t.seats[0].x == t.x; Next(t.x + (dx ? .8 : 0), t.z + (dx ? 0 : .85), .6, "table"); return; }
                case "table": { var f = S.food.Find(x => x.id == j.food); s.plate = null; if (f != null && f.st == "porte") Serve(f, "equipe"); break; }
            }
            Xp(s);
        }
        void StepStaff(double dt)
        {
            double hr = dt / 60;
            foreach (var s in S.staff)
            {
                s.mv = false; bool on = OnShift(s); if (s.st == "off") { s.fat = U.Clamp(s.fat - hr * .11); if (on) { s.st = "idle"; s.x = Plan.StaffDoor.x; s.z = Plan.StaffDoor.z; } continue; }
                if (!on && s.job == null && s.st != "leave") { s.st = "leave"; Goto(s, Plan.StaffDoor.x, Plan.StaffDoor.z + 1.2); } if (s.st == "leave") { if (Walk(s, dt)) s.st = "off"; continue; }
                if (s.job == null) { var j = FindJob(s); if (j != null) { s.job = j; s.st = "go"; Goto(s, j.x, j.z); } }
                if (s.job != null)
                {
                    if (s.st == "go") { if (Walk(s, dt, 1.75)) { s.st = "work"; s.p = 0; if (U.Hypot(s.job.x - s.x, s.job.z - s.z) > .05) s.ry = Math.Atan2(s.job.x - s.x, s.job.z - s.z); } }
                    else { s.p += dt * Eff(s) / s.job.t; s.fat = U.Clamp(s.fat + hr * .07); if (s.p >= 1) Finish(s); }
                }
                else { var h = Home[s.role]; if (U.Hypot(s.x - h.x, s.z - h.z) > .9) { if (!s.goal) Goto(s, h); Walk(s, dt); } else { s.goal = false; if (s.role == "reception" || s.role == "cuisine") s.ry = Math.PI / 2; } s.fat = U.Clamp(s.fat - hr * .02); }
            }
        }
    }
}
