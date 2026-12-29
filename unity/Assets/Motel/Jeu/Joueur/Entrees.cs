using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Doigt = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Motel.Vue
{
    public enum Phase { Debut, Bouge, Fin }

    /// <summary>
    /// Commandes : joystick flottant sous le pouce gauche, regard sous le droit, plusieurs doigts à la fois.
    /// Clavier, souris et manette marchent aussi (essais dans l'éditeur).
    /// </summary>
    public class Entrees : IDisposable
    {
        class Suivi { public Vector2 debut, avant; public bool ui, manche; }
        public float x, y; public bool course, courseAuto, courseBouton, regarde; public Vector2 regard; public float sensibilite = 1; public bool mancheVisible; public Vector2 mancheOrigine, mancheTete;
        /// <summary>L'interface dit si elle prend ce doigt pour elle.</summary>
        public Func<int, Phase, Vector2, bool> interfaceTouche; /// <summary>Mode décoration : tous les doigts lui reviennent.</summary>
        public Action<int, Phase, Vector2> capture; public Action<Key, bool> touche; readonly Dictionary<int, Suivi> doigts = new Dictionary<int, Suivi>(); int manche = -1; Vector2 poussee; const int Souris = 9999;
        /// <summary>Pixels d'écran par point d'interface (3 sur un iPhone 16).</summary>
        public static float Echelle => Mathf.Max(.5f, Screen.height / 393f);
        static readonly Key[] Suivies = { Key.E, Key.F, Key.G, Key.T, Key.V, Key.C, Key.R, Key.Space, Key.Enter, Key.Escape };
        public Entrees() { EnhancedTouchSupport.Enable(); }
        public void Dispose() => EnhancedTouchSupport.Disable();
        public void Relacher() { foreach (var d in doigts) if (d.Value.ui) interfaceTouche?.Invoke(d.Key, Phase.Fin, d.Value.avant); doigts.Clear(); manche = -1; poussee = Vector2.zero; mancheVisible = false; x = y = 0; regard = Vector2.zero; }

        public void Lire(bool jeu)
        {
            regard = Vector2.zero; regarde = false; foreach (var t in Doigt.activeTouches) Traiter(t.touchId, t.phase == UnityEngine.InputSystem.TouchPhase.Began ? Phase.Debut : t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled ? Phase.Fin : Phase.Bouge, t.screenPosition, jeu, true);
            var s = Mouse.current; if (s != null && Doigt.activeTouches.Count == 0) { var p = s.position.ReadValue(); if (s.leftButton.wasPressedThisFrame) Traiter(Souris, Phase.Debut, p, jeu, false); else if (s.leftButton.wasReleasedThisFrame) Traiter(Souris, Phase.Fin, p, jeu, false); else if (s.leftButton.isPressed) Traiter(Souris, Phase.Bouge, p, jeu, false); }
            Vector2 v = poussee; var k = Keyboard.current; if (k != null)
            {
                Vector2 c = new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0), (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0)); if (c != Vector2.zero) v = c;
                foreach (var q in Suivies) { if (k[q].wasPressedThisFrame) touche?.Invoke(q, true); if (k[q].wasReleasedThisFrame) touche?.Invoke(q, false); }
            }
            var g = Gamepad.current; if (g != null) { var l = g.leftStick.ReadValue(); if (l.sqrMagnitude > .02f) v = l; var r = g.rightStick.ReadValue(); if (r.sqrMagnitude > .02f) { regard += new Vector2(r.x, -r.y) * (Time.unscaledDeltaTime * 2.6f * sensibilite); regarde = true; } }
            if (v.sqrMagnitude > 1) v.Normalize(); if (!jeu) { v = Vector2.zero; regard = Vector2.zero; } x = v.x; y = v.y; course = courseBouton || k != null && k.leftShiftKey.isPressed || g != null && g.leftStickButton.isPressed || courseAuto && v.magnitude > .985f;
        }
        void Traiter(int id, Phase ph, Vector2 p, bool jeu, bool tactile)
        {
            float e = Echelle; if (ph == Phase.Debut)
            {
                var d = doigts[id] = new Suivi { debut = p, avant = p }; if (interfaceTouche != null && interfaceTouche(id, ph, p)) { d.ui = true; return; } if (capture != null) { capture(id, ph, p); return; }
                if (jeu && tactile && manche < 0 && p.x < Screen.width * .45f) { manche = id; d.manche = true; mancheOrigine = mancheTete = p; mancheVisible = true; } return;
            }
            if (!doigts.TryGetValue(id, out var s)) return; if (s.ui) interfaceTouche?.Invoke(id, ph, p);
            else if (s.manche) { var d = (p - s.debut) / (52 * e); if (d.sqrMagnitude > 1) d.Normalize(); poussee = d; mancheTete = s.debut + d * (38 * e); }
            else if (capture != null) capture(id, ph, p); else if (ph == Phase.Bouge) { var d = (p - s.avant) / e; regard += new Vector2(d.x * .0052f, -d.y * .0042f) * sensibilite; regarde = true; }
            s.avant = p; if (ph != Phase.Fin) return; doigts.Remove(id); if (id == manche) { manche = -1; poussee = Vector2.zero; mancheVisible = false; }
        }
    }
}
