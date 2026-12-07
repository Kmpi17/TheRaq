using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Economía, botín, trap houses, atracos y reputación (2026-12-01): <see cref="MarketMath"/>, <see cref="LootTables"/>,
    /// <see cref="TrapHouseMath"/>, <see cref="MuggingMath"/>, <see cref="StreetRep"/> y los campos nuevos de la partida.
    /// </summary>
    public class EconomyTests
    {
        [Test]
        public void TrapLoot_HasLoosePieces_HousesDoNot()
        {
            int trapSafes = 0, houseSafes = 0, n = 2000;
            for (int seed = 0; seed < n; seed++)
            {
                bool Has(Stash st)
                {
                    for (int i = 0; i < st.Items.SlotCount; i++)
                        if (!st.Items[i].IsEmpty && st.Items[i].Def.Kind == ItemKind.Part) return true;
                    return false;
                }
                if (Has(LootTables.Roll(LootSpot.Safe, 2, new System.Random(seed)))) trapSafes++;
                if (Has(LootTables.Roll(LootSpot.Safe, 0, new System.Random(seed)))) houseSafes++;
            }
            Assert.AreEqual(LootTables.PartChance * 2, trapSafes / (double)n, 0.04, "caja fuerte de una trap house: ~30 % con pieza");
            Assert.AreEqual(0, houseSafes, "en las casas normales no hay piezas");
        }

        [Test]
        public void OneInThreeEnemies_CarriesOneOrTwoPartsTheirWeaponAccepts()
        {
            var rng = new System.Random(11);
            int modded = 0, n = 3000;
            foreach (var id in new[] { ItemCatalog.Pistol, ItemCatalog.Smg, ItemCatalog.Shotgun })
                for (int i = 0; i < n; i++)
                {
                    var w = NpcMath.WithEnemyParts(new ItemStack { Id = id, Count = 1 }, rng);
                    var parts = WeaponParts.Mounted(w);
                    if (parts.Count == 0) continue;
                    modded++;
                    Assert.LessOrEqual(parts.Count, 2);
                    foreach (var p in parts) Assert.IsTrue(WeaponParts.CanMount(id, p), $"{id} acepta {p}");
                    Assert.IsNull(w.Metal, "sin acabado");
                    Assert.IsNull(w.Tape);
                }
            Assert.AreEqual(1 / 3.0, modded / (3.0 * n), 0.03, "uno de cada tres");
            Assert.IsNull(NpcMath.WithEnemyParts(new ItemStack { Id = ItemCatalog.Knife, Count = 1 }, rng).Mods, "las blancas no");
        }

        [Test]
        public void ModdedWeapon_IsWorthItsPiecesAndMetal_NotTheTape()
        {
            var plain = new ItemStack { Id = ItemCatalog.Pistol, Count = 1 };
            var gold = new ItemStack { Id = ItemCatalog.Pistol, Count = 1, Metal = WeaponParts.Gold }.WithMod(WeaponSlot.Muzzle, ItemCatalog.PartSuppressor);
            Assert.AreEqual(450, MarketMath.BaseValue(plain));
            Assert.AreEqual(1850, MarketMath.BaseValue(gold), "pistola + silenciador + oro");
            Assert.AreEqual(647, ShopCatalog.SellPrice(gold), "la casa de empeños paga el 35 %");
            Assert.AreEqual(832, MarketMath.Offer(BuyerKind.Fence, gold), "el perista, el 45 %");
            gold.Tape = WeaponParts.TapeRed;
            Assert.AreEqual(1850, MarketMath.BaseValue(gold), "la cinta no suma");
            Assert.AreEqual(MarketMath.Offer(BuyerKind.Pawn, ItemCatalog.Get(ItemCatalog.Ammo9mm)) * 12,
                MarketMath.StackOffer(BuyerKind.Pawn, new ItemStack { Id = ItemCatalog.Ammo9mm, Count = 12 }), "lo demás, igual que antes");
        }

        [TearDown]
        public void TearDown()
        {
            StreetRep.Reset();
            TrapHouse.Restore("");
        }

        // ---------- Precios ----------

        [Test]
        public void StolenGoodsHaveValueAndCategory()
        {
            foreach (var id in new[] { ItemCatalog.Watch, ItemCatalog.Jewelry, ItemCatalog.Phone, ItemCatalog.Laptop, ItemCatalog.Console, ItemCatalog.Speaker, ItemCatalog.Sneakers })
            {
                var def = ItemCatalog.Get(id);
                Assert.IsNotNull(def, id);
                Assert.Greater(def.Value, 0, id);
                Assert.AreEqual(ItemCategory.Valuables, def.Category, id);
                Assert.IsTrue(def.Stolen, id);
            }
            Assert.AreEqual(ItemCategory.Goods, ItemCatalog.Get(ItemCatalog.Weed).Category);
        }

        [Test]
        public void BuyersPayDifferently()
        {
            var watch = ItemCatalog.Get(ItemCatalog.Watch);
            var weed = ItemCatalog.Get(ItemCatalog.Weed);
            int pawn = MarketMath.Offer(BuyerKind.Pawn, watch), fence = MarketMath.Offer(BuyerKind.Fence, watch), courier = MarketMath.Offer(BuyerKind.Courier, watch);
            Assert.Greater(fence, pawn, "el perista paga más que la casa de empeños por lo robado");
            Assert.Greater(fence, courier, "el recadero se queda su parte");
            Assert.Greater(courier, 0);
            Assert.AreEqual(0, MarketMath.Offer(BuyerKind.Pawn, weed), "la casa de empeños no compra género");
            Assert.Greater(MarketMath.Offer(BuyerKind.Fence, weed), 0);
            Assert.AreEqual(0, MarketMath.Offer(BuyerKind.Fence, ItemCatalog.Get(ItemCatalog.CashStack)), "el fajo no se vende: es dinero");
            Assert.AreEqual(MarketMath.Offer(BuyerKind.Fence, watch) * 3, MarketMath.StackOffer(BuyerKind.Fence, watch, 3));
            Assert.Less(MarketMath.Offer(BuyerKind.Fence, watch, 0.7f), fence, "de mal humor ofrece menos");
        }

        [Test]
        public void HaggleGetsHarderAndEndsInSulk()
        {
            Assert.AreEqual(1f, MarketMath.AcceptChance(1f, 0));
            Assert.Greater(MarketMath.AcceptChance(1.15f, 0), MarketMath.AcceptChance(1.3f, 0));
            Assert.Greater(MarketMath.AcceptChance(1.15f, 0), MarketMath.AcceptChance(1.15f, 2), "cada negativa lo pone más difícil");
            Assert.Greater(MarketMath.AcceptChance(1.15f, 0, 1f), MarketMath.AcceptChance(1.15f, 0, -1f), "el respeto ayuda");
            Assert.AreEqual(HaggleResult.Accepted, MarketMath.Haggle(1.15f, 0, 0f, 0f));
            Assert.AreEqual(HaggleResult.Refused, MarketMath.Haggle(1.3f, 0, 0f, 0.99f));
            Assert.AreEqual(HaggleResult.WalkedAway, MarketMath.Haggle(1.3f, MarketMath.MaxRefusals - 1, 0f, 0.99f));
        }

        // ---------- Botín ----------

        [Test]
        public void LootIsDeterministicAndRicherInHardHouses()
        {
            var a = LootTables.Roll(LootSpot.Safe, 3, new System.Random(5));
            var b = LootTables.Roll(LootSpot.Safe, 3, new System.Random(5));
            Assert.AreEqual(a.Serialize(), b.Serialize(), "misma semilla, mismo botín");

            long Total(int tier)
            {
                long sum = 0;
                var rng = new System.Random(11);
                for (int i = 0; i < 300; i++)
                {
                    var s = LootTables.Roll(LootSpot.Mattress, tier, rng);
                    sum += s.Money;
                }
                return sum;
            }
            Assert.Greater(Total(3), Total(1), "más dificultad, más dinero");
            Assert.Greater(LootTables.SearchSeconds(LootSpot.Safe), LootTables.SearchSeconds(LootSpot.Drawer), "la caja fuerte tarda más");
            Assert.Greater(LootTables.NoiseRadius(LootSpot.Safe), LootTables.NoiseRadius(LootSpot.Couch), "y hace más ruido");
        }

        [Test]
        public void LootedGunsComeWithAmmo()
        {
            var rng = new System.Random(3);
            for (int i = 0; i < 400; i++)
            {
                var s = LootTables.Roll(LootSpot.Closet, 3, rng);
                for (int k = 0; k < s.Items.SlotCount; k++)
                {
                    var slot = s.Items[k];
                    if (slot.IsEmpty) continue;
                    var def = ItemCatalog.Get(slot.Id);
                    if (def.Kind != ItemKind.Weapon || def.AmmoId == null) continue;
                    Assert.Greater(s.Items.Count(def.AmmoId), 0, $"{slot.Id} sin balas");
                }
            }
        }

        // ---------- Trap houses ----------

        [Test]
        public void TrapHouseCycle()
        {
            Assert.AreEqual(TrapState.Looted, TrapHouseMath.Next(TrapState.Looted, 10f));
            Assert.AreEqual(TrapState.Recovering, TrapHouseMath.Next(TrapState.Looted, TrapHouseMath.LootedSeconds));
            Assert.AreEqual(TrapState.Discovered, TrapHouseMath.Next(TrapState.Recovering, TrapHouseMath.RecoverSeconds));
            Assert.AreEqual(TrapState.Discovered, TrapHouseMath.Next(TrapState.Discovered, 1e6f));
            Assert.AreEqual(0, TrapHouseMath.Occupants(8, 3, TrapState.Looted), "saqueada: vacía");
            Assert.Less(TrapHouseMath.Occupants(8, 1, TrapState.Discovered), TrapHouseMath.Occupants(8, 3, TrapState.Discovered));
            Assert.LessOrEqual(TrapHouseMath.Occupants(3, 3, TrapState.Discovered), 3, "no más que puestos");
            Assert.AreEqual(1, TrapHouseMath.EffectiveTier(2, TrapState.Recovering), "rehaciéndose es más floja");
            Assert.AreEqual(1f, TrapHouseMath.ArmedChance(OccupantRole.Guard, 1));
            Assert.Greater(TrapHouseMath.ReactionDelay(OccupantRole.Sleeper, 0f), TrapHouseMath.ReactionDelay(OccupantRole.Lounger, 1f), "el que duerme tarda en levantarse");
            Assert.AreEqual(1, TrapHouseMath.DoorKicks(3), "la puerta cae de una patada");
        }

        [TestCase(TrapFlatKind.Home, 4, 2)]
        [TestCase(TrapFlatKind.Grow, 5, 3)]
        [TestCase(TrapFlatKind.Warehouse, 6, 3)]
        [TestCase(TrapFlatKind.Activity, 7, 4)]
        public void FlatPeopleDependOnTheKind(TrapFlatKind kind, int full, int recovering)
        {
            Assert.AreEqual(full, TrapHouseMath.Occupants(kind, TrapState.Available));
            Assert.AreEqual(full, TrapHouseMath.Occupants(kind, TrapState.Discovered));
            Assert.AreEqual(recovering, TrapHouseMath.Occupants(kind, TrapState.Recovering), "rehaciéndose, la mitad hacia arriba");
            Assert.AreEqual(0, TrapHouseMath.Occupants(kind, TrapState.Looted), "saqueado: vacío");
        }

        [Test]
        public void OnlyTheBossIsMissingWhileAFlatRecovers([Values] OccupantRole role)
        {
            Assert.IsTrue(TrapHouseMath.OnDuty(role, TrapState.Discovered));
            Assert.AreEqual(role != OccupantRole.Boss, TrapHouseMath.OnDuty(role, TrapState.Recovering));
        }

        [TestCase(1, 3)]
        [TestCase(2, 4)]
        [TestCase(3, 6)]
        public void StreetHousePeopleStillDependOnTheTier(int tier, int people)
            => Assert.AreEqual(people, TrapHouseMath.Occupants(8, tier, TrapState.Discovered));

        [Test]
        public void WorkersCarryFewerGunsThanGuardsAndGrowersAlmostNone([Values(1, 2, 3)] int tier)
        {
            float grower = TrapHouseMath.ArmedChance(OccupantRole.Grower, tier);
            Assert.LessOrEqual(grower, 0.2f);
            foreach (var role in new[] { OccupantRole.Packer, OccupantRole.Hauler, OccupantRole.Loader, OccupantRole.Prepper })
            {
                float chance = TrapHouseMath.ArmedChance(role, tier);
                Assert.Greater(chance, grower, role.ToString());
                Assert.Less(chance, TrapHouseMath.ArmedChance(OccupantRole.Guard, tier), role.ToString());
                if (tier > 1) Assert.Greater(chance, TrapHouseMath.ArmedChance(role, tier - 1), $"{role}: más estrellas, más armas");
            }
        }

        [Test]
        public void TrapStatesSurviveTheSaveText()
        {
            var d = new SaveData { TrapHouses = "casa_1_2:2:300|", Reputation = "0.25;m:3=0.5|;b:4=0.3|" };
            var back = SaveData.Deserialize(d.Serialize());
            Assert.AreEqual("casa_1_2:2:300|", back.TrapHouses);
            Assert.AreEqual("0.25;m:3=0.5|;b:4=0.3|", back.Reputation);
            Assert.DoesNotThrow(() => TrapHouse.Restore("roto|casa:9:1|x:1:y|"));
        }

        // ---------- Atracos y reputación ----------

        [Test]
        public void GunMakesCiviliansComply()
        {
            var withGun = MuggingMath.Odds(NpcRole.Civilian, false, true, 0f, 0f, 0.5f);
            var noGun = MuggingMath.Odds(NpcRole.Civilian, false, false, 0f, 0f, 0.5f);
            Assert.Greater(withGun.comply, noGun.comply);
            Assert.AreEqual(1f, withGun.comply + withGun.flee + withGun.resist + withGun.help, 1e-4f);
            var gang = MuggingMath.Odds(NpcRole.Gang, true, true, 0f, 0f, 0.5f);
            Assert.Greater(gang.resist, withGun.resist, "los pandilleros se resisten más");
            Assert.Greater(MuggingMath.Odds(NpcRole.Civilian, false, true, 1f, 0f, 0.5f).comply, withGun.comply, "con miedo en el barrio, más se rinden");
            Assert.AreEqual(MugReaction.Comply, MuggingMath.React(NpcRole.Civilian, false, true, 0f, 0f, 0.5f, 0f));
            Assert.AreEqual(MugReaction.CallHelp, MuggingMath.React(NpcRole.Civilian, false, true, 0f, 0f, 0.5f, 0.9999f));
        }

        [Test]
        public void MuggedGangsterMayDropHisGunWithAmmo()
        {
            var rng = new System.Random(1);
            bool gave = false;
            for (int i = 0; i < 50 && !gave; i++)
            {
                var s = MuggingMath.Loot(NpcRole.Gang, true, ItemCatalog.Pistol, 9, rng);
                Assert.Greater(s.Money, 0);
                if (s.Items.Count(ItemCatalog.Pistol) > 0)
                {
                    gave = true;
                    Assert.AreEqual(9, s.Items.Count(ItemCatalog.Get(ItemCatalog.Pistol).AmmoId));
                }
            }
            Assert.IsTrue(gave);
        }

        [Test]
        public void ReputationMovesAndRoundTrips()
        {
            StreetRep.Reset();
            StreetRep.OnMugging(Faction.Larkin, NpcRole.Gang, Faction.Larkin);
            Assert.Greater(StreetRep.Fear(Faction.Larkin), 0f);
            Assert.Greater(StreetRep.Anger(Faction.Larkin), 0f);
            StreetRep.OnTrapHouseRobbed(Faction.Dunmore, 3);
            Assert.Greater(StreetRep.Respect, 0f, "robar a los rivales da respeto");
            float respect = StreetRep.Respect, anger = StreetRep.Anger(Faction.Dunmore);
            var text = StreetRep.Serialize();
            StreetRep.Reset();
            StreetRep.Restore(text);
            Assert.AreEqual(respect, StreetRep.Respect, 0.002f);
            Assert.AreEqual(anger, StreetRep.Anger(Faction.Dunmore), 0.01f);
            Assert.AreEqual(0.5f, StreetRepMath.Decay(0.5f, 0f));
            Assert.Less(StreetRepMath.Decay(0.5f, 100f), 0.5f, "se olvida con el tiempo");
            Assert.DoesNotThrow(() => StreetRep.Restore("basura;;m:x=y"));
        }
    }
}
