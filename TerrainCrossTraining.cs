using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using AuroraPatch;
using HarmonyLib;

// Aurora 4X 3.3.1 port. Only removes the additional terrain-specialization surcharge
// for the two cross-terrain combinations. It does not make all training free.
namespace TerrainCrossTraining
{
    public sealed class TerrainCrossTraining : AuroraPatch.Patch
    {
        public static bool MountainTrainsFreeOnRiftValley = true;
        public static bool RiftValleyTrainsFreeOnMountain = true;

        public override string Description =>
            "Mountain Warfare and Rift Valley Warfare units receive their normal native-terrain training discount " +
            "on the other terrain family as well. All other training costs remain unchanged.";

        public override IEnumerable<string> Dependencies => new List<string>();

        protected override void Loaded(Harmony harmony)
        {
            if (!MountainTrainsFreeOnRiftValley && !RiftValleyTrainsFreeOnMountain)
            {
                LogWarning("[TerrainCrossTraining] Both cross-terrain options are disabled; no patch installed.");
                return;
            }

            try
            {
                TerrainLogic.Configure(MountainTrainsFreeOnRiftValley, RiftValleyTrainsFreeOnMountain);
                List<MethodInfo> candidates = TerrainLogic.FindTrainingCostCandidates();
                if (candidates.Count != 1)
                {
                    string found = candidates.Count == 0
                        ? "none"
                        : string.Join(" | ", candidates.Select(m => m.DeclaringType.FullName + "." + m.Name + "(" +
                            string.Join(",", m.GetParameters().Select(p => p.ParameterType.FullName)) + ")"));
                    LogError("[TerrainCrossTraining] Could not uniquely identify the 3.3.1 ground-unit training-cost method. " +
                             "Candidate count=" + candidates.Count + "; candidates=" + found + ". No patch installed.");
                    return;
                }

                MethodInfo costMethod = candidates[0];
                TerrainLogic.TargetMethod = costMethod;
                MethodInfo transpiler = AccessTools.Method(typeof(TerrainLogic), nameof(TerrainLogic.CostTranspiler));
                harmony.Patch(costMethod, null, null, new HarmonyMethod(transpiler), null);

                if (TerrainLogic.MountainSites != 1 || TerrainLogic.RiftSites != 1)
                {
                    int mountain = TerrainLogic.MountainSites;
                    int rift = TerrainLogic.RiftSites;
                    try { harmony.Unpatch(costMethod, transpiler); }
                    catch (Exception e) { LogError("[TerrainCrossTraining] Failed to roll back an invalid patch: " + e.Message); }
                    LogError("[TerrainCrossTraining] Training method was found, but its IL did not contain exactly one " +
                             "Mountain-family check and one Rift-Valley-family check (found " + mountain + " and " + rift +"). " +
                             "No patch left installed.");
                    return;
                }

                LogInfo("[TerrainCrossTraining] Active on " + costMethod.DeclaringType.FullName + "." + costMethod.Name +
                        ". Mountain Warfare also receives its native-terrain discount on Rift Valleys: " +
                        (MountainTrainsFreeOnRiftValley ? "yes" : "no") +
                        ". Rift Valley Warfare also receives its native-terrain discount on Mountains: " +
                        (RiftValleyTrainsFreeOnMountain ? "yes" : "no") +
                        ". No other training-cost rules are changed.");
            }
            catch (Exception e)
            {
                LogError("[TerrainCrossTraining] Startup failed safely; no intentional training-cost changes were made: " + e);
            }
        }
    }

    internal static class TerrainLogic
    {
        // These are BaseTerrainType values in the supplied 3.3.1 AuroraDB.db.
        internal const int MountainFamily = 3;
        internal const int RiftValleyFamily = 13;

        private static bool _mountainOnRift;
        private static bool _riftOnMountain;
        private static FieldInfo _terrainFamilyField;

        internal static MethodInfo TargetMethod { get; set; }
        internal static int MountainSites;
        internal static int RiftSites;

        internal static void Configure(bool mountainOnRift, bool riftOnMountain)
        {
            _mountainOnRift = mountainOnRift;
            _riftOnMountain = riftOnMountain;
            _terrainFamilyField = null;
            MountainSites = 0;
            RiftSites = 0;
        }

        public static int ForMountainCheck(int family)
        {
            return _mountainOnRift && family == RiftValleyFamily ? MountainFamily : family;
        }

        public static int ForRiftValleyCheck(int family)
        {
            return _riftOnMountain && family == MountainFamily ? RiftValleyFamily : family;
        }

        // Find a decimal-returning, one-argument method whose original IL compares the same
        // loaded terrain-family field against both database family values. Require one unique
        // candidate rather than guessing at an obfuscated method name.
        internal static List<MethodInfo> FindTrainingCostCandidates()
        {
            Assembly game = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a =>
                string.Equals(a.GetName().Name, "Aurora", StringComparison.OrdinalIgnoreCase));
            if (game == null) throw new InvalidOperationException("Loaded Aurora game assembly was not found.");

            Type[] types;
            try { types = game.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }

