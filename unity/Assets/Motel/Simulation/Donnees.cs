using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel
{
    [Serializable] public class SeasonD { public string k, name; public double day, night, sun, demand; }
    [Serializable] public class WeatherD { public string k, name; public double snow, fall, temp, fog, wind, demand; public double[] w; }
    [Serializable] public class ProductD { public string k, name, cat; public double price; public int unit; }
    [Serializable] public class Need { public string k; public int n; public Need(string k, int n) { this.k = k; this.n = n; } }
    [Serializable] public class RecipeD { public string k, name; public int price; public double time, h0, h1, q; public Need[] needs; }
    [Serializable] public class RoleD { public string k, name, desc, req; public int wage; }
    [Serializable] public class ProfileD { public string k, name, love; public int b0, b1, n0, n1, p0, p1; public double pat, w, minRep; }
    [Serializable] public class FurnD { public string k, name, cat, role; public int price, q; public double w, d, h, c; public bool block = true, rug; }
    [Serializable] public class FinishD { public string k, name; public int price; public double c; public string col; }
    [Serializable] public class BuildD { public string k, name, cat, room, req; public int price, mat, days; public double rep; }
    [Serializable] public class VehicleD { public string k, name; public int price, cargo; public double vmax, acc, tank, use, grip, plow, w, h, l; public string col; }
    [Serializable] public class AnimalD { public string k, name; public double shy, speed; public int n, pts; public bool night, fly; }
    [Serializable] public class PlaceD { public string k, name; public double x, z, r; }
    [Serializable] public class CleanD { public string k, name; public double time; public Need[] use; }

    /// <summary>Toutes les données d'équilibrage. Le catalogue Unity (ScriptableObject) peut les remplacer au démarrage.</summary>
    public static class Db
    {
        public const int DaysPerSeason = 10;
        static Dictionary<string, T> D<T>(Func<T, string> k, params T[] l) => l.ToDictionary(k);
        static Need N(string k, int n = 1) => new Need(k, n);

        public static readonly SeasonD[] Seasons = {
            new SeasonD { k = "hiver", name = "Hiver", day = -14, night = -26, sun = 8.6, demand = 1.1 },
            new SeasonD { k = "printemps", name = "Printemps", day = -3, night = -14, sun = 13, demand = 1.1 },
            new SeasonD { k = "ete", name = "Été", day = 8, night = -1, sun = 19.5, demand = .95 },
            new SeasonD { k = "automne", name = "Automne", day = -5, night = -15, sun = 10.5, demand = 1.1 } };

        static WeatherD W(string k, string n, double snow, double fall, double temp, double fog, double wind, double dem, params double[] w) => new WeatherD { k = k, name = n, snow = snow, fall = fall, temp = temp, fog = fog, wind = wind, demand = dem, w = w };
        public static readonly Dictionary<string, WeatherD> Weather = D(x => x.k,
            W("clair", "Ciel dégagé", .0006, 0, -2, 1, .15, 1, 5, 6, 7, 5),
            W("nuages", "Nuages", .001, 0, 2, .95, .25, 1, 3, 3, 3, 3),
            W("neige", "Neige légère", .010, .5, 1, .7, .2, 1, 3, 2.2, .6, 2.6),
            W("forte", "Neige abondante", .028, 1, 0, .4, .35, .9, 1.4, .8, .1, 1),
            W("vent", "Vent et poudrerie", .012, .35, -5, .62, .7, .9, 1.4, 1.4, 1, 1.4),
            W("brume", "Brouillard givrant", .003, 0, -1, .3, .1, .9, 1, 1, 1, 1.2),
            W("tempete", "Blizzard", .05, 1, -9, .13, 1, .55, 1, .6, .1, .8));

        static ProductD Pr(string k, string n, string c, double p, int u) => new ProductD { k = k, name = n, cat = c, price = p, unit = u };
        public static readonly Dictionary<string, ProductD> Products = D(x => x.k,
            Pr("draps", "Draps", "Linge", 24, 10), Pr("serviettes", "Serviettes", "Linge", 9, 20), Pr("menage", "Produits d'entretien", "Entretien", 8, 20), Pr("savon", "Savon et accueil", "Entretien", 4, 30),
            Pr("chocolat", "Cacao et lait", "Boissons", 6, 40), Pr("cafe", "Café", "Boissons", 7, 40), Pr("eau", "Eau en bouteille", "Boissons", 3, 48), Pr("farine", "Farine et pain", "Nourriture", 5, 40),
            Pr("oeufs", "Œufs", "Nourriture", 2, 60), Pr("legumes", "Légumes racines", "Nourriture", 6, 40), Pr("viande", "Viande et poisson", "Nourriture", 20, 20), Pr("baies", "Baies et sucre", "Nourriture", 9, 30),
            Pr("bois", "Bûches", "Technique", 2.5, 40), Pr("materiaux", "Matériaux", "Technique", 45, 10), Pr("pieces", "Pièces détachées", "Technique", 90, 5), Pr("gasoil", "Gasoil (litres)", "Technique", 12, 40));

        static RecipeD Re(string k, string n, int p, double t, double h0, double h1, double q, params Need[] nd) => new RecipeD { k = k, name = n, price = p, time = t, h0 = h0, h1 = h1, q = q, needs = nd };
        public static readonly Dictionary<string, RecipeD> Recipes = D(x => x.k,
            Re("dejeuner", "Petit-déjeuner du Nord", 65, 8, 6, 11, .7, N("farine"), N("oeufs", 2), N("cafe")), Re("cafe", "Café", 18, 3, 6, 23, .5, N("cafe")), Re("chocolat", "Chocolat chaud", 22, 3, 6, 23, .6, N("chocolat")),
            Re("sandwich", "Sandwich au saumon", 45, 7, 11, 23, .6, N("farine"), N("viande")), Re("omelette", "Omelette du trappeur", 48, 7, 6, 23, .65, N("oeufs", 3), N("legumes")), Re("soupe", "Soupe de légumes", 35, 9, 11, 23, .75, N("legumes", 2), N("farine")),
            Re("plat", "Plat du jour mijoté", 110, 16, 11, 23, .9, N("viande"), N("legumes", 2)), Re("saumon", "Saumon rôti au four", 125, 18, 11, 23, 1, N("farine", 2), N("viande"), N("legumes", 3)), Re("dessert", "Tarte aux baies", 40, 6, 11, 23, .8, N("farine"), N("baies", 2)));

        static RoleD Ro(string k, string n, int w, string d, string req = null) => new RoleD { k = k, name = n, wage = w, desc = d, req = req };
        public static readonly Dictionary<string, RoleD> Roles = D(x => x.k,
            Ro("reception", "Réceptionniste", 190, "Accueille, enregistre et encaisse."), Ro("menage", "Femme ou homme de chambre", 160, "Remet les chambres en état."), Ro("cuisine", "Cuisinier", 230, "Prépare les commandes du restaurant.", "restaurant"),
            Ro("service", "Serveur", 165, "Porte les plats aux clients.", "restaurant"), Ro("technique", "Technicien", 220, "Répare radiateurs, plomberie et électricité."), Ro("mecano", "Mécanicien", 215, "Entretient les véhicules garés au motel.", "garage"),
            Ro("entretien", "Agent d'entretien", 150, "Déneige et range les livraisons."));

        static string[][] Names(string s) => s.Split(',').Select(x => { var p = x.Trim(); return new[] { p.Substring(0, p.Length - 2), p.Substring(p.Length - 1) }; }).ToArray();
        public static readonly string[][] StaffNames = Names("Freya f, Lars m, Ingrid f, Nils m, Astrid f, Mikkel m, Sanna f, Aksel m, Elsa f, Henrik m, Runa f, Bjorn m, Solveig f, Anders m, Maja f, Olav m, Signe f, Erik m, Liv f, Tore m");
        public static readonly string[][] GuestNames = Names("Samir Haddad m, Claire Dubois f, Aino Virtanen f, Jonas Weber m, Sofia Romano f, Piotr Nowak m, Kenji Mori m, Helga Brandt f, Luca Ferri m, Emma Lindqvist f, Mateo Rivas m, Marta Silva f, Grace Okafor f, Thomas Leroy m, Anja Koskinen f, Pablo Ortega m, Lucie Lambert f, Noah Peeters m, Zofia Zielinska f, Hugo Martin m, Priya Nair f, Liam Walsh m, Olivia Bennett f, Oskar Nyberg m, Aya Suzuki f, Karl Eriksen m, Nora Hansen f, Daniel Kim m, Camille Roux f, Viktor Holm m");

        static ProfileD Pf(string k, string n, int b0, int b1, int n0, int n1, int p0, int p1, double pat, double w, string love, double minRep = 0) => new ProfileD { k = k, name = n, b0 = b0, b1 = b1, n0 = n0, n1 = n1, p0 = p0, p1 = p1, pat = pat, w = w, love = love, minRep = minRep };
        public static readonly Dictionary<string, ProfileD> Profiles = D(x => x.k,
            Pf("touriste", "Touriste", 350, 620, 1, 4, 1, 2, 1, 5, "loisir"), Pf("couple", "Couple", 450, 900, 2, 4, 2, 2, 1, 4, "calme"), Pf("famille", "Famille", 420, 800, 2, 5, 3, 4, .9, 3, "nordique"),
            Pf("affaires", "Voyageur d'affaires", 500, 1000, 1, 2, 1, 1, .6, 2, "service"), Pf("aventure", "Aventurier", 280, 520, 1, 3, 1, 2, 1.4, 3, "excursion"), Pf("vip", "Client VIP", 1100, 2400, 1, 3, 1, 2, .5, .5, "luxe", 3), Pf("eco", "Client économique", 200, 380, 1, 3, 1, 2, 1.2, 3, "prix"));

        static FurnD F(string k, string n, string c, int p, double w, double d, double h, double cf, int q, string role = null, bool rug = false) => new FurnD { k = k, name = n, cat = c, price = p, w = w, d = d, h = h, c = cf, q = q, role = role, rug = rug, block = !rug };
        public static readonly Dictionary<string, FurnD> Furn = D(x => x.k,
            F("lit1", "Lit simple en fer", "Lits", 450, 1.5, 2.05, .6, 6, 1, "bed"), F("lit2", "Lit double en pin", "Lits", 1600, 1.7, 2.1, .6, 14, 2, "bed"), F("lit3", "Lit royal à baldaquin", "Lits", 4800, 2.0, 2.2, 2.3, 26, 3, "bed"),
            F("banquette", "Banquette en bois", "Canapés", 900, 2.2, .85, .7, 7, 2, "seat"), F("sofa", "Canapé en velours", "Canapés", 1900, 2.0, .9, .8, 10, 3, "seat"), F("pouf", "Pouf en laine", "Canapés", 180, .55, .55, .4, 2, 2, "seat"),
            F("tableB", "Table basse en rondin", "Tables", 420, .8, .8, .45, 3, 2), F("bureau", "Bureau en bouleau", "Tables", 600, 1.2, .55, .76, 4, 2, "desk"), F("chevet", "Table de chevet", "Tables", 160, .45, .4, .5, 1.5, 1),
            F("chaise", "Chaise en bois", "Chaises", 120, .45, .45, .9, 1, 1), F("fauteuil", "Fauteuil en fourrure", "Chaises", 520, .8, .8, .95, 5, 2, "seat"), F("armoire1", "Armoire simple", "Armoires", 480, 1.3, .55, 1.95, 4, 1, "store"), F("armoire2", "Armoire peinte nordique", "Armoires", 1500, 1.4, .6, 2.1, 9, 3, "store"),
            F("tv1", "Téléviseur 32\"", "Télévisions", 900, .9, .35, 1.15, 5, 1, "tv"), F("tv2", "Téléviseur 55\"", "Télévisions", 2600, 1.35, .4, 1.25, 10, 3, "tv"), F("lampe", "Lampadaire", "Lampes", 260, .4, .4, 1.6, 2.5, 1, "lamp"), F("lanterne", "Lanterne tempête", "Lampes", 380, .35, .35, .8, 4, 3, "lamp"),
            F("tapis1", "Tapis en laine", "Tapis", 380, 2.0, 1.4, .02, 3, 1, null, true), F("tapis2", "Grand tapis nordique", "Tapis", 1400, 2.8, 1.9, .03, 8, 3, null, true), F("plante", "Sapin en pot", "Décorations", 300, .55, .55, 1.7, 4, 2), F("vase", "Vase bleu givre", "Décorations", 220, .4, .4, .7, 3, 2),
            F("miroir", "Miroir en bois flotté", "Décorations", 650, .8, .15, 1.6, 5, 3), F("corbeille", "Corbeille", "Décorations", 40, .3, .3, .35, .5, 1), F("vasque", "Vasque en pierre", "Salle de bain", 1100, .8, .5, .9, 7, 3), F("portelinge", "Porte-serviettes", "Salle de bain", 240, .6, .25, .9, 2.5, 2),
            F("minibar", "Mini-réfrigérateur", "Cuisine", 780, .5, .5, .8, 6, 2), F("cacao", "Coin chocolat chaud", "Cuisine", 350, .5, .4, .9, 4, 2));
        public static readonly string[] FurnCats = { "Lits", "Canapés", "Tables", "Chaises", "Armoires", "Télévisions", "Lampes", "Tapis", "Décorations", "Cuisine", "Salle de bain" };

        static FinishD Fi(string k, string n, int p, double c, string col = null) => new FinishD { k = k, name = n, price = p, c = c, col = col };
        public static readonly Dictionary<string, FinishD> Floors = D(x => x.k, Fi("plancher", "Vieux plancher", 0, 0), Fi("gres", "Carreaux de grès", 900, 5), Fi("ardoise", "Ardoise chauffante", 2200, 10), Fi("pin", "Parquet de pin clair", 1700, 8));
        public static readonly Dictionary<string, FinishD> Walls = D(x => x.k, Fi("blanc", "Peinture blanche", 0, 0, "#e4e2da"), Fi("lambris", "Lambris de pin", 900, 6, "#c98f56"), Fi("bleu", "Bleu nuit", 800, 4, "#4d6d9c"), Fi("rouge", "Rouge de Falun", 800, 4, "#a8483a"), Fi("sauge", "Vert sauge", 800, 4, "#8ea38d"));

        static BuildD B(string k, string n, int p, int m, int d, string cat, string room = null, string req = null, double rep = 0) => new BuildD { k = k, name = n, price = p, mat = m, days = d, cat = cat, room = room, req = req, rep = rep };
        public static readonly Dictionary<string, BuildD> Builds = D(x => x.k,
            B("ch103", "Rénover la chambre 103", 3500, 10, 1, "Chambres", "103"), B("ch104", "Rénover la chambre 104", 4000, 10, 1, "Chambres", "104"), B("ch105", "Rénover la chambre 105", 4500, 12, 1, "Chambres", "105", "ch104"), B("ch106", "Rénover la chambre 106", 5000, 12, 1, "Chambres", "106", "ch105"),
            B("ch107", "Ouvrir la suite 107", 12000, 25, 2, "Chambres", "107", null, 2.5), B("ch108", "Ouvrir la suite 108", 14000, 25, 2, "Chambres", "108", null, 3),
            B("C1", "Chalet 1", 9000, 15, 1, "Chalets", "C1", null, 2.2), B("C2", "Chalet 2", 9500, 15, 1, "Chalets", "C2", "C1"), B("C3", "Chalet 3", 10000, 15, 1, "Chalets", "C3", "C2"), B("C4", "Chalet 4", 10500, 15, 1, "Chalets", "C4", "C3"),
            B("restaurant", "Restaurant La Table d’Adam", 15000, 30, 2, "Services"), B("sauna", "Sauna", 18000, 35, 2, "Services", null, null, 2.8), B("nordique", "Bain nordique", 26000, 40, 3, "Services", null, null, 3),
            B("parking", "Agrandir le parking", 5000, 10, 1, "Technique"), B("garage", "Garage et atelier", 9000, 20, 1, "Technique"), B("groupe", "Groupe électrogène", 6000, 4, 1, "Technique"), B("eolienne", "Éolienne", 16000, 10, 1, "Technique"), B("isolation", "Isolation en laine de bois", 8000, 20, 1, "Technique"));

        static VehicleD V(string k, string n, int p, double v, double a, double tank, double use, int cargo, double grip, string col, double w, double h, double l, double plow = 0) => new VehicleD { k = k, name = n, price = p, vmax = v, acc = a, tank = tank, use = use, cargo = cargo, grip = grip, col = col, w = w, h = h, l = l, plow = plow };
        public static readonly Dictionary<string, VehicleD> Vehicles = D(x => x.k,
            V("pickup", "Pick-up", 14000, 21, 6.5, 70, .012, 6, .8, "#b3322b", 1.9, 1.75, 4.9), V("suv", "4x4", 32000, 26, 8, 80, .013, 4, .95, "#2f5d8c", 1.95, 1.95, 4.7), V("camion", "Camion", 45000, 17, 4, 150, .024, 20, .7, "#2e6b57", 2.3, 2.9, 7),
            V("motoneige", "Motoneige", 7500, 23, 10, 18, .006, 1, 1.3, "#f0b323", 1.2, 1.3, 2.9), V("tracteur", "Tracteur", 18000, 11, 5, 90, .016, 2, 1, "#3f7d3a", 1.9, 2.4, 3.7), V("chasseneige", "Chasse-neige", 24000, 12, 5, 110, .02, 0, 1, "#e8641b", 2.4, 2.6, 5, 3.2));

        static AnimalD A(string k, string n, double shy, double sp, int c, int pts, bool night = false, bool fly = false) => new AnimalD { k = k, name = n, shy = shy, speed = sp, n = c, pts = pts, night = night, fly = fly };
        public static readonly Dictionary<string, AnimalD> Animals = D(x => x.k, A("renard", "Renard polaire", 16, 6, 2, 60), A("lievre", "Lièvre arctique", 12, 9, 3, 40), A("renne", "Renne", 14, 9, 5, 50), A("elan", "Élan", 20, 6, 2, 80), A("loup", "Loup arctique", 22, 8, 3, 100, true), A("chouette", "Harfang des neiges", 9, 8, 3, 70, false, true));

        static PlaceD L(string k, string n, double x, double z, double r) => new PlaceD { k = k, name = n, x = x, z = z, r = r };
        public static readonly Dictionary<string, PlaceD> Places = D(x => x.k, L("lac", "Lac gelé de Nilas", 78, -78, 34), L("station", "Station-service", 96, 27, 18), L("village", "Village de Norrvik", -118, 14, 40), L("meteo", "Station météo abandonnée", -92, -112, 26), L("sommet", "Mont des Aurores", 18, 158, 22), L("arche", "Arche de glace", 168, -128, 22));

        public static readonly string[] TypeKeys = { "std", "suite", "chalet" };
        public static readonly Dictionary<string, int> Prices0 = new Dictionary<string, int> { ["std"] = 320, ["suite"] = 850, ["chalet"] = 560 };
        public static readonly Dictionary<string, string> Types = new Dictionary<string, string> { ["std"] = "Chambre", ["suite"] = "Suite", ["chalet"] = "Chalet" };

        static CleanD C(string k, string n, double t, params Need[] u) => new CleanD { k = k, name = n, time = t, use = u };
        public static readonly Dictionary<string, CleanD> Clean = D(x => x.k, C("trash", "Vider la corbeille", 5), C("bed", "Changer les draps", 9, N("draps")), C("toilet", "Nettoyer les toilettes", 7, N("menage")), C("shower", "Nettoyer la douche", 7, N("menage")),
            C("sink", "Nettoyer le lavabo", 5), C("floor", "Laver le sol", 9, N("menage")), C("dust", "Dépoussiérer", 5), C("supply", "Remettre savon et serviettes", 4, N("savon"), N("serviettes", 2)));
        public static readonly string[] CleanKeys = { "trash", "bed", "toilet", "shower", "sink", "floor", "dust", "supply" };
    }
}
