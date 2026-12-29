using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Berneox.Playtest
{
    /// <summary>Zombie Survival through the eyes of the survivor, from the button that changes the view to the next run. The even seed plays it with reduced motion.</summary>
    public static partial class Program
    {
        private static void ThroughItsEyes(int seed)
        {
            bool calm = seed % 2 == 0;
            BerneoxPreferences.ReducedMotion = calm;
            Enter();
            // To get up after a fall, as the session «billetes» does.
            BerneoxWallet.Current.gifts = 1;
            SurvivalSession s = SurvivalSession.Current;
            PrototypeFollowCamera eye = Camera.main.GetComponent<PrototypeFollowCamera>();
            FirstPersonHands hands = eye.GetComponent<FirstPersonHands>();
            Transform me = s.Player.transform;
            List<PrototypeZombieEnemy> active = (List<PrototypeZombieEnemy>)s.Horde.ActiveZombies;
            s.Horde.enabled = false;
            Vector3 stand = SurvivalWorld.YardCenter + new Vector3(0f, me.position.y, -3f);
            Renderer[] skins = s.Player.GetComponentInChildren<Animation>().GetComponentsInChildren<Renderer>(true);
            ShadowCastingMode[] before = skins.Select(r => r.shadowCastingMode).ToArray();
            // Weapons come and go: what remains of the first moment is as it was, and nothing is only a shadow.
            bool AsBefore() => Enumerable.Range(0, skins.Length).All(i => !skins[i] || skins[i].shadowCastingMode == before[i])
                && s.Player.GetComponentInChildren<Animation>().GetComponentsInChildren<Renderer>(true).All(r => r.shadowCastingMode != ShadowCastingMode.ShadowsOnly);

            List<PrototypeZombieEnemy> mine = new List<PrototypeZombieEnemy>();
            void Stand(float yaw = 0f)
            {
                // Whoever comes ahead of the first horde is not in this story.
                if (!s.Horde.enabled) foreach (PrototypeZombieEnemy z in active.Where(z => !mine.Contains(z)).ToArray()) Away(z);
                s.Player.Heal(100f);
                s.Movement.Teleport(stand);
                me.rotation = Quaternion.Euler(0f, yaw, 0f);
                eye.SetTarget(me);
                player.Turn(0f, 4f - eye.Gaze);
            }
            bool Hidden() => s.Player.GetComponentInChildren<Animation>().GetComponentsInChildren<Renderer>(true).All(r => r.shadowCastingMode == ShadowCastingMode.ShadowsOnly);
            Vector3 Head() => me.position + Vector3.up * FirstPerson.EyeHeight;
            bool AtTheEyes() => Vector3.Distance(eye.transform.position, Head()) < FirstPerson.EyeAhead + 0.06f;
            PrototypeZombieEnemy Dummy(ZombieKind kind, Vector3 at, float strength = 50f)
            {
                PrototypeZombieEnemy z = Object.Instantiate(ZombieTemplate(s)).GetComponent<PrototypeZombieEnemy>();
                z.gameObject.SetActive(true);
                z.Activate(s.Horde, s.Player, kind, new RoundStrength(strength), new Vector3(at.x, stand.y + PrototypeZombieEnemy.SizeOf(kind) - 1f, at.z), false);
                z.enabled = false;
                mine.Add(z);
                active.Add(z);
                return z;
            }
            void Away(PrototypeZombieEnemy z) { active.Remove(z); z.gameObject.SetActive(false); }
            HudSight Mark() => (HudSight)typeof(PrototypeCombatHud).GetField("sight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Object.FindAnyObjectByType<PrototypeCombatHud>());

            // ---- Into its eyes ----
            Stand();
            player.Wait(0.6f);
            Shoot("a0_detras");
            Expect(!PrototypeFollowCamera.IsFirstPerson && !Mark().IsShown, "se empieza viendo desde atrás");
            player.Tap("View");
            if (calm) Expect(PrototypeFollowCamera.ShowsHands && AtTheEyes(), "con movimiento reducido la vista cambia de golpe");
            else
            {
                player.Wait(0.1f);
                float gap = Vector3.Distance(eye.transform.position, Head());
                Expect(gap > 0.5f && gap < 5.5f, $"la cámara va de una vista a la otra: está a {gap:0.0} m");
                Shoot("a1_de_camino");
            }
            player.Wait(0.4f);
            Expect(PrototypeFollowCamera.IsFirstPerson && BerneoxPreferences.FirstPerson, "el botón pone la primera persona");
            Expect(AtTheEyes(), "la cámara está en los ojos");
            Expect(Hidden() && hands.IsShown, "el cuerpo no se ve, pero deja su sombra, y hay manos");
            Expect(eye.GetComponentsInChildren<Renderer>().All(r => r.shadowCastingMode == ShadowCastingMode.Off), "las manos no dejan una segunda sombra");
            Expect(Mark().IsShown, "hay una marca en el centro");
            Shoot("a2_dentro");

            // ---- Looking and walking ----
            player.Turn(0f, -200f);
            Expect(Mathf.Abs(eye.Gaze - FirstPerson.HighestLook) < 1f, $"mira hacia arriba hasta {eye.Gaze:0} grados");
            Shoot("b1_arriba");
            player.Turn(0f, 200f);
            Expect(Mathf.Abs(eye.Gaze - FirstPerson.LowestLook) < 1f, $"y hacia abajo hasta {eye.Gaze:0}");
            Shoot("b2_abajo");
            player.Turn(0f, 3f - FirstPerson.LowestLook);
            foreach ((string name, Vector2 pad) in new[] { ("de frente", Vector2.up), ("de lado", Vector2.right), ("hacia atrás", new Vector2(0f, -1f)) })
            {
                Stand(35f);
                Vector3 from = me.position, ahead = eye.Look, side = eye.transform.right;
                ahead.y = side.y = 0f;
                Vector3 way = (ahead.normalized * pad.y + side.normalized * pad.x).normalized;
                float strides = eye.Strides, off = 0f;
                for (int i = 0; i < 24; i++) { player.Push(way, 1f); player.Wait(1f / 30f); off = Mathf.Max(off, Vector3.Distance(eye.transform.position, Head())); }
                player.StopPushing();
                Vector3 went = me.position - from;
                went.y = 0f;
                Expect(went.magnitude > 1.5f && Vector3.Dot(went.normalized, way) > 0.97f, "camina " + name);
                Expect(Mathf.Abs(Mathf.DeltaAngle(me.eulerAngles.y, eye.transform.eulerAngles.y)) < 1f, "y sigue mirando adonde mira la cámara");
                Expect(off < FirstPerson.EyeAhead + 0.06f && eye.Strides > strides, $"la cámara no se queda atrás: como mucho a {off:0.00} m de la cabeza");
                Expect(!calm || eye.StepsShare == 0f, "con movimiento reducido la vista no sube y baja con los pasos");
            }

            // ---- Work ----
            foreach (ItemId weapon in new[] { ItemId.Knife, ItemId.Bat, ItemId.Axe, ItemId.Hammer, ItemId.Bow }) if (s.Backpack.GetAmount(weapon) == 0) s.Backpack.TryAdd(weapon, 1);
            s.Backpack.TryAdd(ItemId.Arrow, 20);
            foreach ((ItemId tool, ItemId resource) in new[] { (ItemId.Axe, ItemId.Wood), (ItemId.Knife, ItemId.Stone), (ItemId.Knife, ItemId.Fiber) })
            {
                s.Combat.Equip(tool);
                ResourceNode node = SurvivalInteractable.All.OfType<ResourceNode>().Where(n => n.Resource == resource && n.isActiveAndEnabled).OrderBy(n => (n.transform.position - stand).sqrMagnitude).First();
                Vector3 to = node.InteractionPoint - stand;
                to.y = 0f;
                Vector3 beside = node.InteractionPoint - to.normalized * (node.InteractionRange - 0.5f);
                beside.y = stand.y;
                s.Movement.Teleport(beside);
                me.rotation = Quaternion.LookRotation(to, Vector3.up);
                eye.SetTarget(me);
                player.Wait(0.7f);
                Expect(s.Interactor.Target == node && Mark().State == Sight.Take, "la marca del centro dice que se puede recoger " + resource);
                int had = s.Backpack.GetAmount(resource);
                player.HoldDown("Interact");
                player.Wait(0.2f);
                Expect(Camera.main.GetComponent<FirstPersonHands>().Grip == HandMoves.GripOf(SurvivorMoves.ToolFor(resource) ?? tool), resource + ": las manos llevan " + Camera.main.GetComponent<FirstPersonHands>().Grip);
                Shoot("c_" + resource);
                player.Wait(3.2f);
                player.LetGo();
                Expect(s.Backpack.GetAmount(resource) > had, "y se recoge");
                player.Turn(180f, 0f);
                player.Wait(0.3f);
                Expect(s.Interactor.Target != node, "de espaldas ya no");
            }

            // ---- Blows ----
            foreach (ItemId? weapon in new ItemId?[] { ItemId.Knife, ItemId.Bat, ItemId.Axe, ItemId.Hammer, ItemId.Bow, null })
            {
                string name = weapon?.ToString() ?? "Manos";
                if (weapon.HasValue) s.Combat.Equip(weapon.Value);
                else
                {
                    for (int i = 0; i < SurvivalInventory.SlotCount; i++) if (!s.Backpack.GetSlot(i).IsEmpty && ItemCatalog.IsWeapon(s.Backpack.GetSlot(i).Item)) s.Backpack.TakeSlot(i);
                    s.Combat.RefreshEquipped();
                }
                Stand();
                player.Wait(3.2f);
                if (hands.Grip != HandMoves.GripOf(weapon) || !Hidden()) Log(name + ": " + hands.Grip + ", " + s.Combat.Equipped + ", " + string.Join(" ", s.Player.GetComponentInChildren<Animation>().GetComponentsInChildren<Renderer>(true).Select(r => r.name + "=" + r.shadowCastingMode)));
                Expect(hands.Grip == HandMoves.GripOf(weapon) && Hidden(), name + ": está en las manos, y el cuerpo sigue sin verse");
                Expect(Mark().State != Sight.Strike, name + ": sin nadie delante la marca no avisa");
                Shoot("d_" + name + "_0_calma");
                bool bow = weapon == ItemId.Bow;
                // The nearest one is at one side, and the one in the middle is farther: the look decides.
                PrototypeZombieEnemy centred = Dummy(ZombieKind.Colossus, stand + Vector3.forward * (bow ? 7f : 1.6f)), aside = bow ? Dummy(ZombieKind.Walker, stand + new Vector3(-3f, 0f, 3f)) : null, behind = Dummy(ZombieKind.Walker, stand + Vector3.back * 1.2f);
                float health = centred.Health, back = behind.Health, near = aside != null ? aside.Health : 0f, yaw = me.eulerAngles.y;
                player.Wait(0.5f);
                Expect(Mark().State == Sight.Strike, name + ": la marca avisa de que un golpe llegaría");
                Shoot("d_" + name + "_1_guardia");
                int steps = bow ? 1 : 3;
                float started = -1f, landed = -1f;
                void Attacked() { started = Time.time; landed = -1f; }
                s.Combat.Attacked += Attacked;
                player.HoldDown("Attack");
                for (int step = 1, tries = 0; step <= steps && tries < 200; tries++)
                {
                    player.Wait(1f / 30f);
                    if (started < 0f || landed >= 0f || centred.Health >= health) continue;
                    landed = Time.time;
                    health = centred.Health;
                    float wind = HandMoves.Blow(hands.Grip, s.Combat.Style, s.Combat.ComboStep).Contact;
                    Expect(landed - started >= wind - 0.001f && landed - started < wind + 0.05f, $"{name}: el golpe {step} llega a los {landed - started:0.00} s, cuando lo dicen las manos");
                    Expect(hands.Motion.IsBusy && Mathf.Abs(hands.Motion.Passed(Time.time) - wind) < 0.04f, name + ": y en ese instante el arma está en el centro");
                    Shoot("d_" + name + "_2_golpe" + step);
                    step++;
                    started = -1f;
                }
                player.LetGo();
                s.Combat.Attacked -= Attacked;
                Expect(landed >= 0f, name + ": lo que está en el centro recibe los golpes");
                Expect(behind.Health == back && (aside == null || aside.Health == near), name + ": y quien está al lado o detrás no");
                Expect(Mathf.Abs(Mathf.DeltaAngle(me.eulerAngles.y, yaw)) < 1f, name + ": el golpe no gira la vista");
                player.Wait(0.25f);
                Shoot("d_" + name + "_3_vuelve");
                Away(centred); Away(behind);
                if (aside != null) Away(aside);
            }

            // ---- Rolling, leaping and turning round ----
            s.Backpack.TryAdd(ItemId.Axe, 1);
            s.Combat.Equip(ItemId.Axe);
            Stand();
            player.Wait(1f);
            Vector3 start = me.position;
            float lowest = 10f;
            player.Push(Vector3.right, 1f);
            player.Wait(0.1f);
            player.HoldDown("Dodge");
            for (int i = 0; i < 15; i++) { player.Wait(1f / 30f); lowest = Mathf.Min(lowest, eye.transform.position.y - me.position.y); if (i == 6) Shoot("e1_rueda"); }
            player.LetGo();
            player.StopPushing();
            Expect(me.position.x - start.x > 2f && Mathf.Abs(Mathf.DeltaAngle(me.eulerAngles.y, 0f)) < 1f, "rueda de lado sin dejar de mirar al frente");
            Expect(calm ? lowest > FirstPerson.EyeHeight - 0.02f : lowest < FirstPerson.EyeHeight - 0.5f, $"los ojos bajan hasta {lowest:0.00} m sobre el centro del cuerpo");
            PrototypeZombieEnemy round = Dummy(ZombieKind.Colossus, me.position + Vector3.back * 1.7f);
            float whole = round.Health;
            player.HoldDown("Attack"); player.Wait(0.1f); player.LetGo();
            Expect(s.Combat.Style == BlowStyle.Spin, "al salir de la voltereta el golpe gira");
            player.Wait(0.08f); Shoot("e2_giro"); player.Wait(0.3f);
            Expect(round.Health < whole, "y alcanza a quien está detrás");
            Away(round);
            Stand();
            player.Wait(2f);
            PrototypeZombieEnemy far = Dummy(ZombieKind.Colossus, stand + Vector3.forward * 6.5f);
            whole = far.Health;
            player.HoldDown("Sprint");
            for (int i = 0; i < 16; i++) { player.Push(Vector3.forward, 1f); player.Wait(1f / 30f); }
            Shoot("e3_corre");
            Expect(calm == Mathf.Approximately(Camera.main.fieldOfView, FirstPerson.Field), $"corriendo se ven {Camera.main.fieldOfView:0} grados");
            player.LetGo();
            player.HoldDown("Attack"); player.Wait(0.1f); player.LetGo(); player.StopPushing();
            Expect(s.Combat.Style == BlowStyle.Charge, "corriendo, el golpe es una embestida");
            player.Wait(0.16f); Shoot("e4_embestida"); player.Wait(0.3f);
            Expect(far.Health < whole, "y alcanza a quien se mira");
            Away(far);

            // ---- Building ----
            foreach (ItemId item in ItemCatalog.Resources) s.Backpack.TryAdd(item, 99);
            Stand();
            player.Tap("Build");
            player.Tap("Pared");
            player.Turn(0f, 32f - eye.Gaze);
            Expect(Player.Reads("Mira al suelo donde la quieres"), "la ayuda dice cómo se elige el lugar");
            Expect(s.Shelter.State == BuildState.Ready, "la pieza cabe donde se mira: " + s.Shelter.State);
            Transform ghost = GameObject.Find("Build Ghost").transform;
            Vector3 view = Camera.main.WorldToViewportPoint(ghost.position + Vector3.up);
            Expect(view.z > 0f && Mathf.Abs(view.x - 0.5f) < 0.3f, "y se ve delante");
            Shoot("f1_construye");
            player.Tap("Place");
            player.Wait(0.15f); Shoot("f2_clava");
            Expect(s.Shelter.PieceCount == 1, "la pared queda puesta");
            player.Wait(0.8f);
            player.StopBuilding();
            player.Wait(0.3f);
            Expect(Object.FindObjectsByType<PrototypeShelterPiece>().All(p => p.GetComponentsInChildren<Renderer>().All(r => r.shadowCastingMode != ShadowCastingMode.ShadowsOnly)), "las paredes no se vuelven transparentes desde dentro");
            // Against the wall, nothing of it is behind the eyes.
            for (int i = 0; i < 30; i++) { player.Push(Vector3.forward, 1f); player.Wait(1f / 30f); }
            player.StopPushing();
            Vector3 wall = Object.FindAnyObjectByType<PrototypeShelterPiece>().transform.position;
            Expect(wall.z - eye.transform.position.z > 0.1f, $"los ojos quedan a {wall.z - eye.transform.position.z:0.00} m de la pared, delante de ella");
            player.Turn(0f, -eye.Gaze);
            Shoot("f3_pegado");

            // ---- Hit from behind, by a real one ----
            Stand(180f);
            player.Wait(0.4f);
            PrototypeZombieEnemy sneaks = Dummy(ZombieKind.Walker, stand + Vector3.forward * 1.9f, 1f);
            sneaks.enabled = true;
            player.Wait(0.1f);
            RectTransform[] edge = Object.FindObjectsByType<Image>().Where(i => i.sprite && i.sprite.name.EndsWith("marker") && i.gameObject.activeInHierarchy).Select(i => i.rectTransform).ToArray();
            Expect(edge.Any(r => r.localScale.x > 1.3f && r.anchoredPosition.y < -100f), "abajo hay una marca grande de quien viene por detrás");
            Shoot("g1_viene");
            float life = s.Player.CurrentHealth;
            for (int i = 0; i < 300 && s.Player.CurrentHealth >= life; i++) player.Wait(1f / 30f);
            player.Wait(0.05f);
            Expect(s.Player.CurrentHealth < life && s.Player.LastBlowFrom.HasValue, "golpea por la espalda");
            RectTransform hurt = Object.FindObjectsByType<RectTransform>().First(r => r.name == "Hurt Marks");
            Expect(hurt.GetComponentsInChildren<Image>().Any(i => i.gameObject.activeInHierarchy && i.rectTransform.anchoredPosition.y < -80f), "y una marca dice que el golpe vino de atrás");
            Shoot("g2_golpe_detras");
            Away(sneaks);

            // ---- Falling and getting up ----
            player.Wait(0.5f);
            s.Player.TakeDamage(10000f, me.position + Vector3.right);
            player.Wait(1f);
            Expect(!s.Player.IsAlive && !PrototypeFollowCamera.IsFirstPerson && !hands.IsShown, "al caer se ve desde fuera");
            Expect(AsBefore(), "y el cuerpo vuelve a dibujarse como antes");
            Shoot("h1_cae");
            player.Wait(1.6f);
            Expect(Player.Reads("¿Te levantas?"), "el juego pregunta si se levanta");
            player.Tap("Usar 1 billete");
            player.Wait(0.4f);
            Expect(s.Player.IsAlive && !PrototypeFollowCamera.IsFirstPerson, "se levanta visto desde fuera");
            player.Wait(PrototypePlayerHealth.GettingUpSeconds + 0.6f);
            Expect(PrototypeFollowCamera.IsFirstPerson && AtTheEyes() && Hidden(), "al levantarse vuelve a sus ojos");

            // ---- The night, with a horde ----
            s.Horde.enabled = true;
            Stand();
            foreach (ItemId weapon in new[] { ItemId.Bow, ItemId.Bat, ItemId.Hammer, ItemId.Knife }) if (s.Backpack.GetAmount(weapon) == 0) s.Backpack.TryAdd(weapon, 1);
            if (Player.Shows("Start Horde")) player.Tap("Start Horde"); else s.Horde.StartNow();
            for (int i = 0; i < 300 && (ForestSky.Night < 0.95f || active.Count < 3); i++) { s.Player.Heal(100f); player.Wait(0.1f); }
            foreach (ItemId weapon in new[] { ItemId.Axe, ItemId.Bow, ItemId.Bat, ItemId.Knife })
            {
                s.Combat.Equip(weapon);
                Stand();
                for (int i = 0; i < active.Count; i++)
                {
                    active[i].enabled = i > 0;
                    if (i < 3) active[i].transform.position = stand + new Vector3(i == 0 ? 0.1f : i == 1 ? -1.8f : 2.3f, 0f, i == 0 ? 1.7f : i == 1 ? 3f : 4.6f);
                }
                player.Wait(0.4f);
                s.Player.Heal(100f);
                Shoot("i_noche_" + weapon);
                player.HoldDown("Attack"); player.Wait(HandMoves.Blow(hands.Grip, BlowStyle.Chain, 1).Contact + 1f / 30f); Shoot("i_noche_" + weapon + "_golpe"); player.LetGo();
                player.Wait(0.4f);
                s.Player.Heal(100f);
            }
            Expect(s.Player.IsAlive, "sigue en pie");

            // ---- Out again, and remembered ----
            for (int i = 0; i < 6; i++) { player.Tap("View"); player.Wait(0.1f); }
            player.Wait(0.5f);
            Expect(PrototypeFollowCamera.IsFirstPerson && AtTheEyes(), "cambiar seis veces seguidas no rompe nada");
            player.Tap("View");
            player.Wait(0.8f);
            Expect(!PrototypeFollowCamera.IsFirstPerson && !hands.IsShown && !Mark().IsShown, "el mismo botón vuelve a la vista desde atrás");
            Expect(AsBefore() && Vector3.Distance(eye.transform.position, me.position) > 1.5f, "con el cuerpo como estaba");
            Expect(Mathf.Approximately(Camera.main.fieldOfView, 66f) && Camera.main.nearClipPlane > 0.25f, "y la cámara también");
            UnityEngine.InputSystem.Fingers.PressView();
            player.Wait(0.1f);
            Expect(!s.Movement.IsAirborne, "y esa tecla no hace nada más");
            player.Wait(0.5f);
            Expect(PrototypeFollowCamera.IsFirstPerson, "en un ordenador lo hace la tecla V");
            player.Tap("Pause"); player.Wait(0.4f); Shoot("j1_pausa");
            Expect(Player.Reads("Vista: primera persona"), "la pausa dice qué vista hay");
            player.Tap("Vista");
            Expect(Player.Reads("Vista: desde atrás") && !BerneoxPreferences.FirstPerson, "y los ajustes de la pausa");
            player.Tap("Vista");
            player.Tap("Salir al inicio"); player.Wait(0.3f); player.Tap("Aceptar"); player.Wait(3f); CollectGifts(false);
            player.Tap("Jugar"); player.Wait(3.5f);
            Expect(World.SceneName == "ZombiePrototype" && PrototypeFollowCamera.IsFirstPerson && PrototypeFollowCamera.ShowsHands, "la siguiente partida empieza en la vista que se dejó");
            Shoot("k_otra_partida");
            BerneoxPreferences.FirstPerson = false;
            BerneoxPreferences.ReducedMotion = false;
        }
    }
}
