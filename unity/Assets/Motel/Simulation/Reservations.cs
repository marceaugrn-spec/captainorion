using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel
{
    /// <summary>Demande, réservations (site, téléphone, sur place) et calendrier.</summary>
    public partial class Jeu
    {
        double bkAcc = .6; public int lost;
        /// <summary>Nombre de demandes attendues par jour : dépend des prix, de la réputation, de la saison et de la météo.</summary>
        public double Demand()
        {
            var open = Plan.RoomIds.Where(id => S.rooms[id].open).ToList(); double p = 0; foreach (var id in open) p += U.Clamp(1.7 - Price(id) / Worth(id) * .85, .08, 1.5); p /= Math.Max(1, open.Count);
            return (2.1 + open.Count * .8) * (.5 + S.rep * .2) * p * Temps.Season(S.t).demand * Db.Weather[S.weather.k].demand * (S.ev != null ? S.ev.dem : 1);
        }
        Resa MakeGuest(string kind = null)
        {
            var p = kind != null ? Db.Profiles[kind] : U.WPick(Db.Profiles.Values.Where(x => x.minRep <= S.rep).ToList(), x => x.w * (x.k == "famille" && S.Built("nordique") ? 1.6 : 1));
            var used = new HashSet<string>(S.guests.Select(g => g.name).Concat(S.res.Where(b => b.st == "prevu" || b.st == "demande").Select(b => b.name))); var c = Db.GuestNames.Where(n => !used.Contains(n[0])).ToArray(); var nm = U.Pick(c.Length > 0 ? c : Db.GuestNames);
            return new Resa { name = nm[0], sex = nm[1], prof = p.k, party = U.IRnd(p.p0, p.p1), nights = U.IRnd(p.n0, p.n1), budget = (int)Math.Round(U.Rnd(p.b0, p.b1)), look = U.IRnd(0, 1000000) };
        }
        static readonly string[] OrdVip = { "suite", "chalet", "std" }, OrdAv = { "chalet", "std", "suite" }, OrdStd = { "std", "chalet", "suite" };
        public Resa Request(string src, string prof = null, int forceDay = -1)
        {
            var b = MakeGuest(prof); int d = Temps.Day(S.t); double h = Temps.Hour(S.t); int d0 = forceDay >= 0 ? forceDay : src == "direct" ? d : d + U.IRnd(h < 13 ? 0 : 1, 4); string room = null, type = null;
            foreach (var t in b.prof == "vip" ? OrdVip : b.prof == "aventure" ? OrdAv : OrdStd) { if (S.prices[t] > b.budget * 1.12) continue; var c = Plan.RoomIds.Where(id => Plan.Rooms[id].type == t && FreeRoom(id, d0, d0 + b.nights)).OrderByDescending(Comfort).ToList(); if (c.Count > 0) { room = b.prof == "eco" ? c[c.Count - 1] : c[0]; type = t; break; } }
            b.id = S.nextId++; b.d0 = d0; b.d1 = d0 + b.nights; b.room = room; b.type = type ?? "std"; b.price = S.prices[b.type]; b.src = src; b.st = "demande"; b.at = d0 * 1440 + U.Rnd(14, 19.5) * 60; b.exp = S.t + 360;
            if (src == "direct") { b.at = S.t + 1; b.st = "prevu"; S.res.Add(b); return b; } if (room == null) { lost++; return null; } if (b.at < S.t + 40) b.at = S.t + 40; S.res.Add(b);
            if (src == "web" && S.auto) { b.st = "prevu"; b.paid = true; Pay(b.price * b.nights, "Chambres", $"Acompte web : {b.name}"); }
            else { Message(b.name, $"{(src == "web" ? "Demande en ligne" : "Appel")} : {b.party} pers., {b.nights} nuit{U.S(b.nights)}, {b.price} kr la nuit.", res: b.id); OnRing?.Invoke(); }
            return b;
        }
        public bool Answer(int id, bool yes)
        {
            var b = S.res.Find(x => x.id == id); if (b == null || b.st != "demande") return false; if (!yes) { b.st = "annule"; return true; }
            if (b.room == null || !FreeRoom(b.room, b.d0, b.d1, b)) { var c = Plan.RoomIds.Find(r => Plan.Rooms[r].type == b.type && FreeRoom(r, b.d0, b.d1, b)); if (c == null) { b.st = "annule"; Note("Plus de chambre libre à ces dates.", "cal"); return false; } b.room = c; }
            b.st = "prevu"; if (b.src == "web") { b.paid = true; Pay(b.price * b.nights, "Chambres", $"Acompte web : {b.name}"); } return true;
        }
        public bool Assign(Resa b, string room) { if (!FreeRoom(room, b.d0, b.d1, b)) return false; b.room = room; return true; }
        void StepBookings(double dt)
        {
            double h = Temps.Hour(S.t); if (h > 7.5 && h < 21) { bkAcc += Demand() * dt / (13.5 * 60); while (bkAcc >= 1) { bkAcc -= U.Rnd(.7, 1.3); double r = U.Rnd(); Request(r < .5 ? "web" : r < .75 ? "tel" : h > 10 && SnowAvg() < .8 ? "direct" : "web"); } }
            foreach (var b in S.res.ToArray())
            {
                if (b.st == "demande" && S.t > b.exp) { b.st = "annule"; Note($"Demande de {b.name} expirée.", "cal"); }
                if (b.st == "prevu" && S.t >= b.at) { if (S.weather.k == "tempete" && b.src != "direct") { b.at = S.t + 45; continue; } if (Arrive(b)) b.st = "arrive"; else b.at = S.t + 25; }
            }
            if (S.res.Count > 60) { int lim = Temps.Day(S.t) - 4; S.res.RemoveAll(b => (b.st == "fini" || b.st == "annule") && b.d1 <= lim); }
        }
    }
}
