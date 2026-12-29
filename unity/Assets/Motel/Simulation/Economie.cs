using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel
{
    /// <summary>Banque, prêts, factures, bilans, commandes, véhicules et chantiers.</summary>
    public partial class Jeu
    {
        public void Pay(double amount, string cat, string label)
        {
            int n = (int)Math.Round(amount, MidpointRounding.AwayFromZero); if (n == 0) return; S.money += n; if (n > 0) S.Add("earn", n);
            S.today[cat] = (S.today.TryGetValue(cat, out var v) ? v : 0) + n; S.tx.Insert(0, new Tx { t = S.t, n = n, cat = cat, label = label }); if (S.tx.Count > 120) S.tx.RemoveRange(120, S.tx.Count - 120); OnMoney?.Invoke(n);
        }
        public bool Can(double n) => S.money >= n;
        public int LoanMax() => (int)Math.Round((5000 + S.rep * 5000) / 1000) * 1000;
        public bool Borrow(int amount) { if (S.loan != null || amount > LoanMax()) return false; S.loan = new Loan { left = (int)Math.Round(amount * 1.12), day = (int)Math.Ceiling(amount * 1.12 / 20) }; Pay(amount, "Prêt", "Prêt accordé sur 20 jours"); return true; }
        public bool Repay() { if (S.loan == null || !Can(S.loan.left)) return false; Pay(-S.loan.left, "Prêt", "Remboursement anticipé"); S.loan = null; return true; }

        public (int goods, int fee, int n) OrderCost(Dictionary<string, int> cart) { double c = 0; int n = 0; foreach (var k in cart) { c += k.Value * Db.Products[k.Key].price * Db.Products[k.Key].unit; n += k.Value; } return ((int)Math.Round(c), n > 0 ? 60 + n * 10 : 0, n); }
        public bool PlaceOrder(Dictionary<string, int> cart)
        {
            var c = OrderCost(cart); if (c.n == 0 || !Can(c.goods + c.fee)) return false; Pay(-(c.goods + c.fee), "Achats", $"Commande de {c.n} caisse{U.S(c.n)}");
            double h = Temps.Hour(S.t), eta = S.t + U.Rnd(120, 200), eh = Temps.Hour(eta); if (eh > 20 || eh < 7) eta = (Temps.Day(S.t) + (h > 7 ? 1 : 0)) * 1440 + 7.5 * 60 + U.Rnd(40);
            S.orders.Add(new Order { id = S.nextId++, cart = new Dictionary<string, int>(cart), eta = eta, st = "route" }); return true;
        }
        public int DirectPrice(string k) => (int)Math.Round(Db.Products[k].price * Db.Products[k].unit * .88);
        public bool BuyDirect(string k, int n) { int p = DirectPrice(k) * n; if (!Can(p)) return false; Pay(-p, "Achats", $"{n} × {Db.Products[k].name} au magasin"); return true; }
        public bool BuyVehicle(string k)
        {
            var d = Db.Vehicles[k]; if (!Can(d.price)) return false;
            foreach (var q in Plan.VehSpots) if (!S.veh.Any(v => U.Hypot(v.x - q.x, v.z - q.z) < 3.4)) { Pay(-d.price, "Véhicules", d.name); S.veh.Add(new Veh { id = S.nextId++, k = k, x = q.x, z = q.z, fuel = d.tank * .6 }); OnVeh?.Invoke(); return true; }
            return false;
        }
        public bool SellVehicle(int id) { var v = S.veh.Find(q => q.id == id); if (v == null || S.veh.Count < 2 || driving == id || v.cargo.Count > 0) return false; Pay(Db.Vehicles[v.k].price * .5 * (.5 + v.hp / 200), "Véhicules", $"Vente : {Db.Vehicles[v.k].name}"); S.veh.Remove(v); OnVeh?.Invoke(); return true; }

        void StepOrders(double dt)
        {
            bool bad = S.weather.k == "tempete" || SnowAvg() > .72;
            foreach (var o in S.orders)
            {
                if (o.st == "route") { if (bad) { o.late = true; o.eta += dt; } if (S.t >= o.eta) { o.st = "arrive"; o.u = 0; } }
                else if (o.st == "arrive") { if ((o.u += dt * 9) >= 260) { o.st = "decharge"; o.w = 12; Note("Livraison arrivée : range les caisses dans la réserve.", "box"); foreach (var k in o.cart) for (int i = 0; i < k.Value; i++) DropCrate(k.Key); } }
                else if (o.st == "decharge") { if ((o.w -= dt) <= 0) { o.st = "part"; o.u = 0; } }
                else if (o.st == "part") { if ((o.u += dt * 9) > 260) o.done = true; }
            }
            S.orders.RemoveAll(o => o.done);
        }
        public void DropCrate(string k) { int n = S.crates.Count; S.crates.Add(new Crate { id = S.nextId++, k = k, x = -16.4 + n % 5 * .72, z = 13.4 + n % 15 / 5 * .72, y = n / 15 * .5 }); OnCrates?.Invoke(); }
        public void StoreCrate(string k) { S.stock[k] = S.Stock(k) + Db.Products[k].unit; S.Add("crates"); OnStock?.Invoke(); }
        /// <summary>Renvoie le premier produit manquant, ou null si tout est en stock.</summary>
        public string Missing(params Need[] l) { if (l != null) foreach (var n in l) if (S.Stock(n.k) < n.n) return n.k; return null; }
        public bool Use(params Need[] l) { if (l == null || l.Length == 0) return true; if (Missing(l) != null) return false; foreach (var n in l) S.stock[n.k] -= n.n; OnStock?.Invoke(); return true; }
        public bool Use(string k, int n = 1) => Use(new Need(k, n));

        /// <summary>Raison qui empêche un chantier, ou null s'il peut démarrer.</summary>
        public string CanBuild(string k)
        {
            var b = Db.Builds[k]; if (S.built.Contains(k)) return "Déjà construit"; if (S.projects.Any(p => p.k == k)) return "Chantier en cours";
            if (b.req != null && !S.Built(b.req)) return $"Nécessite : {Db.Builds[b.req].name}"; if (b.rep > 0 && S.rep < b.rep) return $"Réputation {b.rep.ToString("0.0", U.Fr)} requise";
            if (S.Stock("materiaux") < b.mat) return $"Il faut {b.mat} matériaux (stock : {S.Stock("materiaux")})"; if (!Can(b.price)) return "Fonds insuffisants"; return null;
        }
        public bool Build(string k) { if (CanBuild(k) != null) return false; var b = Db.Builds[k]; Pay(-b.price, "Travaux", b.name); S.stock["materiaux"] -= b.mat; S.projects.Add(new Project { k = k, end = S.t + b.days * 1440 }); return true; }
        void StepProjects()
        {
            bool any = false;
            foreach (var p in S.projects) if (S.t >= p.end)
                {
                    p.done = any = true; S.built.Add(p.k); var id = Db.Builds[p.k].room;
                    if (id != null) { var r = S.rooms[id]; r.open = true; r.furn = Plan.DefaultFurniture(id); if (r.type != "std") { r.floor = "pin"; r.wall = "lambris"; } foreach (var c in Db.CleanKeys) r.d[c] = 0; }
                    Note($"Chantier terminé : {Db.Builds[p.k].name}.", "hammer"); Relayout();
                }
            if (any) S.projects.RemoveAll(p => p.done);
        }

        /// <summary>Factures et bilan à minuit.</summary>
        void CloseDay(int d)
        {
            double el = Math.Round(S.power.kwh * 1.6), wa = Math.Round(S.power.water * .06); if (el > 0) Pay(-el, "Électricité", $"Électricité : {Math.Round(S.power.kwh)} kWh"); if (wa > 0) Pay(-wa, "Eau", $"Eau : {Math.Round(S.power.water)} L"); S.power.kwh = S.power.water = 0;
            int w = S.staff.Sum(s => s.wage); if (w > 0) Pay(-w, "Salaires", $"{S.staff.Count} salaire{U.S(S.staff.Count)}");
            if (S.loan != null) { int n = Math.Min(S.loan.day, S.loan.left); Pay(-n, "Prêt", "Échéance du prêt"); S.loan.left -= n; if (S.loan.left <= 0) { S.loan = null; Note("Prêt entièrement remboursé.", "bank"); } }
            Pay(-60, "Entretien", "Taxes et assurances"); int inc = 0, o = 0; foreach (var k in S.today) if (k.Key != "Prêt") { if (k.Value > 0) inc += k.Value; else o += k.Value; }
            var open = S.rooms.Values.Where(r => r.open).ToList(); double occ = (double)open.Count(r => r.guest != 0) / open.Count;
            S.days.Add(new DayRec { d = d, inc = inc, outc = o, occ = occ, rep = S.rep, cats = S.today, money = S.money }); if (S.days.Count > 60) S.days.RemoveAt(0); S.today = new Dictionary<string, int>();
            if ((d + 1) % Db.DaysPerSeason == 0) { var l = S.days.Skip(Math.Max(0, S.days.Count - Db.DaysPerSeason)).ToList(); S.months.Add(new MonthRec { m = d / Db.DaysPerSeason, inc = l.Sum(a => a.inc), outc = l.Sum(a => a.outc), occ = l.Average(a => a.occ) }); Note("Le bilan mensuel est disponible dans Banque.", "bank"); }
            Note($"Bilan du jour : {(inc + o >= 0 ? "+" : "")}{U.Nb(inc + o)} kr.", "bank"); if (S.money < 0) { Note("Compte à découvert : 5 % d’agios par jour.", "bank"); Pay(S.money * .05, "Prêt", "Agios"); }
        }
    }
}
