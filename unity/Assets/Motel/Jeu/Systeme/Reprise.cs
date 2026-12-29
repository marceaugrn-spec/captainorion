using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Motel.Vue
{
    /// <summary>
    /// Reprend une partie de la première version du jeu (page web), dont l'état porte presque les mêmes noms.
    /// Ce qui est en cours de geste (tâche d'un employé, chemin d'un client) est simplement recommencé.
    /// Aucune dépendance à Unity : la conversion se teste seule, sur de vraies parties.
    /// </summary>
    public static class Reprise
    {
        static readonly JsonSerializerSettings Lecture = new JsonSerializerSettings { DateParseHandling = DateParseHandling.None, Culture = CultureInfo.InvariantCulture }, Etats = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, ObjectCreationHandling = ObjectCreationHandling.Replace, DateParseHandling = DateParseHandling.None, Culture = CultureInfo.InvariantCulture };

        /// <summary>Lit une ancienne sauvegarde { v, at, t, m, r, c : somme, s : état }. Renvoie null si elle est abîmée ou d'un autre format.</summary>
        public static Etat Lire(string brut, out DateTime quand)
        {
            quand = DateTime.MinValue; JObject b; try { b = JsonConvert.DeserializeObject<JObject>(brut, Lecture); } catch (JsonException) { return null; } string s = b?["s"]?.Type == JTokenType.String ? (string)b["s"] : null; if (s == null || Somme(s) != (string)b["c"]) return null;
            if (b["at"] != null) quand = DateTimeOffset.FromUnixTimeMilliseconds((long)(double)b["at"]).LocalDateTime; try { return Convertir(JsonConvert.DeserializeObject<JObject>(s, Lecture)); } catch (Exception e) when (e is JsonException || e is FormatException || e is InvalidCastException || e is OverflowException || e is ArgumentException) { return null; }
        }
        static string Somme(string s) { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; string r = ""; do { r = "0123456789abcdefghijklmnopqrstuvwxyz"[(int)(h % 36)] + r; h /= 36; } while (h > 0); return r; }

        static void Renommer(JObject o, string a, string b) { var v = o[a]; if (v == null) return; o.Remove(a); o[b] = v; }
        static void Ensemble(JObject o, string k) => o[k] = new JArray(o[k] is JObject d ? d.Properties().Where(p => Vrai(p.Value)).Select(p => (object)p.Name).ToArray() : new object[0]);
        static bool Vrai(JToken v) => v != null && v.Type != JTokenType.Null && (v.Type == JTokenType.Boolean ? (bool)v : v.Type != JTokenType.Integer || (long)v != 0);
        static IEnumerable<JObject> Liste(JObject o, string k) => o[k] is JArray l ? l.OfType<JObject>() : Enumerable.Empty<JObject>();

        static Etat Convertir(JObject o)
        {
            // 1. Même forme que l'état actuel
            Renommer(o, "event", "ev"); Ensemble(o, "built"); Ensemble(o, "found"); if (o["exc"] is JObject x) { o["excOn"] = Vrai(x["on"]); if (x["price"] != null) o["excPrice"] = x["price"]; o.Remove("exc"); } foreach (var d in Liste(o, "days").Concat(Liste(o, "months"))) Renommer(d, "out", "outc");
            foreach (var m in Liste(o, "msgs")) if (m["act"] is JObject a) { foreach (var k in new[] { "res", "req", "compl" }) if (a[k] != null) m[k] = a[k]; m.Remove("act"); }
            foreach (var g in Liste(o, "guests"))
            {
                But(g); g.Remove("mug"); g.Remove("chat"); if (g["act"] is JObject a) a["hasAt"] = a["at"] is JObject;
                if (g["car"]?["path"] is JObject p && p["pts"] is JArray pts) { p["xs"] = new JArray(pts.Select(q => q[0])); p["zs"] = new JArray(pts.Select(q => q[1])); p.Remove("pts"); }
            }
            foreach (var s in Liste(o, "staff")) { But(s); s.Remove("job"); s.Remove("plate"); s.Remove("p"); if ((string)s["st"] != "off") s["st"] = "idle"; }
            var S = o.ToObject<Etat>(JsonSerializer.Create(Etats)); if (S == null) return null;

            // 2. Rien d'inconnu ni de manquant
            var neuf = Etat.Nouveau(); S.v = Etat.Version; if (string.IsNullOrEmpty(S.gid)) S.gid = neuf.gid; S.flags.Remove("aurora"); S.built.RemoveWhere(k => !Db.Builds.ContainsKey(k)); S.found.RemoveWhere(k => !Db.Places.ContainsKey(k)); S.projects.RemoveAll(p => !Db.Builds.ContainsKey(p.k) || S.built.Contains(p.k));
            Garder(S.prices, neuf.prices); Garder(S.stock, neuf.stock, 0); Garder(S.menu, neuf.menu); if (S.snow == null || S.snow.Length != neuf.snow.Length) S.snow = neuf.snow; if (S.weather?.k == null || !Db.Weather.ContainsKey(S.weather.k)) S.weather = neuf.weather; S.weather.next.RemoveAll(w => !Db.Weather.ContainsKey(w.k));
            foreach (var id in Plan.RoomIds)
            {
                if (!S.rooms.TryGetValue(id, out var r) || r == null) { S.rooms[id] = neuf.rooms[id]; continue; } r.id = id; r.type = Plan.Rooms[id].type; if (!Db.Floors.ContainsKey(r.floor ?? "")) r.floor = "plancher"; if (!Db.Walls.ContainsKey(r.wall ?? "")) r.wall = "blanc"; foreach (var k in Db.CleanKeys) if (!r.d.ContainsKey(k)) r.d[k] = 0; r.furn.RemoveAll(f => !Db.Furn.ContainsKey(f.k ?? "")); r.open &= S.Built(Plan.Rooms[id].req);
            }
            foreach (var id in S.rooms.Keys.Where(k => !Plan.RoomIds.Contains(k)).ToList()) S.rooms.Remove(id); S.furn.RemoveAll(f => !Db.Furn.ContainsKey(f.k ?? "")); S.veh.RemoveAll(v => !Db.Vehicles.ContainsKey(v.k ?? "")); if (S.veh.Count == 0) S.veh = neuf.veh; foreach (var v in S.veh) Nettoyer(v.cargo); foreach (var c in S.orders) Nettoyer(c.cart); S.orders.RemoveAll(c => c.cart == null || c.cart.Count == 0); S.crates.RemoveAll(c => !Db.Products.ContainsKey(c.k ?? ""));

            // 3. Clients : chacun a sa réservation, et sa chambre s'il en occupe une
            S.guests.RemoveAll(g => g.st == null || g.st == "gone" || g.car?.path?.xs == null || !Db.Profiles.ContainsKey(g.prof ?? "") || g.spot < 0 || g.spot >= Plan.Spots.Length || !S.res.Exists(b => b.id == g.res) || g.st == "act" && (g.room == null || !S.rooms.ContainsKey(g.room))); foreach (var r in S.rooms.Values) if (r.guest != 0 && !S.guests.Exists(g => g.id == r.guest && g.room == r.id)) r.guest = 0;
            foreach (var g in S.guests) if (g.room != null && g.st != "leave" && g.st != "tocar" && S.rooms[g.room].guest == 0) S.rooms[g.room].guest = g.id;

            // 4. Employés : la tâche en cours est recommencée, la caisse portée revient devant la réserve
            S.staff.RemoveAll(s => !Db.Roles.ContainsKey(s.role ?? "")); S.pool.RemoveAll(c => !Db.Roles.ContainsKey(c.role ?? "")); foreach (var s in S.staff) { if (s.hold != null && Db.Products.ContainsKey(s.hold)) S.crates.Add(new Crate { id = S.nextId++, k = s.hold, x = -14.24, z = 13.4 }); s.hold = null; if (s.shift < 0 || s.shift >= Jeu.Shifts.Length) s.shift = 0; s.lv = Math.Max(1, Math.Min(5, s.lv)); }
            S.food.RemoveAll(f => !Db.Recipes.ContainsKey(f.k ?? "") || f.st == "fini" || f.st == "annule"); foreach (var f in S.food) { if (f.st == "porte") f.st = "pret"; if (f.st != "servi") f.by = f.by2 = 0; }

            // 5. Adam
            if (S.player == null || double.IsNaN(S.player.x) || double.IsNaN(S.player.z)) S.player = neuf.player; var c0 = S.player.carry; if (c0 != null && c0.t != "pelle" && (c0.t != "crate" && c0.t != "item" || !Db.Products.ContainsKey(c0.k ?? ""))) S.player.carry = null; if (double.IsNaN(S.rep)) S.rep = 2; S.rep = Math.Max(1, Math.Min(5, S.rep)); return S;
        }
        static void But(JObject a) { var g = a["goal"] as JArray; a["goal"] = g != null && g.Count >= 2; if (g != null && g.Count >= 2) { a["gx"] = g[0]; a["gz"] = g[1]; } a.Remove("path"); }
        static void Garder<T>(Dictionary<string, T> d, Dictionary<string, T> neuf) { foreach (var k in d.Keys.Where(k => !neuf.ContainsKey(k)).ToList()) d.Remove(k); foreach (var q in neuf) if (!d.ContainsKey(q.Key) || d[q.Key] == null) d[q.Key] = q.Value; }
        static void Garder(Dictionary<string, int> d, Dictionary<string, int> neuf, int manque) { foreach (var k in d.Keys.Where(k => !neuf.ContainsKey(k)).ToList()) d.Remove(k); foreach (var k in neuf.Keys) if (!d.ContainsKey(k)) d[k] = manque; }
        static void Nettoyer(Dictionary<string, int> d) { if (d != null) foreach (var k in d.Keys.Where(k => !Db.Products.ContainsKey(k)).ToList()) d.Remove(k); }
    }
}
