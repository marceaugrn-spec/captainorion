using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel
{
    public class StoryStep { public string t, h; public int r; public Func<Jeu, bool> c; public Func<Jeu, (double, double)> p; public StoryStep(string t, string h, int r, Func<Jeu, bool> c, Func<Jeu, (double, double)> p = null) { this.t = t; this.h = h; this.r = r; this.c = c; this.p = p; } }
    public class AchD { public string k, name, desc; public Func<Jeu, bool> c; public AchD(string k, string n, string d, Func<Jeu, bool> c) { this.k = k; name = n; desc = d; this.c = c; } }

    /// <summary>Objectifs, succès, événements et météo.</summary>
    public partial class Jeu
    {
        static int Cnt(Jeu g, params string[] ids) => ids.Count(k => g.S.built.Contains(k));
        static readonly string[] Reno = { "ch103", "ch104", "ch105", "ch106" }, Chal = { "C1", "C2", "C3", "C4" };
        static StoryStep St(string t, string h, int r, string k, double n) => new StoryStep(t, h, r, g => g.S.St(k) >= n, g => (g.S.St(k), n));
        public static readonly StoryStep[] Story = {
            new StoryStep("Nettoie la chambre 102", "Entre dans la 102 et utilise les boutons de nettoyage.", 300, g => g.Dirt("102") < .05 || g.S.St("clean") >= 8), new StoryStep("Répare le radiateur de la 102", "Il est contre le mur du fond. Sans lui, la chambre gèle.", 250, g => g.S.rooms["102"].radOk),
            new StoryStep("Accueille ton premier client", "Passe derrière le comptoir quand il attend.", 300, g => g.S.St("guests") >= 1), St("Déneige le parking", "Prends la pelle à gauche de la grande porte.", 250, "snow", 12), St("Range 2 caisses dans la réserve", "Commande sur le téléphone ou achète au magasin du village.", 300, "crates", 2),
            new StoryStep("Rénove la chambre 103", "Téléphone, puis Travaux.", 500, g => g.S.Built("ch103")), St("Accueille 5 clients", null, 600, "guests", 5), new StoryStep("Embauche ton premier employé", "Téléphone, puis Personnel.", 500, g => g.S.staff.Count > 0), new StoryStep("Découvre le lac gelé de Nilas", "Prends le pick-up et suis la piste au nord-est.", 700, g => g.S.found.Contains("lac")),
            new StoryStep("Rénove 5 chambres", null, 1500, g => 2 + Cnt(g, Reno) >= 5, g => (2 + Cnt(g, Reno), 5)), new StoryStep("Ouvre La Table d'Adam", "Téléphone, Travaux, Restaurant.", 2000, g => g.S.Built("restaurant")), St("Sers 15 repas", null, 1500, "meals", 15), new StoryStep("Atteins 3 étoiles", null, 2500, g => g.S.rep >= 3, g => (Math.Round(g.S.rep, 1), 3)),
            new StoryStep("Achète un second véhicule", "À la station-service ou au téléphone.", 1500, g => g.S.veh.Count >= 2), new StoryStep("Construis un premier chalet", null, 2500, g => g.S.Built("C1")), St("Lance les excursions", "Découvre 2 lieux, puis active-les dans Statistiques.", 2500, "exc", 3), new StoryStep("Emploie 5 personnes", null, 3000, g => g.S.staff.Count >= 5, g => (g.S.staff.Count, 5)),
            new StoryStep("Construis le sauna", null, 4000, g => g.S.Built("sauna")), new StoryStep("Ouvre les deux suites", null, 5000, g => g.S.Built("ch107") && g.S.Built("ch108")), St("Accueille 60 clients", null, 5000, "guests", 60), new StoryStep("Construis le bain nordique", null, 6000, g => g.S.Built("nordique")),
            new StoryStep("Explore tous les lieux", null, 4000, g => g.S.found.Count >= Db.Places.Count, g => (g.S.found.Count, Db.Places.Count)), new StoryStep("Atteins 4 étoiles", null, 8000, g => g.S.rep >= 4, g => (Math.Round(g.S.rep, 1), 4)), new StoryStep("Construis les 4 chalets", null, 8000, g => Cnt(g, Chal) >= 4, g => (Cnt(g, Chal), 4)),
            St("Encaisse 300 000 kr au total", null, 15000, "earn", 300000), new StoryStep("Achève tous les travaux", null, 20000, g => g.S.built.Count >= Db.Builds.Count, g => (g.S.built.Count, Db.Builds.Count)), new StoryStep("Le Motel d’Adam, palace des neiges : 4,8 étoiles", null, 50000, g => g.S.rep >= 4.8, g => (Math.Round(g.S.rep, 1), 4.8)) };
        static readonly (string k, double n, string t, int r)[] Daily = { ("clean", 8, "Fais 8 tâches de ménage toi-même", 220), ("snow", 15, "Déneige 15 m³", 200), ("guests", 2, "Enregistre 2 arrivées", 260), ("crates", 3, "Fais ranger 3 caisses", 200), ("wood", 2, "Coupe 2 fois du bois mort", 240), ("fish", 2, "Pêche 2 ombles sur le lac", 280), ("photos", 2, "Photographie 2 animaux", 260), ("served", 2, "Réponds à 2 demandes de clients", 240), ("mug", 2, "Offre 2 chocolats chauds", 180) };
        static readonly (string k, double n, string t, int r)[] Weekly = { ("guests", 12, "Accueille 12 clients cette semaine", 1800), ("meals", 30, "Sers 30 repas cette semaine", 2000), ("five", 4, "Obtiens 4 avis cinq étoiles", 2200), ("earn", 15000, "Encaisse 15 000 kr cette semaine", 2000), ("km", 12, "Parcours 12 km en véhicule", 1500) };
        public static readonly AchD[] Ach = {
            new AchD("premier", "Bienvenue", "Accueillir un premier client", g => g.S.St("guests") >= 1), new AchD("cent", "Cent sourires", "Accueillir 100 clients", g => g.S.St("guests") >= 100), new AchD("cinq", "Cinq étoiles", "Recevoir un avis 5 étoiles", g => g.S.St("five") >= 1), new AchD("vingt", "On en parle", "Recevoir 25 avis 5 étoiles", g => g.S.St("five") >= 25),
            new AchD("pelle", "Maître des congères", "Déblayer 300 m³ de neige", g => g.S.St("snow") >= 300), new AchD("fee", "Doigts de fée", "Faire 100 tâches de ménage", g => g.S.St("clean") >= 100), new AchD("chef", "Chef Adam", "Servir 200 repas", g => g.S.St("meals") >= 200), new AchD("chocolat", "Chocolat chaud", "Offrir 20 chocolats chauds", g => g.S.St("mug") >= 20),
            new AchD("route", "Sur la piste", "Parcourir 50 km", g => g.S.St("km") >= 50), new AchD("carte", "Explorateur", "Découvrir tous les lieux", g => g.S.found.Count >= 6), new AchD("faune", "Naturaliste", "Compléter le carnet animalier", g => g.S.journal.Count >= 6), new AchD("peche", "Patience", "Pêcher 15 poissons", g => g.S.St("fish") >= 15),
            new AchD("equipe", "Une vraie équipe", "Employer 8 personnes", g => g.S.staff.Count >= 8), new AchD("saison", "Quatre saisons", "Tenir une année entière", g => Temps.Day(g.S.t) >= 40), new AchD("riche", "Caisse pleine", "Avoir 100 000 kr", g => g.S.money >= 100000), new AchD("palace", "Palace", "Atteindre 4,8 étoiles", g => g.S.rep >= 4.8) };

        void NewDaily() { var d = U.Pick(Daily.Where(x => x.k != "fish" || S.found.Contains("lac")).ToArray()); S.daily = new Goal { k = d.k, n = d.n, t = d.t, r = d.r, s = S.St(d.k) }; }
        void NewWeekly() { var d = U.Pick(Weekly.Where(x => x.k != "meals" || S.Built("restaurant")).ToArray()); S.weekly = new Goal { k = d.k, n = d.n, t = d.t, r = d.r, s = S.St(d.k), end = (Temps.Day(S.t) / 7 + 1) * 7 }; }
        void StepGoals()
        {
            if (S.story < Story.Length && Story[S.story].c(this)) { var s = Story[S.story++]; Pay(s.r, "Objectifs", s.t); OnGoal?.Invoke(s.t, s.r); }
            foreach (var o in new[] { S.daily, S.weekly }) if (o != null && !o.done && S.St(o.k) - o.s >= o.n) { o.done = true; Pay(o.r, "Objectifs", o.t); OnGoal?.Invoke(o.t, o.r); }
            foreach (var a in Ach) if (!S.ach.ContainsKey(a.k) && a.c(this)) { S.ach[a.k] = S.t; OnAch?.Invoke(a.name); }
        }

        void Morning(int d)
        {
            NewDaily(); if (d % 7 == 0 || S.weekly == null) NewWeekly(); RefreshPool(); if (S.ev != null && d > S.ev.d1) S.ev = null; if (d % 10 == 0 && d > 0) Note($"{Temps.Season(S.t).name} : nouvelle saison au motel.", "sun"); if (S.ev != null || d <= 1 || U.Rnd() >= .42) return;
            var k = U.WPick(new[] { "groupe", "vip", "panne", "festival", "vacances", "inspection", "tempete", "veillee" }, x => x == "groupe" ? 1.4 : x == "vip" ? (S.rep >= 3 ? 1.2 : 0) : x == "tempete" ? .8 : 1); string t; double dem = 1; int len = 0;
            switch (k)
            {
                case "groupe": t = "Un groupe de randonneurs arrive demain"; break; case "vip": t = "Une cliente VIP a entendu parler du motel"; break; case "panne": t = "Lignes givrées : coupure de courant probable cet après-midi"; break; case "festival": t = "Festival des lumières au village : forte affluence"; dem = 1.6; len = 2; break;
                case "vacances": t = "Vacances scolaires : les familles voyagent"; dem = 1.45; len = 3; break; case "inspection": t = "Visite d'inspection de l'office du tourisme demain à 11 h"; len = 1; break; case "tempete": t = "Alerte météo : blizzard en approche"; dem = .7; break; default: t = "Veillée au coin du feu dans la cour ce soir"; dem = 1.25; break;
            }
            S.ev = new EventS { k = k, t = t, dem = dem, d0 = d, d1 = d + len }; Message("Office du tourisme", t + "."); Note(t + ".", "star");
            if (k == "groupe") for (int i = 0; i < 3; i++) Request("tel", "aventure", d + 1); if (k == "vip") Request("tel", "vip", d + 1); if (k == "panne") S.ev.at = d * 1440 + U.Rnd(14, 17) * 60; if (k == "inspection") S.ev.at = (d + 1) * 1440 + 11 * 60; if (k == "tempete") S.weather.next.Insert(0, new NextW { k = "tempete", h = U.Rnd(4, 9) }); if (k == "veillee") S.ev.at = d * 1440 + 20 * 60;
        }
        /// <summary>Une belle aurore réjouit tous les clients présents.</summary>
        void StepAurora() { int d = Temps.Night(S.t); if (S.Flag("aur", -9) == d || Temps.Aurora(S) < .4) return; S.flags["aur"] = d; Note("Aurore boréale au-dessus du motel ! Lève les yeux.", "star"); foreach (var g in S.guests) if (g.room != null) Mood(g, 5, "aurore"); OnAurora?.Invoke(); }
        void StepEvents()
        {
            StepAurora(); var e = S.ev; if (e == null || e.at <= 0 || e.fired || S.t < e.at) return; e.fired = true;
            if (e.k == "panne") { S.power.cut = U.Rnd(150, 300); Note(S.Built("groupe") ? "Coupure ! Démarre le groupe électrogène." : "Coupure de courant : les chambres vont refroidir.", "bolt"); }
            if (e.k == "veillee") { foreach (var g in S.guests) if (g.room != null) Mood(g, 5, "calme"); OnVeillee?.Invoke(); }
            if (e.k == "inspection")
            {
                var o = S.rooms.Values.Where(r => r.open).ToList(); double sc = o.Sum(r => (1 - Dirt(r.id)) * .5 + Comfort(r.id) / 200 + (r.radOk && r.plumb ? 0 : -.2)) / o.Count - SnowAvg() * .25; bool ok = sc > .62; S.rep = U.Clamp(S.rep + (ok ? .15 : -.12), 1, 5);
                Pay(ok ? 1200 : -600, "Objectifs", ok ? "Prime de qualité" : "Amende d’hygiène"); Message("Office du tourisme", ok ? $"Inspection réussie ({Math.Round(sc * 100)} %). Prime de 1 200 kr." : $"Inspection ratée ({Math.Round(sc * 100)} %). Propreté, neige ou pannes à revoir.");
            }
        }
        void StepWeather()
        {
            var w = S.weather; while (w.next.Count < 6) { int si = Temps.SeasonI(S.t); var k = U.WPick(Db.Weather.Values.ToList(), x => x.w[si]).k; w.next.Add(new NextW { k = k, h = k == "tempete" || k == "forte" || k == "brume" ? U.Rnd(3, 7) : U.Rnd(5, 13) }); }
            if (S.t >= w.until) { var n = w.next[0]; w.next.RemoveAt(0); w.k = n.k; w.until = S.t + n.h * 60; OnWeather?.Invoke(w.k); if (n.k == "tempete") Note("Blizzard ! Livraisons et arrivées suspendues.", "storm"); }
        }
    }
}
