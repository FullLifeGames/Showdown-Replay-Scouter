using System.Collections.Generic;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis
{
    /// <summary>
    /// The names of moves, items and abilities an Open Team Sheet packs ("HeavyDutyBoots") which splitting the packed
    /// name at its capitals does not restore. The same tables as replay-scout's dex-tables.json in PS-Dashboard,
    /// generated from the Pokémon Showdown data.
    /// </summary>
    internal static class PackedNames
    {
        public static IReadOnlyDictionary<string, string> Moves { get; } =
            new Dictionary<string, string>
            {
                { "10000000VoltThunderbolt", "10,000,000 Volt Thunderbolt" },
                { "AllOutPummeling", "All-Out Pummeling" },
                { "BabyDollEyes", "Baby-Doll Eyes" },
                { "Conversion2", "Conversion 2" },
                { "DoubleEdge", "Double-Edge" },
                { "ForestsCurse", "Forest's Curse" },
                { "FreezeDry", "Freeze-Dry" },
                { "GMaxBefuddle", "G-Max Befuddle" },
                { "GMaxCannonade", "G-Max Cannonade" },
                { "GMaxCentiferno", "G-Max Centiferno" },
                { "GMaxChiStrike", "G-Max Chi Strike" },
                { "GMaxCuddle", "G-Max Cuddle" },
                { "GMaxDepletion", "G-Max Depletion" },
                { "GMaxDrumSolo", "G-Max Drum Solo" },
                { "GMaxFinale", "G-Max Finale" },
                { "GMaxFireball", "G-Max Fireball" },
                { "GMaxFoamBurst", "G-Max Foam Burst" },
                { "GMaxGoldRush", "G-Max Gold Rush" },
                { "GMaxGravitas", "G-Max Gravitas" },
                { "GMaxHydrosnipe", "G-Max Hydrosnipe" },
                { "GMaxMalodor", "G-Max Malodor" },
                { "GMaxMeltdown", "G-Max Meltdown" },
                { "GMaxOneBlow", "G-Max One Blow" },
                { "GMaxRapidFlow", "G-Max Rapid Flow" },
                { "GMaxReplenish", "G-Max Replenish" },
                { "GMaxResonance", "G-Max Resonance" },
                { "GMaxSandblast", "G-Max Sandblast" },
                { "GMaxSmite", "G-Max Smite" },
                { "GMaxSnooze", "G-Max Snooze" },
                { "GMaxSteelsurge", "G-Max Steelsurge" },
                { "GMaxStonesurge", "G-Max Stonesurge" },
                { "GMaxStunShock", "G-Max Stun Shock" },
                { "GMaxSweetness", "G-Max Sweetness" },
                { "GMaxTartness", "G-Max Tartness" },
                { "GMaxTerror", "G-Max Terror" },
                { "GMaxVineLash", "G-Max Vine Lash" },
                { "GMaxVolcalith", "G-Max Volcalith" },
                { "GMaxVoltCrash", "G-Max Volt Crash" },
                { "GMaxWildfire", "G-Max Wildfire" },
                { "GMaxWindRage", "G-Max Wind Rage" },
                { "GuardianofAlola", "Guardian of Alola" },
                { "KingsShield", "King's Shield" },
                { "LandsWrath", "Land's Wrath" },
                { "LetsSnuggleForever", "Let's Snuggle Forever" },
                { "LightThatBurnstheSky", "Light That Burns the Sky" },
                { "LightofRuin", "Light of Ruin" },
                { "LockOn", "Lock-On" },
                { "MudSlap", "Mud-Slap" },
                { "MultiAttack", "Multi-Attack" },
                { "NaturesMadness", "Nature's Madness" },
                { "NeverEndingNightmare", "Never-Ending Nightmare" },
                { "PowerUpPunch", "Power-Up Punch" },
                { "RoarofTime", "Roar of Time" },
                { "SavageSpinOut", "Savage Spin-Out" },
                { "SelfDestruct", "Self-Destruct" },
                { "SoftBoiled", "Soft-Boiled" },
                { "SoulStealing7StarStrike", "Soul-Stealing 7-Star Strike" },
                { "TopsyTurvy", "Topsy-Turvy" },
                { "TrickorTreat", "Trick-or-Treat" },
                { "Uturn", "U-turn" },
                { "Vcreate", "V-create" },
                { "WakeUpSlap", "Wake-Up Slap" },
                { "WillOWisp", "Will-O-Wisp" },
                { "XScissor", "X-Scissor" },
            };

        public static IReadOnlyDictionary<string, string> Items { get; } =
            new Dictionary<string, string>
            {
                { "HeavyDutyBoots", "Heavy-Duty Boots" },
                { "KingsRock", "King's Rock" },
                { "NeverMeltIce", "Never-Melt Ice" },
                { "PRZCureBerry", "PRZ Cure Berry" },
                { "PSNCureBerry", "PSN Cure Berry" },
                { "UpGrade", "Up-Grade" },
            };

        public static IReadOnlyDictionary<string, string> Abilities { get; } =
            new Dictionary<string, string>
            {
                { "AsOneGlastrier", "As One (Glastrier)" },
                { "AsOneSpectrier", "As One (Spectrier)" },
                { "BeadsofRuin", "Beads of Ruin" },
                { "DragonsMaw", "Dragon's Maw" },
                { "EmbodyAspectCornerstone", "Embody Aspect (Cornerstone)" },
                { "EmbodyAspectHearthflame", "Embody Aspect (Hearthflame)" },
                { "EmbodyAspectTeal", "Embody Aspect (Teal)" },
                { "EmbodyAspectWellspring", "Embody Aspect (Wellspring)" },
                { "GoodasGold", "Good as Gold" },
                { "MindsEye", "Mind's Eye" },
                { "PowerofAlchemy", "Power of Alchemy" },
                { "RKSSystem", "RKS System" },
                { "SoulHeart", "Soul-Heart" },
                { "SwordofRuin", "Sword of Ruin" },
                { "TabletsofRuin", "Tablets of Ruin" },
                { "VesselofRuin", "Vessel of Ruin" },
                { "WellBakedBody", "Well-Baked Body" },
                { "ZerotoHero", "Zero to Hero" },
            };
    }
}
