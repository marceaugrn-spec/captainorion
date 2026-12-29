using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel
{
    [Serializable] public class FurnItem { public string k; public double x, z; public int r; }
    public class Bath { public double u, v, dv; public double[] shower, toilet, sink; public bool light; }

    /// <summary>Une chambre du plan : repère local (u = profondeur depuis la porte, v = largeur).</summary>
    public class RoomPlan
    {
        public string id, type, req; public double ox, oz, D, W, doorV; public int[] Ux, Vx; public Bath bath;
        public double x0, x1, z0, z1; public Pt door, inside, outside, mid, heat, heatAt;
        public Pt At(double u, double v) => new Pt(ox + Ux[0] * u + Vx[0] * v, oz + Ux[1] * u + Vx[1] * v);
        public Pt At(double[] p) => At(p[0], p[1]);
        /// <summary>Direction locale vers quart de tour monde (0 = +z).</summary>
        public int Dir(double du, double dv) { double x = Ux[0] * du + Vx[0] * dv, z = Ux[1] * du + Vx[1] * dv; return (((int)Math.Round(Math.Atan2(x, z) / (Math.PI / 2)) % 4) + 4) % 4; }
        public bool Contains(double x, double z, double m = 0) => x > x0 - m && x < x1 + m && z > z0 - m && z < z1 + m;
    }

    public enum OpenKind { Door, Arch, Window }
    public class Opening { public double c, w, h, sill; public OpenKind kind; public string id, req; }
    public class Wall { public bool alongX; public double at, a, b, h = Plan.WallH, t = Plan.T; public List<Opening> open; public bool ext, bath; public string room, chalet; }
    public class DoorPlan { public string id, room; public double x, z, w, h; public bool alongX; }
    public class Box { public double x0, x1, z0, z1, h; public string door, fix; public bool low, furn, pool; }
    public class Table { public int i; public double x, z; public Pt[] seats; }
    public class Spot { public int i; public double x, z, ry; }

    /// <summary>Plan du motel en coordonnées monde (mètres), partagé par la simulation, les collisions et le décor 3D.</summary>
    public static class Plan
    {
        public const double WallH = 3.4, T = .3, RW = 20 / 3.0;
        public static readonly Dictionary<string, RoomPlan> Rooms = new Dictionary<string, RoomPlan>();
        public static readonly List<string> RoomIds = new List<string>();
        public static readonly List<Wall> Walls = new List<Wall>();
        public static readonly Dictionary<string, DoorPlan> Doors = new Dictionary<string, DoorPlan>();

        // --- points clés ---
        public static readonly Pt Spawn = new Pt(1.5, 14.5), Desk = new Pt(-3.1, 8), Clerk = new Pt(-4.3, 8), Client = new Pt(-1.8, 8), Mug = new Pt(4.9, 5.2), Store = new Pt(-11.5, 6.2), Delivery = new Pt(-14, 14.4), Bed = new Pt(-16.6, 10.4),
            Gate = new Pt(0, 36), StaffDoor = new Pt(-14, 13), Stove = new Pt(16.6, 7), Pass = new Pt(13.6, 8), Power = new Pt(-20.4, 7), Fuse = new Pt(-16.9, 4.6), Fire = new Pt(0, -6), Garage = new Pt(-36, 20), Sauna = new Pt(0, -20), Pool = new Pt(31, 18.5), Turbine = new Pt(-29, -8), Hearth = new Pt(5.2, 10.2), Rack = new Pt(-4.7, 12.9);
        public static readonly Pt[] Queue = P(-1.8, 8, -1.5, 9.4, -.4, 10.3, 1.2, 10.4, 1.6, 9, 1.7, 7.6, 1.2, 13.6, 2.6, 14);
        public static readonly Pt[] CourSeats = { new Pt(-5.6, -1.6, 1), new Pt(-5.6, -10.4, 1), new Pt(5.6, -1.6, 3), new Pt(5.6, -10.4, 3), new Pt(-1.8, -9.2, 0), new Pt(1.8, -9.2, 0), new Pt(-1.8, -2.8, 2), new Pt(1.8, -2.8, 2) };
        public static readonly Pt[] PoolSeats = { new Pt(25.2, 15.2, 0), new Pt(27.6, 15.2, 0), new Pt(34.4, 15.2, 0), new Pt(36.8, 15.2, 0) };
        public static readonly Pt[] SaunaSeats = { new Pt(-4.6, -20, 1), new Pt(-4.6, -22, 1), new Pt(4.6, -20, 3), new Pt(4.6, -22, 3) };
        public static readonly Table[] Tables = P(8.3, 5.9, 11.2, 5.9, 8.3, 10.3, 11.2, 10.3, -7.6, -5.9, 7.6, -5.9).Select((p, i) => new Table { i = i, x = p.x, z = p.z, seats = i < 4 ? new[] { new Pt(p.x - .85, p.z, 1), new Pt(p.x + .85, p.z, 3) } : new[] { new Pt(p.x, p.z - .85, 0), new Pt(p.x, p.z + .85, 2) } }).ToArray();
        public static readonly Spot[] Spots = P(7, 21, 10.5, 21, 14, 21, 17.5, 21, 14, 31, 17.5, 31, 7, 31, 10.5, 31, 21, 21, 21, 31, -7, 31, -10.5, 31).Select((p, i) => new Spot { i = i, x = p.x, z = p.z, ry = p.z < 26 ? Math.PI : 0 }).ToArray();
        public static readonly Pt[] VehSpots = P(-18, 21, -21.7, 21, -25.4, 21, -27, 30, -36, 20, -32.4, 20);
        /// <summary>Zone à déneiger : origine, nombre de cases et taille d'une case.</summary>
        public const double SnowX0 = -24, SnowZ0 = 12.5, SnowS = 2; public const int SnowNx = 25, SnowNz = 14;

        static Pt[] P(params double[] v) { var o = new Pt[v.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = new Pt(v[2 * i], v[2 * i + 1]); return o; }

        static void Room(string id, string type, double ox, double oz, int ux, int uz, int vx, int vz, double D, double W, double doorV, Bath b, string req)
        {
            var r = new RoomPlan { id = id, type = type, ox = ox, oz = oz, Ux = new[] { ux, uz }, Vx = new[] { vx, vz }, D = D, W = W, doorV = doorV, bath = b, req = req };
            Pt a = r.At(0, 0), c = r.At(D, W); r.x0 = Math.Min(a.x, c.x); r.x1 = Math.Max(a.x, c.x); r.z0 = Math.Min(a.z, c.z); r.z1 = Math.Max(a.z, c.z);
            r.door = r.At(0, doorV); r.inside = r.At(1.2, doorV); r.outside = r.At(-1.1, doorV); r.mid = r.At(D * .45, W * .55);
            bool ch = type == "chalet"; double hu = ch ? .62 : D - .24, hv = ch ? .62 : type == "suite" ? 4.6 : W * .7;
            r.heat = r.At(hu, hv); r.heatAt = ch ? r.At(1.35, 1.3) : r.At(D - .95, hv);
            Rooms[id] = r; RoomIds.Add(id);
        }
        static double[] A(double a, double b) => new[] { a, b };
        static Wall Wa(bool alongX, double at, double a, double b, params Opening[] open) { var w = new Wall { alongX = alongX, at = at, a = a, b = b, open = open.ToList() }; Walls.Add(w); return w; }
        static Opening Door(double c, double w, string id, double h = 2.3) => new Opening { c = c, w = w, h = h, kind = OpenKind.Door, id = id };
        static Opening Arch(double c, double w, double h, string id = null, string req = null) => new Opening { c = c, w = w, h = h, kind = OpenKind.Arch, id = id, req = req };
        static Opening Win(double c, double w = 1.2) => new Opening { c = c, w = w, h = 2.35, sill = 1, kind = OpenKind.Window };

        static Plan()
        {
            Bath std = new Bath { u = 5.2, v = 2.8, dv = 1.4, shower = A(7.25, .8), toilet = A(7.45, 2.2), sink = A(5.9, .38) }, sui = new Bath { u = 4.6, v = 3.2, dv = 1.6, shower = A(7.2, .9), toilet = A(7.45, 2.5), sink = A(5.4, .38) }, cha = new Bath { u = 4, v = 1.9, dv = .95, shower = A(5.3, .7), toilet = A(5.45, 1.5), sink = A(4.35, .35), light = true };
            for (int i = 0; i < 3; i++) { Room("10" + (1 + i), "std", -10, 4 - RW * i, -1, 0, 0, -1, 8, RW, 1.2, std, i > 1 ? "ch103" : null); Room("10" + (4 + i), "std", 10, 4 - RW * i, 1, 0, 0, -1, 8, RW, 1.2, std, "ch10" + (4 + i)); }
            Room("107", "suite", -18, -16, 0, -1, 1, 0, 8, 12, 10, sui, "ch107"); Room("108", "suite", 18, -16, 0, -1, -1, 0, 8, 12, 10, sui, "ch108");
            var cz = P(31, -12, 31, 1, 43, -12, 43, 1); for (int i = 0; i < 4; i++) Room("C" + (i + 1), "chalet", cz[i].x - 3, cz[i].z - 3, 1, 0, 0, 1, 6, 6, 3.6, cha, "C" + (i + 1));

            Func<int, double> zr = i => 4 - RW * i;
            Wa(true, 12, -18, 18, Door(0, 2.4, "main", 2.75), Door(-14, 1.4, "service"), Win(-9), Win(9, 1.6), Win(14, 1.6)).ext = true;
            Wa(true, 4, -18, 18, Arch(0, 4, 2.9, "hall"), Door(-8, 1.1, "office2"), Arch(8, 1.6, 2.6, "resto2", "restaurant"));
            Wa(false, -6, 4, 12, Door(8, 1.1, "office")); Wa(false, 6, 4, 12, Arch(8, 1.8, 2.6, "resto", "restaurant"));
            foreach (var x in new[] { -18.0, 18 }) Wa(false, x, -24, 12, Win(zr(0) - 4.7), Win(zr(1) - 4.7), Win(zr(2) - 4.7), Win(-20), Win(8.2)).ext = true;
            for (int s = 0; s < 2; s++) Wa(false, s == 0 ? -10 : 10, -16, 4, Enumerable.Range(0, 3).Select(i => Door(zr(i) - 1.2, 1.1, "r10" + ((s == 0 ? 1 : 4) + i))).ToArray());
            for (int i = 1; i < 3; i++) { Wa(true, zr(i), -18, -10); Wa(true, zr(i), 10, 18); }
            Wa(true, -16, -18, 18, Door(-8, 1.1, "r107"), Arch(0, 1.8, 2.6, "sauna", "sauna"), Door(8, 1.1, "r108")); Wa(false, -6, -24, -16); Wa(false, 6, -24, -16);
            Wa(true, -24, -18, 18, Win(-10, 1.6), Win(10, 1.6)).ext = true;

            foreach (var id in RoomIds)
            {
                var r = Rooms[id]; var b = r.bath; Pt p0 = r.At(b.u, 0), p1 = r.At(b.u, b.v), p2 = r.At(r.D, b.v), dc = r.At(b.u, b.dv); bool along = r.Ux[0] != 0;
                void Seg(bool ax, double at, double a, double e, params Opening[] o) { var w = Wa(ax, at, Math.Min(a, e), Math.Max(a, e), o); w.h = b.light ? 1.9 : 2.7; w.t = b.light ? .08 : .14; w.room = id; w.bath = true; }
                if (along) { Seg(false, p0.x, p0.z, p1.z, Arch(dc.z, .95, 2.1)); Seg(true, p1.z, p1.x, p2.x); } else { Seg(true, p0.z, p0.x, p1.x, Arch(dc.x, .95, 2.1)); Seg(false, p1.x, p1.z, p2.z); }
            }
            foreach (var id in new[] { "C1", "C2", "C3", "C4" })
            {
                var r = Rooms[id]; foreach (var w in new[] { Wa(false, r.x0, r.z0, r.z1, Door(r.door.z, 1.1, "r" + id, 2.15), Win(r.z0 + 1.35, 1)), Wa(false, r.x1, r.z0, r.z1, Win(r.z0 + 3.9)), Wa(true, r.z0, r.x0, r.x1), Wa(true, r.z1, r.x0, r.x1, Win(r.x0 + 3.2)) }) { w.chalet = id; w.t = .22; w.h = 2.7; w.room = id; }
            }
            foreach (var w in Walls) foreach (var o in w.open) if (o.kind == OpenKind.Door) Doors[o.id] = new DoorPlan { id = o.id, alongX = w.alongX, x = w.alongX ? o.c : w.at, z = w.alongX ? w.at : o.c, w = o.w, h = o.h, room = o.id[0] == 'r' ? o.id.Substring(1) : null };
        }

        public static bool InMotel(double x, double z) => x > -18 && x < 18 && z > -24 && z < 12;
        public static bool InCour(double x, double z) => x > -7.2 && x < 7.2 && z > -13.2 && z < 1.2;
        public static RoomPlan ChaletAt(Etat S, double x, double z) { if (x < 27 || x > 47 || z > 5) return null; for (int i = 1; i < 5; i++) { var r = Rooms["C" + i]; if (S.Built(r.req) && r.Contains(x, z)) return r; } return null; }
        public static Box FurnBox(FurnItem f) { var d = Db.Furn[f.k]; bool q = f.r % 2 != 0; double w = q ? d.d : d.w, h = q ? d.w : d.d; return new Box { x0 = f.x - w / 2, x1 = f.x + w / 2, z0 = f.z - h / 2, z1 = f.z + h / 2, low = d.h < 1.5, furn = true, h = d.h }; }

        public static List<FurnItem> DefaultFurniture(string id)
        {
            var r = Rooms[id]; var o = new List<FurnItem>(); double W = r.W;
            void Put(string k, double u, double v, double du, double dv) { var p = r.At(u, v); o.Add(new FurnItem { k = k, x = Math.Round(p.x, 2), z = Math.Round(p.z, 2), r = r.Dir(du, dv) }); }
            if (r.type == "std")
            {
                Put("lit1", 5.7, W - 1.25, 0, -1); Put("chevet", 4.5, W - .4, 0, -1); Put("chevet", 7, W - .4, 0, -1); Put("bureau", 2.3, W - .5, 0, -1); Put("chaise", 2.3, W - 1.05, 0, 1); Put("corbeille", 3.4, W - .4, 0, -1);
                Put("armoire1", .55, 4.6, 1, 0); Put("tv1", 6.5, 3.15, 0, 1); Put("lampe", .6, W - .5, 1, 0); Put("tapis1", 3.6, 4.1, 0, 1);
            }
            else if (r.type == "suite")
            {
                Put("lit2", 6.7, 7.4, -1, 0); Put("chevet", 7.65, 6.1, -1, 0); Put("chevet", 7.65, 8.7, -1, 0); Put("armoire1", 7.55, 10.9, -1, 0); Put("bureau", .55, 5.2, 1, 0); Put("chaise", 1.15, 5.2, -1, 0); Put("corbeille", .4, 4.2, 1, 0); Put("tv2", .4, 7.6, 1, 0);
                Put("banquette", 1.9, .75, 0, 1); Put("tableB", 1.9, 1.9, 0, 1); Put("tapis2", 3.6, 7.4, 1, 0); Put("lampe", .5, 2.9, 1, 0); Put("plante", 4.2, 11.5, 0, -1);
            }
            else
            {
                Put("lit2", 4.7, 3.9, -1, 0); Put("chevet", 5.6, 2.6, -1, 0); Put("chevet", 5.6, 5.2, -1, 0); Put("tapis2", 2.2, 3, 1, 0); Put("lanterne", .6, 5.4, 1, 0); Put("pouf", 2.2, 1.75, 0, -1); Put("tableB", 2.7, .72, 1, 0); Put("corbeille", 3.2, 5.6, 0, -1); Put("armoire1", 2, 5.6, 0, -1);
            }
            return o;
        }

        /// <summary>Endroit où se tient l'action de nettoyage k.</summary>
        public static Pt CleanSpot(string id, string k, List<FurnItem> furn)
        {
            var r = Rooms[id]; var b = r.bath; FurnItem F(string role) => furn.Find(x => Db.Furn[x.k].role == role); Pt At(FurnItem f, Pt d) => f == null ? d : new Pt(f.x, f.z, f.r);
            switch (k)
            {
                case "bed": return At(F("bed"), r.mid);
                case "trash": return At(furn.Find(x => x.k == "corbeille"), r.inside);
                case "dust": return At(F("store") ?? F("desk") ?? F("tv"), r.mid);
                case "toilet": return r.At(b.toilet); case "shower": return r.At(b.shower); case "sink": return r.At(b.sink); case "supply": return r.At(b.sink[0], b.sink[1] + .5);
                default: return r.mid;
            }
        }

        static Box Bx(double x, double z, double w, double d, bool low = false, double h = WallH) => new Box { x0 = x - w / 2, x1 = x + w / 2, z0 = z - d / 2, z1 = z + d / 2, low = low, h = low ? 1.2 : h };

        /// <summary>Toutes les boîtes de collision actives pour un état donné.</summary>
        public static List<Box> Colliders(Etat S)
        {
            var o = new List<Box>();
            foreach (var w in Walls)
            {
                if (w.chalet != null && !S.Built(Rooms[w.chalet].req)) continue; if (w.room != null && !S.Built(Rooms[w.room].req)) continue;
                var spans = new List<(double, double)>(); double m = w.bath ? 0 : w.t / 2, a = w.a - m, end = w.b + m;
                foreach (var q in w.open.OrderBy(q => q.c))
                {
                    if (q.kind == OpenKind.Window) continue; if (q.kind == OpenKind.Arch && !S.Built(q.req)) continue; if (q.kind == OpenKind.Door && q.id[0] == 'r' && !S.Built(Rooms[q.id.Substring(1)].req)) continue;
                    spans.Add((a, q.c - q.w / 2)); a = q.c + q.w / 2;
                    if (q.kind == OpenKind.Door) { var c = w.alongX ? Bx(q.c, w.at, q.w, .12) : Bx(w.at, q.c, .12, q.w); c.door = q.id; o.Add(c); }
                }
                spans.Add((a, end));
                foreach (var (p, q) in spans) if (q - p > .02) o.Add(w.alongX ? new Box { x0 = p, x1 = q, z0 = w.at - w.t / 2, z1 = w.at + w.t / 2, h = w.h } : new Box { x0 = w.at - w.t / 2, x1 = w.at + w.t / 2, z0 = p, z1 = q, h = w.h });
            }
            o.Add(Bx(Desk.x, Desk.z, .8, 3.4, true)); o.Add(Bx(0, -6, 3.2, 3.2, true)); o.Add(Bx(4.9, 4.65, 1.6, .7, true));
            foreach (var x in new[] { -7.4, -2.6, 2.6, 7.4 }) foreach (var z in new[] { 1.4, -13.4 }) o.Add(Bx(x, z, .42, .42));
            foreach (var x in new[] { -7.4, 7.4 }) foreach (var z in new[] { -3.5, -8.5 }) o.Add(Bx(x, z, .42, .42));
            foreach (var x in new[] { -4.0, 4 }) foreach (var z in new[] { -1.2, -10.8 }) o.Add(Bx(x, z, 1.5, 1.5, true));
            o.Add(Bx(-2.9, 14.3, .3, .3)); o.Add(Bx(2.9, 14.3, .3, .3)); o.Add(Bx(3.2, 11.4, 2.1, .95, true)); o.Add(Bx(5.5, 10.2, .9, 2));
            o.Add(Bx(-12, 4.55, 5, .75, true)); o.Add(Bx(-17.5, 6.2, .7, 2.6, true)); o.Add(Bx(-16.8, 10.9, 2.2, 1.5, true)); o.Add(Bx(-9.4, 11.4, 1.6, .8, true));
            foreach (var id in RoomIds) if (S.Built(Rooms[id].req))
                {
                    var r = Rooms[id]; bool s = r.Ux[0] != 0, ch = r.type == "chalet"; var hb = Bx(r.heat.x, r.heat.z, ch ? .8 : s ? .26 : 1, ch ? .8 : s ? 1 : .26, true); hb.fix = "heat"; o.Add(hb);
                    void Fix(string k, double[] at, double w, double d) { var p = r.At(at); var c = Bx(p.x, p.z, s ? w : d, s ? d : w, true); c.fix = k; o.Add(c); }
                    Fix("shower", r.bath.shower, 1.1, 1.1); Fix("toilet", r.bath.toilet, .6, .5); Fix("sink", r.bath.sink, .7, .5);
                    foreach (var f in S.rooms[id].furn) if (Db.Furn[f.k].block) o.Add(FurnBox(f));
                }
            foreach (var f in S.furn) if (Db.Furn[f.k].block) o.Add(FurnBox(f));
            if (S.Built("restaurant")) { o.Add(Bx(14.2, 6.2, .7, 3.6, true)); o.Add(Bx(14.2, 11, .7, 1.6, true)); o.Add(Bx(17.5, 8, .7, 7, true)); foreach (var t in Tables) o.Add(Bx(t.x, t.z, .8, .8, true)); }
            if (S.Built("sauna")) { o.Add(Bx(0, -20.4, 2.2, 2.2, true)); o.Add(Bx(-5.4, -21, .8, 4.6, true)); o.Add(Bx(5.4, -21, .8, 4.6, true)); }
            if (S.Built("nordique")) { var p = Bx(31, 19.8, 11, 6.4, true); p.pool = true; o.Add(p); }
            if (S.Built("garage")) { o.Add(Bx(-43, 20, .3, 11)); o.Add(Bx(-29, 20, .3, 11)); o.Add(Bx(-36, 14.6, 14, .3)); o.Add(Bx(-41.5, 15.6, 2.6, 1.2, true)); }
            if (S.Built("groupe")) o.Add(Bx(-21.4, 8.6, 1.4, 2.2, true)); if (S.Built("eolienne")) o.Add(Bx(Turbine.x, Turbine.z, 1.3, 1.3));
            return o;
        }
    }
}
