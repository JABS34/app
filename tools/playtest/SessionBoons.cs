using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Berneox.Playtest
{
    public static partial class Program
    {
        /// <summary>Every boon does what its card says, and what surrounds them (choosing, fury, falling, getting up) leaves nothing behind.</summary>
        private static void Boons()
        {
            Enter();
            BoonTrials trials = new BoonTrials(SurvivalSession.Current);
            trials.Cards();
            trials.Corners();
            trials.Screens();
            trials.Fall();
            Expect(trials.Wrong.Count == 0, "ninguna regla de los dones rota: " + string.Join(" | ", trials.Wrong));
        }

        /// <summary>It does not stop at the first thing that is wrong: all of them are told at the end.</summary>
        private sealed class BoonTrials
        {
            private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
            private const float Moment = 1f / 30f;
            private const int First = 5, Second = 6;

            private readonly SurvivalSession s;
            private readonly BoonSet boons;
            private readonly SurvivorBoons power;
            private readonly List<PrototypeZombieEnemy> active;
            private readonly List<PrototypeZombieEnemy> dummies = new List<PrototypeZombieEnemy>();
            private readonly List<(PrototypeZombieEnemy Who, float Damage, bool Heavy)> hits = new List<(PrototypeZombieEnemy, float, bool)>();
            private readonly Vector3 stand;
            public readonly List<string> Wrong = new List<string>();

            public BoonTrials(SurvivalSession session)
            {
                s = session;
                boons = s.Boons;
                power = s.Player.GetComponent<SurvivorBoons>();
                active = (List<PrototypeZombieEnemy>)s.Horde.ActiveZombies;
                stand = SurvivalWorld.YardCenter + new Vector3(0f, s.Player.transform.position.y, -4f);
                // The clock of the hordes waits: who takes part is decided here.
                s.Horde.enabled = false;
                s.Horde.ZombieHit += (who, damage, heavy) => hits.Add((who, damage, heavy));
            }

            // ---- Hands ------------------------------------------------------------------------------

            private void Check(bool right, string what)
            {
                Log((right ? "bien: " : "MAL: ") + what);
                if (!right) Wrong.Add(what);
            }
            private static object Get(object of, string name)
            {
                for (Type t = of.GetType(); t != null; t = t.BaseType)
                {
                    if (t.GetField(name, Hidden) is FieldInfo f) return f.GetValue(of);
                    if (t.GetProperty(name, Hidden) is PropertyInfo p) return p.GetValue(of);
                }
                throw new InvalidOperationException("No hay nada llamado " + name);
            }
            private static void Set(object of, string name, object value)
            {
                if (of.GetType().GetField(name, Hidden) is FieldInfo f) f.SetValue(of, value);
                else of.GetType().GetProperty(name, Hidden).SetValue(of, value);
            }
            private static void Call(object of, string name) => of.GetType().GetMethod(name, Hidden).Invoke(of, null);
            private static bool Near(float a, float b, float give = 0.02f) => Mathf.Abs(a - b) <= give;
            private static object Hud => Object.FindAnyObjectByType<PrototypeCombatHud>();
            private static class Object { public static T FindAnyObjectByType<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>(); }

            /// <summary>No experience, and nothing owed.</summary>
            private void Quiet()
            {
                Set(boons, "Experience", 0);
                while (boons.Owed > 0) boons.Pass();
            }

            private void Clear()
            {
                foreach (PrototypeZombieEnemy zombie in active.ToArray()) { active.Remove(zombie); zombie.enabled = false; zombie.gameObject.SetActive(false); }
                foreach (PrototypeResourcePickup find in UnityEngine.Object.FindObjectsByType<PrototypeResourcePickup>()) UnityEngine.Object.Destroy(find.gameObject);
                foreach (MeshFilter handful in UnityEngine.Object.FindObjectsByType<MeshFilter>().Where(m => m.name == "Caltrops").ToArray()) UnityEngine.Object.Destroy(handful.gameObject);
                Array nails = (Array)Get(power, "nails");
                Array.Clear(nails, 0, nails.Length);
                Set(power, "lastHit", null);
            }

            /// <summary>As if the run had just begun, without waiting for another one.</summary>
            private void Fresh()
            {
                Quiet();
                Clear();
                int[] levels = (int[])Get(boons, "levels");
                Array.Clear(levels, 0, levels.Length);
                ((List<BoonId>)Get(boons, "carried")).Clear();
                Set(power, "blows", 0);
                if (Object.FindAnyObjectByType<SurvivorFox>() is SurvivorFox fox) { UnityEngine.Object.Destroy(fox.gameObject); Set(power, "fox", null); }
                s.Skills.Fury.Stop();
                Set(s.Skills.Fury, "Charge", 0f);
                Home();
                object vitals = Get(s.Player, "Vitals");
                Set(vitals, "MaximumHealth", 100f);
                Set(vitals, "Health", 100f);
                Set(vitals, "HasLastBreath", false);
                Set(s.Movement, "stamina", s.Movement.MaximumStamina);
                player.Wait(1.9f);
                Quiet();
                hits.Clear();
            }

            private void Home()
            {
                s.Movement.Teleport(stand);
                s.Player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                Camera.main.GetComponent<PrototypeFollowCamera>().SetTarget(s.Player.transform);
            }

            /// <summary>Learned as a player does: it is taken when it is one of the three on the table.</summary>
            private void Learn(BoonId id, int level = 1)
            {
                BoonInfo info = BoonCatalog.Get(id);
                if (info.Rarity == BoonRarity.Combined) { Learn(info.First, info.FirstLevel); Learn(info.Second, info.SecondLevel); }
                for (int tries = 0; boons.LevelOf(id) < level; tries++)
                {
                    if (tries > 4000) throw new InvalidOperationException("No sale nunca " + info.Name + " " + level);
                    boons.Grant();
                    if (boons.Offer.Contains(id)) boons.Take(id); else boons.Pass();
                }
            }

            /// <summary>One of them, as many metres to the side and ahead of the survivor, who looks along the path that leaves the yard.</summary>
            /// <param name="alive">False for one that only receives.</param>
            private PrototypeZombieEnemy Put(ZombieKind kind, float side, float ahead, float health = 50f, bool alive = false, bool lies = false)
            {
                PrototypeZombieEnemy zombie = dummies.FirstOrDefault(d => d && !active.Contains(d) && !d.gameObject.activeSelf);
                if (zombie is null)
                {
                    zombie = UnityEngine.Object.Instantiate(ZombieTemplate(s)).GetComponent<PrototypeZombieEnemy>();
                    dummies.Add(zombie);
                }
                zombie.gameObject.SetActive(true);
                Vector3 place = stand + new Vector3(-side, PrototypeZombieEnemy.SizeOf(kind) - 1f, -ahead);
                zombie.Activate(s.Horde, s.Player, kind, new RoundStrength(health), place, false, lies);
                zombie.enabled = alive;
                active.Add(zombie);
                return zombie;
            }

            /// <summary>Holds the button of the weapon until so many blows have landed. False if they do not land.</summary>
            private bool Strike(int blows, float limit = 9f)
            {
                int landed = 0;
                void Landed(int _) => landed++;
                s.Combat.HitConfirmed += Landed;
                player.HoldDown("Attack");
                for (float t = 0f; t < limit && landed < blows; t += Moment) player.Wait(Moment);
                player.LetGo();
                s.Combat.HitConfirmed -= Landed;
                return landed >= blows;
            }

            private void Hold(ItemId weapon)
            {
                if (s.Backpack.GetAmount(weapon) == 0) s.Backpack.TryAdd(weapon, 1);
                s.Combat.Equip(weapon);
            }
            private float BodySize => s.Player.GetComponent<CharacterController>().radius;
            private string Now(BoonId id) => BoonCatalog.Get(id).Name + " " + boons.LevelOf(id);
            private bool Says(BoonId id, string piece) => BoonCatalog.Get(id).Text(boons.LevelOf(id)).Contains(piece);
            private static void Picture(BoonId id, int level = 1) => Shoot("mejora_" + id + (level > 1 ? "_" + level : ""));

            private void EachLevel(BoonId id, Action<int> trial)
            {
                for (int level = 1; level <= BoonCatalog.Get(id).Levels; level++)
                {
                    Fresh();
                    Learn(id, level);
                    trial(level);
                }
            }

            // ---- The 23 cards -----------------------------------------------------------------------

            public void Cards()
            {
                Hold(ItemId.Knife);
                EachLevel(BoonId.Edge, level =>
                {
                    Put(ZombieKind.Colossus, 0f, 1.8f);
                    Strike(1);
                    float share = hits.Count == 0 ? 0f : hits[0].Damage / s.Combat.Stats.Damage;
                    Check(Near(share, 1f + 0.15f * level) && Says(BoonId.Edge, 15 * level + " %"), Now(BoonId.Edge) + ": un golpe daña x" + share.ToString("0.00"));
                    if (level == 3) Picture(BoonId.Edge);
                });

                Hold(ItemId.Hammer);
                float slow = 0f;
                EachLevel(BoonId.QuickHands, level =>
                {
                    if (level == 1) { int[] levels = (int[])Get(boons, "levels"); levels[(int)BoonId.QuickHands] = 0; Put(ZombieKind.Colossus, 0f, 1.8f); slow = Rhythm(); levels[(int)BoonId.QuickHands] = 1; player.Wait(2f); Clear(); }
                    Put(ZombieKind.Colossus, 0f, 1.8f);
                    float share = Rhythm() / slow;
                    Check(Near(share, 1f - 0.1f * level, 0.035f) && Says(BoonId.QuickHands, 10 * level + " %"), Now(BoonId.QuickHands) + ": entre golpes pasa el " + (share * 100f).ToString("0") + " % del tiempo");
                    if (level == 3) Picture(BoonId.QuickHands);
                });

                Hold(ItemId.Knife);
                EachLevel(BoonId.LongArm, level =>
                {
                    float edge = s.Combat.Stats.Reach + 0.22f * level + BodySize;
                    PrototypeZombieEnemy near = Put(ZombieKind.Walker, 0f, 0f);
                    near.transform.position = stand + new Vector3(0f, 0f, -(edge + near.BodyRadius - 0.05f));
                    bool lands = Strike(1, 1.2f);
                    near.transform.position = stand + new Vector3(0f, 0f, -(edge + near.BodyRadius + 0.05f));
                    player.Wait(1f);
                    bool passes = Strike(1, 1.2f);
                    Check(lands && !passes, Now(BoonId.LongArm) + ": llega " + (0.22f * level).ToString("0.00") + " m más lejos y no más");
                    if (level == 3) Picture(BoonId.LongArm);
                });

                Fresh();
                float jog = Pace();
                EachLevel(BoonId.Boots, level =>
                {
                    float share = Pace() / jog;
                    Check(Near(share, 1f + 0.06f * level, 0.01f) && Says(BoonId.Boots, 6 * level + " %"), Now(BoonId.Boots) + ": corre x" + share.ToString("0.00"));
                    if (level == 3) Picture(BoonId.Boots);
                });

                Fresh();
                for (int level = 1; level <= 3; level++)
                {
                    Set(Get(s.Player, "Vitals"), "Health", 20f);
                    Learn(BoonId.Endurance, level);
                    Check(s.Player.MaximumHealth == 100f + 20f * level && s.Player.CurrentHealth > 20f && Says(BoonId.Endurance, (20 * level).ToString()),
                        Now(BoonId.Endurance) + ": vida máxima " + s.Player.MaximumHealth + ", y de 20 pasa a " + s.Player.CurrentHealth);
                }
                player.Wait(0.2f); Picture(BoonId.Endurance);

                Fresh();
                (float roll, float run) = Effort();
                EachLevel(BoonId.Breath, level =>
                {
                    (float rolls, float runs) = Effort();
                    float left = 1f - 0.2f * level;
                    Check(Near(rolls / roll, left) && Near(runs / run, left, 0.03f) && Says(BoonId.Breath, 20 * level + " %"), Now(BoonId.Breath) + $": rodar cansa x{rolls / roll:0.00} y correr x{runs / run:0.00}");
                    if (level == 3) Picture(BoonId.Breath);
                });

                float[] worth = { 2f, 2.35f, 2.75f };
                EachLevel(BoonId.SureBlow, level => Sure(BoonId.SureBlow, 7 - level, worth[level - 1]));

                float pricked = 0f;
                EachLevel(BoonId.Caltrops, level =>
                {
                    PrototypeZombieEnemy beside = Put(ZombieKind.Walker, 0.8f, 2.6f, 500f);
                    player.Push(Vector3.back, 1f);
                    player.Tap("Dodge");
                    player.StopPushing();
                    player.Wait(0.8f); Picture(BoonId.Caltrops, level); player.Wait(5f + 2f * level);
                    float all = hits.Where(h => h.Who == beside).Sum(h => h.Damage);
                    int bites = hits.Count;
                    Check(bites >= 5 && all > pricked && hits.All(h => Near(h.Damage, boons.NailDamage)), Now(BoonId.Caltrops) + $": {bites} pinchazos, {all:0} de daño");
                    pricked = all;
                    hits.Clear(); player.Wait(1.5f);
                    Check(hits.Count == 0 && !UnityEngine.Object.FindObjectsByType<MeshFilter>().Any(m => m.name == "Caltrops" && m.gameObject.activeInHierarchy), Now(BoonId.Caltrops) + ": los clavos desaparecen");
                });

                float[] meal = { 26f, 32f, 40f };
                EachLevel(BoonId.Cook, level =>
                {
                    Set(Get(s.Player, "Vitals"), "Health", 20f);
                    s.Backpack.TryAdd(ItemId.Food, 1);
                    int rations = s.Backpack.GetAmount(ItemId.Food);
                    player.Wait(0.1f); player.Tap("Heal"); player.Wait(0.1f);
                    Check(Near(s.Player.CurrentHealth, 20f + meal[level - 1]) && s.Backpack.GetAmount(ItemId.Food) == rations - 1, Now(BoonId.Cook) + $": el botón de curarse da {s.Player.CurrentHealth - 20f:0} de vida y gasta una ración");
                    if (level == 3) Picture(BoonId.Cook);
                });

                float shoved = 0f, wider = 0f;
                EachLevel(BoonId.Shove, level =>
                {
                    (float damage, float radius) = Shoved();
                    Check(damage > shoved && radius > wider, Now(BoonId.Shove) + $": aparta hasta {radius:0.0} m con {damage:0} de daño, solo con el golpe fuerte");
                    shoved = damage; wider = radius;
                    Picture(BoonId.Shove, level);
                });

                float[] slower = { 30f, 42f, 55f };
                EachLevel(BoonId.LegBlow, level =>
                {
                    PrototypeZombieEnemy walker = Put(ZombieKind.Walker, 0f, 9f, 50f, true);
                    player.Wait(0.7f);
                    float pace = Speed(walker);
                    walker.TakeDamage(1f, s.Player.transform.position, 0f);
                    player.Wait(0.3f);
                    float limping = Speed(walker);
                    Picture(BoonId.LegBlow, level);
                    player.Wait(2f);
                    float after = Speed(walker);
                    Check(Near(limping / pace, 1f - slower[level - 1] / 100f, 0.03f) && Near(after / pace, 1f, 0.03f) && Says(BoonId.LegBlow, slower[level - 1] + " %"), Now(BoonId.LegBlow) + $": camina x{limping / pace:0.00} y después x{after / pace:0.00}");
                });

                float[] less = { 10f, 18f, 26f };
                EachLevel(BoonId.ThickClothes, level =>
                {
                    PrototypeZombieEnemy beside = Put(ZombieKind.Brute, 0f, 1.6f);
                    s.Player.TakeDamage(50f);
                    float lost = 100f - s.Player.CurrentHealth;
                    Check(Near(lost, 50f * (1f - less[level - 1] / 100f)) && hits.All(h => h.Who != beside) && Says(BoonId.ThickClothes, less[level - 1] + " %"), Now(BoonId.ThickClothes) + $": de 50 recibe {lost:0}");
                    player.Wait(0.05f); if (level == 3) Picture(BoonId.ThickClothes);
                });

                float[] care = { 0.35f, 0.6f, 0.9f };
                EachLevel(BoonId.FirstAid, level =>
                {
                    Set(Get(s.Player, "Vitals"), "Health", 40f);
                    player.Wait(12f);
                    float back = s.Player.CurrentHealth - 40f;
                    Check(Near(back, 12f * care[level - 1], 1.1f), Now(BoonId.FirstAid) + $": en 12 s de calma recupera {back:0}");
                    if (level == 3) Picture(BoonId.FirstAid);
                });

                Fresh();
                Learn(BoonId.LastBreath);
                PrototypeZombieEnemy hunter = Put(ZombieKind.Walker, 0f, 1.6f, 50f, true);
                s.Player.TakeDamage(5000f);
                Check(s.Player.IsAlive && Near(s.Player.CurrentHealth, 30f), BoonCatalog.Get(BoonId.LastBreath).Name + ": resiste con " + s.Player.CurrentHealth.ToString("0"));
                player.Wait(0.2f); Picture(BoonId.LastBreath);
                player.Wait(1f);
                Check(Time.timeScale == 1f && (hunter.transform.position - s.Player.transform.position).magnitude > 3f, "el último aliento aparta a los de alrededor y el tiempo vuelve a su paso");

                foreach (int level in new[] { 1, 2, 3 })
                {
                    Fresh();
                    Learn(BoonId.Fox, level);
                    PrototypeZombieEnemy prey = Put(ZombieKind.Brute, 0.5f, 4f);
                    player.Wait(2f); Picture(BoonId.Fox, level); player.Wait(1.5f);
                    float bite = new[] { 0f, 9f, 15f, 22f }[level];
                    Check(hits.Count >= 2 && hits.All(h => h.Who == prey && Near(h.Damage, bite)), Now(BoonId.Fox) + $": {hits.Count} mordiscos de {(hits.Count > 0 ? hits[0].Damage : 0f)}");
                    Check(UnityEngine.Object.FindObjectsByType<SurvivorFox>().Length == 1, "hay un solo zorro");
                }

                EachLevel(BoonId.Adrenaline, level =>
                {
                    Put(ZombieKind.Colossus, 0f, 1.8f);
                    Strike(1);
                    float gain = s.Skills.Fury.Charge / FuryMeter.PerBlow;
                    s.Skills.Fury.Add(FuryMeter.Full);
                    player.Wait(0.1f);
                    player.Tap("Fury");
                    float since = Time.time - 0.15f;
                    if (level == 3) { player.Wait(0.3f); Picture(BoonId.Adrenaline); }
                    while (s.Skills.Fury.IsActive && Time.time - since < 20f) player.Wait(Moment);
                    float lasts = Time.time - since;
                    Check(Near(lasts, 6f + 1.5f * level, 0.2f) && Near(gain, 1f + 0.2f * level) && Says(BoonId.Adrenaline, (1.5f * level).ToString("0.#").Replace('.', ',') + " s"), Now(BoonId.Adrenaline) + $": dura {lasts:0.0} s y se llena x{gain:0.0}");
                });

                float[] chance = { 0f, 0.35f, 0.6f, 0.9f };
                for (int level = 0; level <= 3; level++)
                {
                    Fresh();
                    if (level > 0) Learn(BoonId.KeenEye, level);
                    const int fallen = 160;
                    int found = 0;
                    for (int i = 0; i < fallen; i++)
                    {
                        PrototypeZombieEnemy each = Put(ZombieKind.Walker, 0f, 8f);
                        each.TakeDamage(9999f, stand, 0f);
                        each.gameObject.SetActive(false);
                        Quiet();
                    }
                    found = UnityEngine.Object.FindObjectsByType<PrototypeResourcePickup>().Length;
                    float extra = found / (float)fallen - 1f;
                    Check(Near(extra, chance[level], 0.12f), BoonCatalog.Get(BoonId.KeenEye).Name + " " + level + $": {fallen} zombis dejan {found} cosas");
                    if (level != 3) continue;
                    foreach (PrototypeResourcePickup each in UnityEngine.Object.FindObjectsByType<PrototypeResourcePickup>().Skip(14)) UnityEngine.Object.Destroy(each.gameObject);
                    player.Wait(0.1f); Picture(BoonId.KeenEye);
                }

                EachLevel(BoonId.Gatherer, level =>
                {
                    int Worked()
                    {
                        int before = s.ResourcesGathered;
                        ResourceNode bush = UnityEngine.Object.FindObjectsByType<ResourceNode>().First(n => n.Resource == ItemId.Fiber && n.IsAvailable(s));
                        Set(bush, "minimumYield", 2); Set(bush, "maximumYield", 2); Set(bush, "effortLeft", 1);
                        bush.Interact(s);
                        player.Wait(0.1f);
                        return s.ResourcesGathered - before;
                    }
                    int more = Worked();
                    int[] levels = (int[])Get(boons, "levels");
                    levels[(int)BoonId.Gatherer] = 0;
                    int plain = Worked();
                    levels[(int)BoonId.Gatherer] = level;
                    Check(more - plain == level && Says(BoonId.Gatherer, level + " más"), Now(BoonId.Gatherer) + $": saca {more} en vez de {plain}");
                    if (level == 3) Picture(BoonId.Gatherer);
                });

                float[] metres = { 2f, 3f, 4f };
                EachLevel(BoonId.PickUp, level =>
                {
                    float far = metres[level - 1];
                    int before = s.Backpack.GetAmount(ItemId.Stone);
                    PrototypeResourcePickup inside = PrototypeResourcePickup.Spawn(stand + new Vector3(0f, 0f, -(far - 0.2f)), ItemId.Stone, 2), outside = PrototypeResourcePickup.Spawn(stand + new Vector3(0f, 0f, -(far + 0.6f)), ItemId.Stone, 3);
                    player.Wait(0.3f); Picture(BoonId.PickUp, level); player.Wait(1.7f);
                    Check(!inside && outside && s.Backpack.GetAmount(ItemId.Stone) == before + 2 && Says(BoonId.PickUp, far + " metros"), Now(BoonId.PickUp) + $": recoge lo que hay a {far} m y deja lo de más lejos");
                    s.Backpack.TrySpend(ItemId.Stone, s.Backpack.GetAmount(ItemId.Stone));
                });

                Fresh();
                Learn(BoonId.MasterBlow);
                PrototypeZombieEnemy downed = Sure(BoonId.MasterBlow, 3, 3f);
                Check(hits.Any(h => h.Who == downed && h.Heavy), BoonCatalog.Get(BoonId.MasterBlow).Name + ": derriba a quien lo recibe");

                Fresh();
                Learn(BoonId.TrapMaster);
                PrototypeZombieEnemy lame = Put(ZombieKind.Walker, 0.8f, 2.6f, 500f);
                player.Push(Vector3.back, 1f); player.Tap("Dodge"); player.StopPushing();
                player.Wait(2f);
                Check(lame.IsLimping && hits.Any(h => h.Who == lame && Near(h.Damage, boons.NailDamage)) && boons.NailDamage >= 32f, BoonCatalog.Get(BoonId.TrapMaster).Name + $": cada pinchazo daña {boons.NailDamage:0} y deja cojo");
                Picture(BoonId.TrapMaster);

                Fresh();
                Learn(BoonId.BearStrength);
                PrototypeZombieEnemy busy = Put(ZombieKind.Walker, 1.5f, 3.6f, 50f, true);
                Put(ZombieKind.Colossus, 0f, 1.8f);
                Strike(3);
                Check(hits.Any(h => h.Who == busy && h.Heavy && Near(h.Damage, boons.ShoveDamage)) && (float)Get(busy, "busyUntil") > Time.time, BoonCatalog.Get(BoonId.BearStrength).Name + ": tumba a quien alcanza");
                Picture(BoonId.BearStrength);
                Fresh();
                Learn(BoonId.BearStrength);
                (float most, float widest) = Shoved();
                Check(most > shoved && widest > wider, BoonCatalog.Get(BoonId.BearStrength).Name + $": {widest:0.0} m y {most:0} de daño");

                Fresh();
                Learn(BoonId.FieldMedic);
                Check(boons.FightHealing > 0f && Near(boons.FightHealing, boons.RestHealing), BoonCatalog.Get(BoonId.FieldMedic).Name + $": en plena horda recupera {boons.FightHealing:0.0} de vida por segundo");
                Picture(BoonId.FieldMedic);
            }

            private float Rhythm()
            {
                List<float> at = new List<float>();
                void Attacked() => at.Add(Time.time);
                s.Combat.Attacked += Attacked;
                Strike(4, 12f);
                s.Combat.Attacked -= Attacked;
                player.Wait(1.5f);
                return at.Count < 4 ? 0f : (at[3] - at[0]) / 3f;
            }

            private float Pace()
            {
                Home();
                player.Wait(0.3f);
                Vector3 from = Vector3.zero;
                for (int i = 0; i < 45; i++) { if (i == 15) from = s.Player.transform.position; player.Push(Vector3.back, 1f); player.Wait(Moment); }
                player.StopPushing();
                return (s.Player.transform.position - from).magnitude;
            }

            private static float Speed(PrototypeZombieEnemy walker)
            {
                Vector3 from = walker.transform.position;
                float since = Time.time;
                player.Wait(0.5f);
                return (walker.transform.position - from).magnitude / (Time.time - since);
            }

            /// <summary>Strength that a roll and a second of running take.</summary>
            private (float, float) Effort()
            {
                float before = s.Movement.CurrentStamina;
                player.Push(Vector3.back, 1f);
                s.Movement.TryDodge();
                float roll = before - s.Movement.CurrentStamina;
                player.StopPushing();
                player.Wait(3f);
                Home();
                player.HoldDown("Sprint");
                float since = 0f;
                for (int i = 0; i < 40; i++) { if (i == 10) { since = Time.time; before = s.Movement.CurrentStamina; } player.Push(Vector3.back, 1f); player.Wait(Moment); }
                float run = (before - s.Movement.CurrentStamina) / (Time.time - since);
                player.LetGo();
                player.StopPushing();
                return (roll, run);
            }

            /// <summary>Of so many blows, only the last one is worth more. Returns who has taken them.</summary>
            private PrototypeZombieEnemy Sure(BoonId id, int every, float worth)
            {
                PrototypeZombieEnemy big = Put(ZombieKind.Colossus, 0f, 1.8f);
                bool before = Strike(every - 1);
                int plain = hits.Count(h => h.Who == big);
                float last = 0f;
                hits.Clear();
                Strike(1);
                (PrototypeZombieEnemy Who, float Damage, bool Heavy)[] both = hits.Select(h => (h.Who, h.Damage, h.Heavy)).Where(h => h.Who == big).ToArray();
                if (both.Length == 2) last = both.Sum(h => h.Damage) / Mathf.Min(both[0].Damage, both[1].Damage) is float whole && Near(both[0].Damage + both[1].Damage, both[0].Damage * worth, 0.1f) ? worth : whole;
                Picture(id, boons.LevelOf(id));
                Check(before && plain == every - 1 && both.Length == 2 && Near(last, worth), Now(id) + $": el golpe número {every} vale x{last:0.00}");
                return big;
            }

            /// <summary>Damage and reach of what a heavy blow throws around. Nothing if it also comes with a plain one, or goes farther than it says.</summary>
            private (float, float) Shoved()
            {
                float radius = boons.ShoveRadius;
                Put(ZombieKind.Colossus, 0f, 1.8f);
                PrototypeZombieEnemy inside = Put(ZombieKind.Walker, 0f, 0f), outside = Put(ZombieKind.Walker, 0f, 0f);
                inside.transform.position = stand + new Vector3(0f, 0f, radius + inside.BodyRadius - 0.1f);
                outside.transform.position = stand + new Vector3(radius + inside.BodyRadius + 0.1f, 0f, 0f);
                Strike(2);
                bool early = hits.Any(h => h.Who == inside);
                Strike(1);
                float damage = hits.Where(h => h.Who == inside).Sum(h => h.Damage);
                return early || hits.Any(h => h.Who == outside) || !Near(damage, boons.ShoveDamage) ? (0f, 0f) : (damage, radius);
            }

            // ---- Where two things meet --------------------------------------------------------------

            public void Corners()
            {
                // The hands that pick up on the way and the button take the same thing in the same moment: the button is touched in every frame of the flight.
                Fresh();
                Learn(BoonId.PickUp, 3);
                s.Backpack.TrySpend(ItemId.Fiber, s.Backpack.GetAmount(ItemId.Fiber));
                int spawned = 0, gained = 0, gathered = s.ResourcesGathered;
                for (int delay = 0; delay < 40; delay++)
                {
                    PrototypeResourcePickup.SpawnLoot(stand + new Vector3(0f, 0f, -1.6f), ItemId.Fiber, 2);
                    spawned += 2;
                    for (int i = 0; i < delay % 20; i++) World.Tick(Moment);
                    s.Interactor.SetHeld(true); World.Tick(Moment); s.Interactor.SetHeld(false);
                    player.Wait(1f);
                    gained += s.Backpack.GetAmount(ItemId.Fiber);
                    s.Backpack.TrySpend(ItemId.Fiber, s.Backpack.GetAmount(ItemId.Fiber));
                }
                int counted = s.ResourcesGathered - gathered;
                Check(spawned == gained && counted == spawned, $"recoger al paso y el botón a la vez: de {spawned} fibras llegan {gained} y se cuentan {counted}");

                // Two of them fly to a place where only one fits.
                Fresh();
                Learn(BoonId.PickUp, 3);
                ItemStack[] kept = Enumerable.Range(0, SurvivalInventory.SlotCount).Select(i => s.Backpack.TakeSlot(i)).ToArray();
                int most = ItemCatalog.Get(ItemId.Fiber).StackLimit;
                for (int i = 1; i < SurvivalInventory.SlotCount; i++) s.Backpack.TryAdd(ItemId.Stone, ItemCatalog.Get(ItemId.Stone).StackLimit);
                s.Backpack.TryAdd(ItemId.Fiber, most - 3);
                PrototypeResourcePickup[] two = { PrototypeResourcePickup.Spawn(stand + new Vector3(3f, 0f, 0f), ItemId.Fiber, 3), PrototypeResourcePickup.Spawn(stand + new Vector3(-3f, 0f, 0f), ItemId.Fiber, 3) };
                player.Wait(1.5f);
                PrototypeResourcePickup rest = two.SingleOrDefault(p => p);
                Check(rest is object && Near(rest.transform.position.y, 0.30f) && !rest.IsPulled, "lo que ya no cabe vuelve al suelo: altura " + (rest is object ? rest.transform.position.y.ToString("0.00") : "ninguna"));
                Shoot("no_cabe");
                for (int i = 0; i < SurvivalInventory.SlotCount; i++) s.Backpack.TakeSlot(i);
                // Nor does it fill the backpack: beyond one place of each thing, it is the player who takes it.
                s.Backpack.TryAdd(ItemId.Fiber, most - 1);
                PrototypeResourcePickup more = PrototypeResourcePickup.Spawn(stand + new Vector3(3f, 0f, 0f), ItemId.Fiber, 3);
                player.Wait(1.5f);
                Check(more != null && !more.IsPulled && s.Backpack.GetAmount(ItemId.Fiber) == most - 1, "recoger al paso no llena la mochila de lo mismo");
                UnityEngine.Object.Destroy(more.gameObject);
                s.Backpack.TrySpend(ItemId.Fiber, most - 1);
                foreach (ItemStack stack in kept) if (!stack.IsEmpty) s.Backpack.TryPutBack(stack);
                s.Combat.RefreshEquipped();
                Hold(ItemId.Knife);

                // The burst of a fallen one is a blow like any other.
                Fresh();
                bool perfect = false;
                void Dodged() => perfect = true;
                s.Movement.PerfectlyDodged += Dodged;
                PrototypeZombieEnemy bloater = Put(ZombieKind.Bloater, 0f, 1.6f, 1f, true);
                bloater.TakeDamage(9999f, stand, 0f);
                Quiet();
                player.Wait(Burst.WarningAfterFall - 0.2f);
                s.Movement.TryDodge();
                Check(perfect, "rodar justo antes de que estalle uno caído es una esquiva perfecta");
                player.Wait(1f);
                s.Movement.PerfectlyDodged -= Dodged;

                // The prick of a nail does not stop a body that is flying.
                float Flown(float touch)
                {
                    Fresh();
                    PrototypeZombieEnemy light = Put(ZombieKind.Walker, 0f, 2f, 50f, true);
                    Vector3 from = light.transform.position;
                    light.TakeDamage(1f, stand, 9f, true);
                    player.Wait(Moment);
                    if (touch > 0f) light.TakeDamage(1f, stand, touch);
                    player.Wait(0.4f);
                    return (light.transform.position - from).magnitude;
                }
                float free = Flown(0f), touched = Flown(0.2f);
                Check(touched > free * 0.9f, $"un golpe fuerte lanza {free:0.0} m, y {touched:0.0} m si además pisa un clavo");

                // The healing button with nothing to do says why, and spends nothing.
                Fresh();
                s.Backpack.TryAdd(ItemId.Food, 1);
                int rations = s.Backpack.GetAmount(ItemId.Food);
                player.Tap("Heal"); player.Wait(0.1f);
                Check(s.Backpack.GetAmount(ItemId.Food) == rations && Player.Reads("Ya tienes la vida completa"), "con la vida completa, el botón de curarse no gasta comida");
                s.Backpack.TrySpend(ItemId.Food, rations);
                s.Player.TakeDamage(50f);
                player.Tap("Heal"); player.Wait(0.1f);
                Check(Player.Reads("No tienes comida"), "sin comida, el botón de curarse lo dice");
                s.Backpack.TryAdd(ItemId.Food, rations);

                // What has been learned is in the pause, and the backpack says what each thing takes.
                Fresh();
                Learn(BoonId.FieldMedic); Learn(BoonId.Edge, 3); Learn(BoonId.Fox); Learn(BoonId.KeenEye, 2);
                player.Tap("Pause"); player.Wait(0.3f); Shoot("pausa_mejoras");
                Check(Player.Reads("Tus mejoras"), "la pausa enseña las mejoras");
                player.Tap("Continuar"); player.Wait(0.1f);
                s.Backpack.TryAdd(ItemId.Wood, 14); s.Backpack.TryAdd(ItemId.Stone, 2); s.Backpack.TryAdd(ItemId.Scrap, 1);
                player.Tap("Backpack"); player.Wait(0.2f); Shoot("mochila_y_fabricar");
                foreach (Recipe recipe in RecipeBook.All)
                {
                    Rect row = UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == "Recipe " + recipe.Product).rectTransform.OnScreen;
                    Check(row.y >= 0f && row.y + row.height <= Screen.height, "se ve entero cómo se hace: " + ItemCatalog.Get(recipe.Product).Name);
                }
                player.Tap("Close"); player.Wait(0.1f);

                // Many falling at once over the nails: nothing is left behind.
                Fresh();
                Learn(BoonId.TrapMaster); Learn(BoonId.BearStrength);
                for (int i = 0; i < 24; i++) Put(i % 6 == 0 ? ZombieKind.Bloater : ZombieKind.Walker, (i % 6 - 2.5f) * 1.1f, 3f + i / 6 * 1.1f, 0.9f, true);
                player.Push(Vector3.back, 1f); player.Tap("Dodge"); player.StopPushing();
                player.Wait(0.35f); Shoot("clavos_y_muchos");
                for (float t = 0f; t < 5f; t += Moment) { player.ChoosesBoons = true; player.Wait(Moment); }
                Check(UnityEngine.Object.FindObjectsByType<MeshFilter>().Count(m => m.name == "Caltrops") <= 14, "nunca hay más de 14 puñados de clavos, y quedan " + active.Count + " zombis");
            }

            // ---- Choosing ---------------------------------------------------------------------------

            private void Owe(int choices)
            {
                player.ChoosesBoons = false;
                while (BoonPanel.Current is object) { player.Wait(0.8f); Quiet(); Fingers.PressBack(); player.Wait(0.1f); }
                Fresh();
                for (int i = 0; i < choices; i++) boons.Grant();
                for (float t = 0f; t < 3f && BoonPanel.Current is null; t += Moment) player.Wait(Moment);
                Check(BoonPanel.Current is object && Time.timeScale == 0f, "con experiencia suficiente todo se detiene para elegir");
            }
            private static Vector2 Middle(string name) => UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == name && g.raycastTarget).rectTransform.OnScreen.center;

            public void Screens()
            {
                // Two choices in a row, and the back gesture.
                Owe(2);
                Fingers.PressBack(); player.Wait(0.1f);
                Check(BoonPanel.Current is object, "mientras se reparten las cartas, atrás no elige nada");
                BoonPanel first = BoonPanel.Current;
                player.Wait(0.8f); Shoot("elige_1");
                BoonId taken = player.ChooseBoon();
                Check(Time.timeScale == 1f && boons.Has(taken) && boons.Owed == 1, "elegir enseña la mejora y el bosque sigue");
                for (float t = 0f; t < 2f && BoonPanel.Current is null; t += Moment) player.Wait(Moment);
                Check(BoonPanel.Current is object && !ReferenceEquals(first, BoonPanel.Current) && Time.timeScale == 0f, "la segunda elección llega después");
                player.Wait(0.8f);
                Fingers.PressBack(); player.Wait(0.1f);
                Check(BoonPanel.Current is null && boons.Owed == 0 && Time.timeScale == 1f && !Player.Shows("Continuar"), "atrás es «No, gracias» y no abre la pausa");

                // Two fingers at once on the same button.
                Owe(2);
                player.Wait(0.8f);
                Set(Get(s.Player, "Vitals"), "Health", 20f);
                Vector2 at = Middle("No, gracias");
                Fingers.Press(First, at); Fingers.Press(Second, at); World.Tick(Moment);
                Fingers.Lift(First); Fingers.Lift(Second);
                Check(boons.Owed == 1 && s.Player.CurrentHealth == 45f, $"dos dedos en «No, gracias» cuentan como uno: quedan {boons.Owed} elecciones y la vida es {s.Player.CurrentHealth}");
                player.Wait(0.2f);
                for (float t = 0f; t < 2f && boons.Owed > 0 && BoonPanel.Current is null; t += Moment) player.Wait(Moment);

                // Two cards at once: only one is learned.
                Owe(1);
                player.Wait(0.8f);
                string[] cards = boons.Offer.Select(b => "Mejora " + BoonCatalog.Get(b).Name).ToArray();
                Fingers.Press(First, Middle(cards[0])); Fingers.Press(Second, Middle(cards[1])); World.Tick(Moment);
                Fingers.Lift(First); Fingers.Lift(Second);
                player.Wait(1.5f);
                Check(boons.Carried.Count == 1 && boons.Owed == 0 && Time.timeScale == 1f, "dos cartas a la vez: solo se aprende una");

                // Other three cards, once.
                Owe(1);
                player.Wait(0.8f);
                Shoot("elige_2");
                player.Tap("Cambiar"); player.Wait(0.8f); Shoot("elige_3_cambiadas");
                Check(!Player.Shows("Cambiar") && Player.Shows("No, gracias"), "se cambian una vez, y «No, gracias» sigue a la vista");
                Set(boons, "hasChanged", false);

                // A call, another shape of screen, and the pause behind the cards.
                World.Broadcast("OnApplicationPause", true); World.Broadcast("OnApplicationPause", false); player.Wait(0.1f);
                Check(BoonPanel.Current is object && !Player.Shows("Continuar") && Time.timeScale == 0f, "una llamada deja la elección como estaba");
                Call(Hud, "OpenPause");
                player.Wait(0.8f);
                Fingers.PressBack(); player.Wait(0.2f);
                Check(Time.timeScale == 0f == Player.Shows("Continuar"), "si la pausa y la elección coinciden, el bosque no corre detrás de la pausa");
                if (Player.Shows("Continuar")) player.Tap("Continuar");
                // The open foldable has no picture: their measure of what is small is for the 411 dp of a phone.
                foreach ((int width, int height, float notch, string shape) in new[] { (1280, 720, 0f, "bajo"), (2640, 1080, 100f, "largo"), (2000, 1800, 0f, "desplegado") })
                {
                    Screen.Resize(width, height, notch);
                    World.Broadcast("OnRectTransformDimensionsChange");
                    Owe(1); player.Wait(0.9f); if (shape != "desplegado") Shoot("elige_" + shape);
                    foreach (string name in boons.Offer.Select(b => "Mejora " + BoonCatalog.Get(b).Name).Concat(new[] { "No, gracias" }))
                        Check(UnityEngine.EventSystems.Ui.Hit(Middle(name)) is Graphic found && found.name == name, shape + ": se puede tocar " + name);
                    Fingers.PressBack(); player.Wait(0.2f);

                    // Everything that fighting puts on the screen, at the same time.
                    Fresh();
                    Learn(BoonId.TrapMaster); Learn(BoonId.FieldMedic); Learn(BoonId.Edge);
                    s.Skills.Fury.Add(FuryMeter.Full);
                    for (int i = 0; i < 6; i++) { s.Skills.Streak.Add(); }
                    PrototypeResourcePickup.Spawn(stand + new Vector3(0f, 0f, -1.7f), ItemId.Axe, 1);
                    Put(ZombieKind.Colossus, 0f, 5f);
                    player.Wait(0.4f);
                    Apart(shape);
                    player.Tap("Fury"); player.Wait(0.25f); if (shape != "desplegado") Shoot("furia_" + shape);
                    player.Wait(1f);
                }
                Screen.Resize(2400, 1080, 100f);
                World.Broadcast("OnRectTransformDimensionsChange");

                // With reduced motion the time is never bent, and choosing works the same.
                BerneoxPreferences.ReducedMotion = true;
                Owe(1);
                player.Wait(0.7f); player.ChooseBoon(); player.Wait(0.1f);
                s.Skills.Fury.Add(FuryMeter.Full); player.Wait(0.1f); player.Tap("Fury");
                Check(Time.timeScale == 1f && !SlowMotion.IsOn, "con movimiento reducido el tiempo no se frena");
                BerneoxPreferences.ReducedMotion = false;
            }

            private static bool Crosses(Rect a, Rect b) => a.x < b.x + b.width && b.x < a.x + a.width && a.y < b.y + b.height && b.y < a.y + a.height;

            /// <summary>The controls of the fight answer in their middle, and none steps on another.</summary>
            private void Apart(string shape)
            {
                string[] names = { "Attack", "Sprint", "Dodge", "Interact", "Fury", "Heal", "Jump", "View", "Joystick", "Backpack", "Build", "Pause", "Start Horde" };
                List<(string Name, Rect On)> shown = new List<(string, Rect)>();
                foreach (string name in names)
                {
                    if (!Player.Shows(name)) { Check(name == "Start Horde", shape + ": falta " + name); continue; }
                    RectTransform rect = UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == name && g.raycastTarget).rectTransform;
                    Rect on = rect.OnScreen;
                    Check(UnityEngine.EventSystems.Ui.Hit(on.center) is Graphic found && found.name == name && on.x >= 0f && on.y >= 0f && on.x + on.width <= Screen.width && on.y + on.height <= Screen.height, shape + ": se puede tocar " + name);
                    shown.Add((name, on));
                }
                for (int i = 0; i < shown.Count; i++)
                    for (int j = i + 1; j < shown.Count; j++)
                    {
                        // All of them are round or have round corners, so what counts is the distance between their middles.
                        float apart = (shown[i].On.center - shown[j].On.center).magnitude;
                        bool round = i < 9 && j < 9;
                        bool crossed = round ? apart < (shown[i].On.width + shown[j].On.width) * 0.5f : Crosses(shown[i].On, shown[j].On);
                        if (crossed) Check(false, shape + ": " + shown[i].Name + " pisa a " + shown[j].Name);
                    }
            }

            // ---- Falling and getting up -------------------------------------------------------------

            public void Fall()
            {
                Fresh();
                player.ChoosesBoons = false;
                Set(s, "ElapsedSeconds", 100f);
                Learn(BoonId.Caltrops); Learn(BoonId.Cook); Learn(BoonId.PickUp, 3); Learn(BoonId.Fox); Learn(BoonId.Endurance);
                s.Skills.Fury.Add(FuryMeter.Full);
                player.Wait(0.1f);
                player.Tap("Fury");
                player.Wait(1.2f);
                Renderer skin = s.Player.GetComponentInChildren<SurvivorModelView>().GetComponentsInChildren<Renderer>().First(r => r.enabled);
                Check(skin.block == null, "con adrenalina el cuerpo no brilla");
                Quiet();
                for (int i = 0; i < 3; i++) Put(ZombieKind.Walker, 0f, 3f).TakeDamage(9999f, stand, 0f);
                int known = boons.Experience;
                PrototypeResourcePickup dropped = PrototypeResourcePickup.Spawn(stand + new Vector3(0f, 0f, -3f), ItemId.Stone, 1);
                PrototypeZombieEnemy killer = Put(ZombieKind.Walker, 0f, 2f, 50f, true);
                player.Wait(0.2f);
                s.Player.TakeDamage(9999f);
                Check(!s.Player.IsAlive && !s.Skills.Fury.IsActive, "al caer se acaba la adrenalina");
                player.Wait(2.6f); Shoot("caida");
                Check(Player.Reads("¿Te levantas?") && Time.timeScale == 0f && Player.Shows("No, gracias"), "al caer se ofrece seguir, con «No, gracias» a la vista");
                float unscaled = s.ElapsedSeconds;
                player.Tap("Usar 1 billete");
                player.Wait(1.2f); Shoot("de_pie");
                Check(s.Player.IsAlive && Time.timeScale == 1f && Near(s.Player.CurrentHealth, s.Player.MaximumHealth * SurvivorVitals.RevivedShare, 1f) && s.Player.MaximumHealth == 120f, "se levanta con las mismas mejoras y vida " + s.Player.CurrentHealth);
                Check(known == 3 && boons.Experience + boons.Owed * 100 >= known, $"la experiencia no se pierde al caer: {known} y después {boons.Experience}");
                player.Wait(1.5f);
                Check(!dropped, "recoger al paso sigue después de levantarse");
                Check(UnityEngine.Object.FindObjectsByType<SurvivorFox>().Length == 1, "el zorro sigue ahí");
                Vector3 from = s.Player.transform.position;
                player.Push(Vector3.back, 1f); player.Wait(0.6f); player.StopPushing();
                Check((s.Player.transform.position - from).magnitude > 1f, "los mandos responden después de levantarse");

                // Leaving with the time bent.
                Fresh();
                s.Skills.Fury.Add(FuryMeter.Full); player.Wait(0.1f); player.Tap("Fury");
                Check(SlowMotion.IsOn && Time.timeScale < 1f, "la adrenalina frena el tiempo un instante");
                player.Tap("Pause"); player.Tap("Salir al inicio"); player.Tap("Aceptar");
                player.Wait(1.8f);
                Check(World.SceneName == "BERNEOXHub" && Time.timeScale == 1f, "fuera del bosque el tiempo va a su paso");
            }
        }
    }
}
