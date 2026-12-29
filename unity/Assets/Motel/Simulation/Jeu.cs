using System;
using System.Collections.Generic;

namespace Motel
{
    /// <summary>
    /// Moteur de simulation : assemble les systèmes, un fichier par système. Aucun accès à Unity, donc testable seul en ligne de commande.
    /// L'affichage s'abonne aux événements ci-dessous et lit l'état S.
    /// </summary>
    public partial class Jeu
    {
        public readonly Etat S; public readonly Navigation nav = new Navigation(); public List<Box> cols; public bool elec = true, snowDirty = true; public double kw; public int driving, deskBusy;
        int navBudget = 3; double slow;
        public event Action<string, string> OnNote, OnMsg; public event Action<int> OnMoney, OnReview; public event Action<string> OnRoom, OnWeather, OnAch; public event Action<string, int> OnGoal; public event Action<Guest, double> OnMood; public event Action<Guest> OnArrived, OnRequest, OnServed;
        public event Action OnLayout, OnRing, OnStock, OnCrates, OnVeh, OnHired, OnAurora, OnVeillee; public event Action<Guest, int> OnCheckout; public event Action<Guest, string> OnCheckin; public event Action<string, string> OnRoomClean;

        public Jeu(Etat s = null)
        {
            bool neuf = s == null; S = s ?? Etat.Nouveau(); if (S.pool.Count == 0) RefreshPool(); if (S.daily == null) { NewDaily(); FirstGuests(); } if (S.weekly == null) NewWeekly(); Relayout();
        }
        /// <summary>La première journée est toujours vivante.</summary>
        void FirstGuests()
        {
            int p = S.prices["std"]; var a = MakeGuest("touriste"); a.nights = 2; a.budget = 460; a.d0 = 0; a.d1 = 2; a.room = "101"; a.src = "web"; a.paid = true; a.at = 8 * 60 + 75; var b = MakeGuest("couple"); b.nights = 1; b.budget = 520; b.d0 = 0; b.d1 = 1; b.room = "102"; b.src = "tel"; b.at = 15.5 * 60;
            foreach (var r in new[] { a, b }) { r.id = S.nextId++; r.type = "std"; r.price = p; r.st = "prevu"; r.exp = 1e9; S.res.Add(r); }
            Pay(p * 2, "Chambres", $"Acompte web : {a.name}");
        }
        public void Relayout() { cols = Plan.Colliders(S); nav.Build(cols); foreach (var a in S.guests) if (a.goal) a.path = null; foreach (var a in S.staff) if (a.goal) a.path = null; OnLayout?.Invoke(); }

        /// <summary>Avance la simulation de dt minutes de jeu.</summary>
        public void Step(double dt)
        {
            int d0 = Temps.Day(S.t); double h0 = Temps.Hour(S.t); S.t += dt; navBudget = 1;
            if (Temps.Day(S.t) != d0) CloseDay(d0); if (h0 < 6 && Temps.Hour(S.t) >= 6) Morning(Temps.Day(S.t));
            StepGuests(dt); StepStaff(dt);
            if ((slow += dt) >= 1) { double e = slow; slow = 0; StepOrders(e); StepBookings(e); StepRooms(e); StepSnow(e); StepFood(); StepProjects(); StepWeather(); StepEvents(); StepGoals(); }
        }
        public void Run(double min, double h = .25) { int n = (int)(min / h); for (int i = 0; i < n; i++) Step(h); }
        public void Note(string t, string icon = "bell") => OnNote?.Invoke(t, icon);
        void Message(string from, string text, int res = 0, int compl = 0, int req = 0) { S.msgs.Insert(0, new Msg { id = S.nextId++, t = S.t, from = from, text = text, res = res, compl = compl, req = req }); if (S.msgs.Count > 40) S.msgs.RemoveRange(40, S.msgs.Count - 40); OnMsg?.Invoke(from, text); }
    }
}
