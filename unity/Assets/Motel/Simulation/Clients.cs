using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel
{
    /// <summary>IA des clients : arrivée en voiture, file d'attente, chambre, besoins, demandes, départ et avis.</summary>
    public partial class Jeu
    {
        public static readonly Dictionary<string, string> Reqs = new Dictionary<string, string> { ["serviettes"] = "voudrait des serviettes propres", ["chocolat"] = "aimerait un chocolat chaud", ["eau"] = "demande une bouteille d'eau" };
        static readonly string[] ReqKeys = { "serviettes", "chocolat", "eau" };

        // --- trajets en voiture ---
        static CarPath MkPath(params double[] v) { int n = v.Length / 2; var p = new CarPath { xs = new double[n], zs = new double[n], seg = new double[n] }; for (int i = 0; i < n; i++) { p.xs[i] = v[2 * i]; p.zs[i] = v[2 * i + 1]; if (i > 0) p.len += U.Hypot(p.xs[i] - p.xs[i - 1], p.zs[i] - p.zs[i - 1]); p.seg[i] = p.len; } return p; }
        static void OnPath(Car c)
        {
            var p = c.path; double u = U.Clamp(c.u, 0, p.len); int i = 1; while (i < p.seg.Length - 1 && p.seg[i] < u) i++; double d = p.seg[i] - p.seg[i - 1]; if (d == 0) d = 1; double k = (u - p.seg[i - 1]) / d, dx = p.xs[i] - p.xs[i - 1], dz = p.zs[i] - p.zs[i - 1];
            c.x = p.xs[i - 1] + dx * k; c.z = p.zs[i - 1] + dz * k; double r = Math.Atan2(dx, dz); if (double.IsNaN(c.ry)) c.ry = r; c.ry += U.Wrap(r - c.ry) * .16;
        }

        public void Mood(Guest g, double v, string why) { v *= v < 0 ? 1 / Math.Sqrt(Db.Profiles[g.prof].pat) : 1; g.sat = U.Clamp(g.sat + v, 0, 100); if (Math.Abs(v) >= 1.5) { var l = g.log.Find(x => x.w == why); if (l != null) l.v += v; else g.log.Add(new MoodLog { w = why, v = v }); } if (Math.Abs(v) >= 3) OnMood?.Invoke(g, v); }
        bool Arrive(Resa b)
        {
            int max = S.Built("parking") ? 12 : 6; var used = new HashSet<int>(S.guests.Select(g => g.spot)); foreach (var v in S.veh) foreach (var s in Plan.Spots) if (U.Hypot(v.x - s.x, v.z - s.z) < 2.2) used.Add(s.i);
            var spot = Plan.Spots.FirstOrDefault(s => s.i < max && !used.Contains(s.i)); if (spot == null) return false; int side = U.Rnd() < .5 ? -1 : 1; double lane = side < 0 ? 42 : 38, sx = Math.Sign(spot.x), sz = Math.Sign(spot.z - 26);
            S.guests.Add(new Guest { id = S.nextId++, res = b.id, name = b.name, sex = b.sex, prof = b.prof, party = b.party, budget = b.budget, look = b.look, st = "drive", z = 26, faim = U.Rnd(.2, .5), fun = U.Rnd(.2, .5), spot = spot.i, nreq = S.t + U.Rnd(300, 900), side = side, car = new Car { path = MkPath(side * 190, lane, side * 5, lane, 0, 35, 0, 28, spot.x > 0 ? 3 : -3, 26, spot.x - sx * 2.4, 26, spot.x, 26 + sz * 2, spot.x, spot.z), x = side * 190, z = lane, st = "in", col = U.IRnd(0, 7) } });
            return true;
        }

        // --- marche ---
        void Goto(Walker a, double x, double z) { a.gx = x; a.gz = z; a.goal = true; a.path = null; a.pi = 0; }
        void Goto(Walker a, Pt p) => Goto(a, p.x, p.z);
        bool Walk(Walker a, double dt, double sp = 1.45)
        {
            if (!a.goal) return true;
            if (a.path == null) { if (navBudget <= 0) return false; navBudget--; a.path = nav.Path(a.x, a.z, a.gx, a.gz); a.pi = 0; if (a.path == null) { a.x = a.gx; a.z = a.gz; a.goal = false; return true; } }
            double d = sp * dt; a.mv = true;
            while (d > 0 && a.pi < a.path.Count) { var p = a.path[a.pi]; double dx = p.x - a.x, dz = p.z - a.z, l = U.Hypot(dx, dz); if (l > .02) a.ry = Math.Atan2(dx, dz); if (l <= d) { a.x = p.x; a.z = p.z; a.pi++; d -= l; } else { a.x += dx / l * d; a.z += dz / l * d; d = 0; } }
            if (a.pi >= a.path.Count) { a.goal = false; a.path = null; a.mv = false; return true; } return false;
        }

        // --- réception ---
        readonly List<Guest> _queue = new List<Guest>();
        public List<Guest> QueueList() { _queue.Clear(); foreach (var g in S.guests) if (g.st == "queue") _queue.Add(g); _queue.Sort((a, b) => a.qt.CompareTo(b.qt)); return _queue; }
        /// <summary>Client prêt à être servi au comptoir.</summary>
        public Guest Front() { var q = QueueList(); return q.Count > 0 && q[0].qi == 0 && !q[0].goal ? q[0] : null; }
        public Resa ResOf(Guest g) => S.res.Find(b => b.id == g.res);
        public List<string> RoomsFor(Guest g) { var b = ResOf(g); return Plan.RoomIds.Where(id => S.rooms[id].open && S.rooms[id].guest == 0 && FreeRoom(id, b.d0, b.d1, b)).ToList(); }
        public bool CheckIn(Guest g, string id, string by)
        {
            var b = ResOf(g); var r = S.rooms[id]; if (r.guest != 0 || !FreeRoom(id, b.d0, b.d1, b)) return false; var pl = Plan.Rooms[id]; int price = b.paid ? b.price : S.prices[pl.type];
            if (!b.paid && price > g.budget * 1.25) { Mood(g, -12, "prix"); LeaveHotel(g, "Trop cher pour moi."); return true; }
            b.room = id; b.type = pl.type; b.price = price; b.st = "sejour"; if (!b.paid) { b.paid = true; Pay(price * b.nights, "Chambres", $"{g.name}, {b.nights} nuit{U.S(b.nights)}"); }
            r.guest = g.id; g.room = id; S.Add("guests"); Mood(g, U.Clamp(7 - g.wait * .28, -16, 7), "accueil"); Mood(g, U.Clamp((Worth(id) / price - 1) * 26, -20, 12), "prix");
            g.st = "act"; g.first = true; g.@out = b.d1 * 1440 + U.Rnd(8.8, 10.8) * 60; Goto(g, pl.inside); g.act = new Act { k = "enter" }; OnCheckin?.Invoke(g, by); return true;
        }
        public void Refuse(Guest g) { Mood(g, -10, "accueil"); var b = ResOf(g); if (b.src != "direct") { Rate(g, 1, "Réservation non honorée."); if (b.paid) Pay(-b.price * b.nights, "Chambres", $"Remboursement {g.name}"); } LeaveHotel(g, "Pas de chambre."); }
        void LeaveHotel(Guest g, string why = null) { var b = ResOf(g); if (b != null) b.st = "fini"; var s = Plan.Spots[g.spot]; g.st = "tocar"; g.why = why; g.req = null; Goto(g, s.x + 1.3, s.z); }
        public int CheckOut(Guest g, string by)
        {
            if (g.extra > 0) Pay(g.extra, "Services", $"Extras {g.name}"); Mood(g, U.Clamp(4 - g.wait * .22, -12, 4), "départ"); Vacate(g); int stars = (int)U.Clamp(Math.Round((g.sat - 12) / 18.5), 1, 5); Rate(g, stars); LeaveHotel(g); OnCheckout?.Invoke(g, stars); return stars;
        }
        void Vacate(Guest g) { if (g.room == null || !S.rooms.TryGetValue(g.room, out var r)) return; r.guest = 0; r.light = false; r.wear = U.Clamp(r.wear + .03); Dirty(g.room, .45 + g.party * .1); }

        static readonly Dictionary<string, string> Good = new Dictionary<string, string> { ["accueil"] = "Accueil d'Adam au top, on se sent attendu.", ["prix"] = "Excellent rapport qualité-prix.", ["propreté"] = "Chambre impeccable.", ["confort"] = "Chambre superbe et très confortable.", ["repas"] = "La table vaut le détour à elle seule.", ["service"] = "Toujours quelqu’un pour aider.", ["calme"] = "La cour autour du feu, un bonheur.", ["sauna"] = "Le sauna après le froid, une merveille.", ["nordique"] = "Se baigner dehors sous la neige, magique.", ["aurore"] = "Une aurore boréale au-dessus du motel, on ne l’oubliera jamais.", ["excursion"] = "Excursion inoubliable dans la neige.", ["départ"] = "Départ sans attendre." };
        static readonly Dictionary<string, string> Bad = new Dictionary<string, string> { ["accueil"] = "Trop d’attente à la réception.", ["prix"] = "Trop cher pour ce que c’est.", ["propreté"] = "Chambre pas assez propre.", ["confort"] = "Chambre trop sommaire.", ["repas"] = "Difficile de manger sur place.", ["service"] = "Ma demande est restée sans réponse.", ["température"] = "On a eu froid dans la chambre.", ["panne"] = "Des équipements en panne dans la chambre.", ["neige"] = "De la neige jusqu’aux genoux sur le parking.", ["départ"] = "Attente interminable au départ.", ["courant"] = "Coupure de courant pénible." };
        void Rate(Guest g, int stars, string txt = null)
        {
            if (txt == null)
            {
                var L = g.log.OrderByDescending(x => Math.Abs(x.v)).ToList(); var good = L.Find(x => x.v > 0); var bad = L.Find(x => x.v < 0); var parts = new List<string>();
                if (stars >= 3 && good != null && Good.TryGetValue(good.w, out var a)) parts.Add(a); if (bad != null && bad.v < -2 && stars < 5 && Bad.TryGetValue(bad.w, out var c)) parts.Add(c); if (parts.Count == 0) parts.Add(stars > 3 ? "Très bon séjour chez Adam." : "Séjour correct, sans plus."); txt = string.Join(" ", parts);
            }
            S.reviews.Insert(0, new Review { t = S.t, name = g.name, prof = g.prof, stars = stars, txt = txt }); if (S.reviews.Count > 40) S.reviews.RemoveAt(40); S.rep = U.Clamp(S.rep + (stars - S.rep) * (g.prof == "vip" ? .1 : .042), 1, 5); if (stars == 5) S.Add("five"); OnReview?.Invoke(stars);
        }
        public bool DoReq(Guest g, string by) { if (g.req == null) return false; Mood(g, 7, "service"); g.req = null; g.nreq = S.t + U.Rnd(500, 1300); S.Add("served"); if (by == "adam") Pay(U.IRnd(5, 20), "Services", $"Pourboire {g.name}"); return true; }

        // --- séjour ---
        void ChooseAct(Guest g)
        {
            double h = Temps.Hour(S.t); bool storm = S.weather.k == "tempete"; var p = Db.Profiles[g.prof];
            if (S.t >= g.@out)
            {
                if (g.sat > 84 && !g.ext && U.Rnd() < .3) { var b = ResOf(g); if (FreeRoom(g.room, b.d1, b.d1 + 1, b)) { b.d1++; g.ext = true; g.@out += 1440; Pay(b.price, "Chambres", $"Prolongation {g.name}"); Message(g.name, "Je reste une nuit de plus, on est trop bien ici."); return; } }
                g.st = "queue"; g.q = "out"; g.qt = S.t; g.qi = -1; g.wait = 0; g.act = null; return;
            }
            if (h >= 22.3 || h < 6.6) { var bed = Plan.CleanSpot(g.room, "bed", S.rooms[g.room].furn); Goto(g, bed); double w = (Temps.Day(S.t) + (h > 12 ? 1 : 0)) * 1440 + U.Rnd(6.8, 8.4) * 60; g.act = new Act { k = "sleep", until = Math.Min(w, Math.Max(S.t + 30, g.@out)), at = bed, hasAt = true }; return; }
            if (g.faim > .62)
            {
                if (S.Built("restaurant"))
                {
                    var k = MenuFor(g); var tb = FreeTable(); if (k != null && tb != null) { var s = tb.seats[0]; Goto(g, s); g.act = new Act { k = "eat", table = tb.i, recipe = k, until = S.t + 100, at = s, hasAt = true }; return; }
                    if (k == null || U.Rnd() < .5) Mood(g, -2.5, "repas");
                }
                else if (h > 11 && U.Rnd() < .5) Mood(g, -1.6, "repas"); g.faim = .05; GoRoom(g, "snack", U.Rnd(20, 40)); return;
            }
            var opt = new List<(string k, double w)> { ("room", .8) }; if (!storm) opt.Add(("cour", p.love == "calme" ? 2.4 : 1.3)); if (S.Built("sauna") && h > 9 && h < 21) opt.Add(("sauna", 1.5)); if (S.Built("nordique") && h > 9 && h < 20 && !storm) opt.Add(("nordique", p.love == "nordique" ? 3.4 : 1.7));
            if (S.excOn && h > 8.5 && h < 15.5 && !storm && !g.exc && S.excPrice < g.budget * .7) opt.Add(("excursion", p.love == "excursion" ? 4 : 1.1)); var c = U.WPick(opt, o => o.w).k;
            if (c == "room") { GoRoom(g, U.Pick(new[] { "tv", "douche", "bureau", "repos" }), U.Rnd(35, 90)); return; }
            if (c == "excursion") { Goto(g, Plan.Gate.x + 1.5, Plan.Gate.z - 3); g.act = new Act { k = "excursion" }; return; }
            var seats = c == "cour" ? Plan.CourSeats : c == "nordique" ? Plan.PoolSeats : Plan.SaunaSeats; int i = -1; for (int n = 0; n < seats.Length && i < 0; n++) if (!S.guests.Any(o => o != g && o.act != null && o.act.sid == c + n)) i = n;
            if (i < 0) { GoRoom(g, "repos", 40); return; } Goto(g, seats[i]); g.act = new Act { k = c, sid = c + i, at = seats[i], hasAt = true, until = S.t + 200, dur = U.Rnd(40, 85) };
        }
        void GoRoom(Guest g, string k, double dur) { var r = Plan.Rooms[g.room]; Pt at = r.mid; if (k == "douche") at = r.At(r.bath.shower); else if (k != "tv") { var w = S.rooms[g.room].furn.Find(x => x.k == (k == "bureau" ? "bureau" : "chevet")); if (w != null) at = new Pt(w.x, w.z); } Goto(g, at); g.act = new Act { k = k, until = S.t + 300, dur = dur, inroom = true }; }
        void ActDone(Guest g)
        {
            var a = g.act; if (a.k == "cour") { g.fun = 0; Mood(g, 1.6, "calme"); } else if (a.k == "sauna" || a.k == "nordique") { g.fun = 0; g.extra += (a.k == "sauna" ? 70 : 35) * g.party; Mood(g, 3.6, a.k); }
            else if (a.k == "excursion") { g.exc = true; double n = S.excPrice * g.party; Pay(n, "Activités", $"Excursion {g.name}"); Pay(-n * .35, "Activités", "Guide et équipement"); Mood(g, 7, "excursion"); S.Add("exc"); }
            g.act = null;
        }

        void StepGuests(double dt)
        {
            var q = QueueList(); double h = Temps.Hour(S.t); bool gone = false; for (int i = 0; i < q.Count && i < Plan.Queue.Length; i++) if (q[i].qi != i) { q[i].qi = i; Goto(q[i], Plan.Queue[i]); }
            for (int n = 0; n < S.guests.Count; n++)
            {
                var g = S.guests[n]; g.mv = false; var c = g.car; var s = Plan.Spots[g.spot];
                switch (g.st)
                {
                    case "drive":
                        c.u += dt * U.Clamp((c.path.len - c.u) * .8, 2.2, 10); OnPath(c); if (c.u < c.path.len - .05) break;
                        c.x = s.x; c.z = s.z; c.ry = s.z > 26 ? 0 : Math.PI; c.st = "park"; g.x = s.x + 1.3; g.z = s.z; g.st = "queue"; g.q = "in"; g.qt = S.t; g.qi = -1; double sv = SnowAt(s.x, s.z) + SnowAvg(); if (sv > .9) Mood(g, -sv * 5, "neige"); OnArrived?.Invoke(g); break;
                    case "leave": c.u += dt * U.Clamp(c.u + 2, 2.5, 10); OnPath(c); if (c.u >= c.path.len) { g.st = "gone"; gone = true; } break;
                    case "tocar":
                        if (!Walk(g, dt)) break; g.st = "leave"; int o = -g.side; double lane = o < 0 ? 38 : 42, sx = Math.Sign(s.x); c.st = "out"; c.u = 0; c.path = MkPath(s.x, s.z, s.x, 26 + Math.Sign(s.z - 26) * 1.5, s.x - sx * 3, 26, sx * 3, 26, 0, 28, 0, 35, o * 5, lane, o * 190, lane); break;
                    case "queue": StepQueue(g, dt); break;
                    case "act": StepStay(g, dt, h); break;
                }
            }
            if (gone) S.guests.RemoveAll(g => g.st == "gone");
        }
        void StepQueue(Guest g, double dt)
        {
            if (Walk(g, dt)) g.ry = g.qi == 0 ? -Math.PI / 2 : Math.Atan2(Plan.Client.x - g.x, Plan.Client.z - g.z); g.wait += dt; if (g.wait <= 75 * Db.Profiles[g.prof].pat) return;
            if (g.q == "out") { Mood(g, -8, "départ"); CheckOut(g, "auto"); Note($"{g.name} a laissé sa clé et réglé en partant.", "key"); return; }
            Note($"{g.name} est {(g.sex == "f" ? "repartie" : "reparti")} : trop d'attente.", "angry"); Mood(g, -30, "accueil"); Rate(g, 1, "Personne à la réception, nous sommes repartis."); var b = ResOf(g); if (b.paid) Pay(-b.price * b.nights, "Chambres", $"Remboursement {g.name}"); LeaveHotel(g);
        }
        void StepStay(Guest g, double dt, double h)
        {
            var r = S.rooms[g.room]; double hr = dt / 60; g.faim = U.Clamp(g.faim + hr * .14); g.fun = U.Clamp(g.fun + hr * .12);
            if (g.act != null && (g.act.inroom || g.act.k == "sleep")) { double ts = TempScore(g.room); if (ts < .75) Mood(g, -(1 - ts) * hr * 3.2, "température"); if (!r.plumb || !r.radOk) Mood(g, -hr * 1.1, "panne"); if (!elec) Mood(g, -hr * 1.4, "courant"); g.tacc += hr; if (ts < .75 && g.tacc > 2) { g.tacc = 0; LogSmall(g, "température", -(1 - ts) * 6.4); } }
            if (g.sat < 34 && !g.compl) { g.compl = true; var bad = g.log.OrderBy(x => x.v).FirstOrDefault(); Message(g.name, $"Je ne suis pas satisfait : {(bad != null ? bad.w : "séjour décevant")}. Que proposez-vous ?", compl: g.id); }
            if (g.req == null && S.t > g.nreq && h > 8 && h < 21.5 && g.act != null && g.act.k != "excursion" && g.act.k != "eat") { var k = U.Pick(ReqKeys); g.req = new Req { k = k, exp = S.t + 110 * Db.Profiles[g.prof].pat }; Message(g.name, $"{Label(g.room)} : {Reqs[k]}.", req: g.id); OnRequest?.Invoke(g); }
            if (g.req != null && S.t > g.req.exp) { g.req = null; g.nreq = S.t + U.Rnd(500, 1000); Mood(g, -6, "service"); Note($"La demande de {g.name} est restée sans réponse.", "angry"); }
            if (g.act == null) { ChooseAct(g); return; } var a = g.act;
            if (g.goal)
            {
                if (!Walk(g, dt)) return; if (a.hasAt && a.at.r >= 0) g.ry = a.at.r * Math.PI / 2; a.arr = true;
                if (a.k == "enter") { double d = Dirt(g.room); Mood(g, d > .08 ? -d * 42 : 5, "propreté"); Mood(g, U.Clamp((Comfort(g.room) - (g.prof == "vip" ? 66 : g.prof == "eco" ? 32 : 43) - (S.rep - 2) * 8) * .3, -14, 13), "confort"); r.light = true; g.act = null; return; }
                if (a.k == "excursion") { a.until = S.t + 210; a.away = true; return; } if (a.k == "eat") { AddFood(g, a.recipe, a.table); return; } if (a.dur > 0) a.until = S.t + a.dur; if (a.k == "sleep") r.light = false;
            }
            if (a.k == "eat") { if (a.done) { if (!a.ok) Mood(g, -6, "repas"); g.faim = 0; g.act = null; } } else if (S.t >= a.until) { if (a.k == "sleep") Dirty(g.room, .05); ActDone(g); }
        }
        /// <summary>Note une gêne lente (froid) dans le journal du client, pour qu'elle apparaisse dans son avis.</summary>
        static void LogSmall(Guest g, string why, double v) { var l = g.log.Find(x => x.w == why); if (l != null) l.v += v; else g.log.Add(new MoodLog { w = why, v = v }); }

        /// <summary>Geste commercial après une plainte.</summary>
        public bool Compensate(int guestId, bool refund) { var g = S.guests.Find(x => x.id == guestId); if (g == null || g.st != "act") return false; if (refund) { int n = (int)Math.Round(ResOf(g).price * .5); if (!Can(n)) return false; Pay(-n, "Services", $"Geste commercial {g.name}"); Mood(g, 22, "service"); } else Mood(g, 6, "service"); return true; }
    }
}