            List<MethodInfo> matches = new List<MethodInfo>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
                                       BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (Type type in types)
            {
                MethodInfo[] methods;
                try { methods = type.GetMethods(flags); }
                catch { continue; }

                foreach (MethodInfo method in methods)
                {
                    if (method.ReturnType != typeof(decimal) || method.GetParameters().Length != 1) continue;
                    MethodBody body;
                    try { body = method.GetMethodBody(); }
                    catch { continue; }
                    if (body == null) continue;

                    int fieldToken;
                    if (HasBothTerrainComparisons(method, body.GetILAsByteArray(), out fieldToken))
                    {
                        FieldInfo field;
                        try { field = method.Module.ResolveField(fieldToken, type.GetGenericArguments(), method.GetGenericArguments()); }
                        catch { continue; }
                        // In 3.3.1 the terrain-family field is an ENUM (Aurora's obfuscated enum type) whose underlying type is
                        // int32, not a plain int, so accept both. (Requiring a plain int made this finder reject the real
                        // method, find zero candidates and install nothing.) On the IL stack an enum is an int32 either way.
                        if (field == null || !IsInt32Like(field.FieldType)) continue;
                        matches.Add(method);
                        _terrainFamilyField = field;
                    }
                }
            }
            return matches;
        }

        private static bool IsInt32Like(Type type)
        {
            if (type == typeof(int)) return true;
            return type.IsEnum && Enum.GetUnderlyingType(type) == typeof(int);
        }

        private static bool HasBothTerrainComparisons(MethodInfo method, byte[] il, out int fieldToken)
        {
            fieldToken = 0;
            if (il == null) return false;
            HashSet<int> mountainFields = new HashSet<int>();
            HashSet<int> riftFields = new HashSet<int>();

            for (int i = 0; i + 6 < il.Length; i++)
            {
                // ldfld <4-byte metadata token>
                if (il[i] != 0x7B) continue;
                int token = BitConverter.ToInt32(il, i + 1);
                int p = i + 5;
                int value;
                int afterConstant;
                if (!ReadIntConstant(il, p, out value, out afterConstant)) continue;
                if (afterConstant >= il.Length) continue;
                byte branch = il[afterConstant];
                if (branch != 0x33 && branch != 0x40) continue; // bne.un.s / bne.un
                if (value == MountainFamily) mountainFields.Add(token);
                if (value == RiftValleyFamily) riftFields.Add(token);
            }

            foreach (int token in mountainFields)
            {
                if (riftFields.Contains(token))
                {
                    fieldToken = token;
                    return true;
                }
            }
            return false;
        }

        private static bool ReadIntConstant(byte[] il, int offset, out int value, out int next)
        {
            value = 0;
            next = offset;
            if (offset >= il.Length) return false;
            byte op = il[offset];
            if (op >= 0x16 && op <= 0x1E)
            {
                value = op - 0x16;
                next = offset + 1;
                return true;
            }
            if (op == 0x1F && offset + 1 < il.Length)
            {
                value = unchecked((sbyte)il[offset + 1]);
                next = offset + 2;
                return true;
            }
            if (op == 0x20 && offset + 4 < il.Length)
            {
                value = BitConverter.ToInt32(il, offset + 1);
                next = offset + 5;
                return true;
            }
            return false;
        }

        public static IEnumerable<CodeInstruction> CostTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> source = new List<CodeInstruction>(instructions);
            List<CodeInstruction> output = new List<CodeInstruction>(source.Count + 2);
            MethodInfo mountainHelper = AccessTools.Method(typeof(TerrainLogic), nameof(ForMountainCheck));
            MethodInfo riftHelper = AccessTools.Method(typeof(TerrainLogic), nameof(ForRiftValleyCheck));
            int mountain = 0;
            int rift = 0;

            for (int i = 0; i < source.Count; i++)
            {
                CodeInstruction current = source[i];
                output.Add(current);
                if (current.opcode != OpCodes.Ldfld || !Equals(current.operand, _terrainFamilyField)) continue;
                if (i + 2 >= source.Count) continue;

                int value;
                if (!TryGetInt(source[i + 1], out value)) continue;
                CodeInstruction branch = source[i + 2];
                if (branch.opcode != OpCodes.Bne_Un_S && branch.opcode != OpCodes.Bne_Un) continue;

                if (value == MountainFamily)
                {
                    output.Add(new CodeInstruction(OpCodes.Call, mountainHelper));
                    mountain++;
                }
                else if (value == RiftValleyFamily)
                {
                    output.Add(new CodeInstruction(OpCodes.Call, riftHelper));
                    rift++;
                }
            }

            MountainSites = mountain;
            RiftSites = rift;
            return output;
        }

        private static bool TryGetInt(CodeInstruction instruction, out int value)
        {
            value = 0;
            if (instruction == null) return false;
            OpCode op = instruction.opcode;
            if (op == OpCodes.Ldc_I4_0) value = 0;
            else if (op == OpCodes.Ldc_I4_1) value = 1;
            else if (op == OpCodes.Ldc_I4_2) value = 2;
            else if (op == OpCodes.Ldc_I4_3) value = 3;
            else if (op == OpCodes.Ldc_I4_4) value = 4;
            else if (op == OpCodes.Ldc_I4_5) value = 5;
            else if (op == OpCodes.Ldc_I4_6) value = 6;
            else if (op == OpCodes.Ldc_I4_7) value = 7;
            else if (op == OpCodes.Ldc_I4_8) value = 8;
            else if (op == OpCodes.Ldc_I4_S || op == OpCodes.Ldc_I4)
            {
                if (instruction.operand == null) return false;
                value = Convert.ToInt32(instruction.operand);
            }
            else return false;
            return true;
        }
    }
}
