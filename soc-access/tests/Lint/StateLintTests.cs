using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mono.Cecil;
using Mono.Cecil.Cil;
using SongsOfConquestAccess.Screens;

namespace SongsOfConquestAccess.Tests.Lint
{
    /// <summary>
    /// STATE KEPT LONGER THAN ONE FRAME NAMES WHOSE IT IS (adapter-lifetime-plan.md, Phase 7; AGENTS.md,
    /// Screen Resolution). Anything the mod keeps across frames is an adapter field, lives in a
    /// <c>PlayerScope</c> or <c>BattleScope</c>, or names the context it belongs to and compares it
    /// every time it is read. An adapter lives as long as its subject and is out of reach of this
    /// rule; what this rule reads is everything that outlives an adapter:
    ///
    /// <list type="bullet">
    /// <item>every static field of the mod;</item>
    /// <item>every instance field of a screen (a <see cref="Screen"/>: one object per mod load);</item>
    /// <item>every instance field of a singleton the mod owns: <c>SocAccessMod</c> and each mod class
    /// it holds in a field of its own (the screen manager, the navigator, the review buffers, the
    /// input router...).</item>
    /// </list>
    ///
    /// Such a field fails unless it is immutable or marked <c>[Scoped(part)]</c> (the context it is
    /// keyed on) or <c>[ModOwned("reason")]</c> (the person's or the mod's own, which no hand-over, new
    /// game or new battle can make wrong). A mark on a TYPE covers every readonly field holding one,
    /// the way <c>ScreenSource</c>'s memo is the same answer wherever it is held.
    ///
    /// MUTABLE means assignable after construction, or <c>readonly</c> but holding state: a
    /// collection written outside the declaring type's constructors, a weak reference, a string
    /// builder, or a mod class with mutable fields of its own. A readonly collection only ever read
    /// after construction (a lookup table) is not state. Whether a collection is written is read off
    /// the compiled mod: after each load of the field, the next call on the collection's own type (or
    /// a LINQ call) must be a known read; anything else, including the collection handed to another
    /// method, counts as a write. A collection handed off and then not called on misses nothing; one
    /// handed off before a call on a DIFFERENT collection of the same type is the known blind spot.
    ///
    /// The allowlist is the work list of Phase 7, kinded: each entry names the move or moves that
    /// remove it (<see cref="Moves"/>, comma-separated), or is <c>engine</c> (the copied graph engine under <c>ui/graph/</c>,
    /// which is re-synced rather than edited, so it is not marked), or <c>finding</c> (context state
    /// the plan does not list yet, reported to the owner). The list shrinks as the moves land.
    /// </summary>
    [TestClass]
    public class StateLintTests
    {
        private const string Allowlist = "kept-state.allow";

        private const string Rule =
            "A mutable static field, or a mutable field on a screen or on a singleton the mod owns, is marked [Scoped(part)] (the context it is keyed on and compares every read) or [ModOwned(\"reason\")] (the person's or the mod's own) - AGENTS.md, Screen Resolution; adapter-lifetime-plan.md, Phase 7.\n"
            + "Every entry here is unmarked context state and names the Phase 7 move that removes it, or is engine (the copied graph engine, not edited here) or finding (context state the plan does not list: reported to the owner).\n"
            + "Format: path | count | field | kind (the moves, comma-separated).";

        /// <summary>The twelve moves of Phase 7's table, by the word an entry is kinded with.</summary>
        public static readonly HashSet<string> Moves = new HashSet<string>(StringComparer.Ordinal)
        {
            "carry",
            "notifications",
            "cursor",
            "scanner",
            "last-spoken",
            "attack-preview",
            "narrator",
            "revealed",
            "discovery",
            "beacons",
            "teleport",
            "story-camera",
        };

        private static readonly HashSet<string> OtherKinds = new HashSet<string>(StringComparer.Ordinal)
        {
            "engine",
            "finding",
        };

        private static readonly ModuleDefinition Cecil =
            ModuleDefinition.ReadModule(typeof(LiveScreen<>).Assembly.Location);

        private static readonly Regex TypeDeclaration = new Regex(
            @"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|private|protected|internal|static|sealed|abstract|partial|readonly|unsafe|new)\s+)*(?:class|struct|interface|enum)\s+(\w+)");

        /// <summary>What a load of a readonly collection may be followed by without counting as a
        /// write.</summary>
        private static readonly HashSet<string> Reads = new HashSet<string>(StringComparer.Ordinal)
        {
            "get_Item", "get_Count", "get_Keys", "get_Values", "get_Comparer", "get_Length",
            "TryGetValue", "ContainsKey", "ContainsValue", "Contains", "GetEnumerator", "IndexOf",
            "LastIndexOf", "ToArray", "CopyTo", "Find", "FindIndex", "FindAll", "Exists", "TrueForAll",
            "Overlaps", "IsSubsetOf", "IsSupersetOf", "SetEquals", "Peek", "AsReadOnly", "GetRange",
            "BinarySearch", "ConvertAll", "ToString", "Equals", "GetHashCode",
        };

        [TestMethod]
        public void EveryKeptFieldNamesWhoseItIs()
        {
            List<string> problems = new List<string>();
            Dictionary<Site, int> found = Sites();
            LintSources.Regenerate(Allowlist, found, Rule, true);
            foreach (AllowEntry entry in LintSources.Entries(Allowlist, true))
            {
                if (string.IsNullOrEmpty(entry.Kind))
                {
                    problems.Add("No kind on " + entry.Site.File + ": " + entry.Site.Text
                        + " - name the Phase 7 move that removes it, or engine, or finding.");
                }
                else
                {
                    foreach (string kind in entry.Kind.Split(','))
                    {
                        if (!Moves.Contains(kind.Trim()) && !OtherKinds.Contains(kind.Trim()))
                        {
                            problems.Add("Kind \"" + kind.Trim() + "\" on " + entry.Site.File + ": " + entry.Site.Text
                                + " - not a Phase 7 move (" + string.Join(", ", Moves.OrderBy(m => m)) + "), engine or finding.");
                        }
                    }
                }
            }

            problems.Sort(StringComparer.Ordinal);
            LintSources.AssertAllowed(Allowlist, found, Rule, true, problems);
        }

        [TestMethod]
        public void TheAllowlistFileExists()
        {
            LintSources.AssertArmed(Allowlist);
        }

        /// <summary>The walk reaches the three kinds of holder, or it proves nothing.</summary>
        [TestMethod]
        public void TheHoldersAreFound()
        {
            List<TypeDefinition> holders = Holders().ToList();
            Assert.IsTrue(holders.Any(t => t.Name == "SocAccessMod"), "SocAccessMod");
            Assert.IsTrue(holders.Any(t => t.Name == "GraphNavigator"), "a singleton SocAccessMod holds");
            Assert.IsTrue(holders.Any(t => t.Name == "CombatScreen"), "a screen");
            Assert.IsTrue(holders.Count(t => Derives(t, "Screen")) > 50, "every screen");
        }

        private static HashSet<TypeDefinition> _holders;

        private static HashSet<TypeDefinition> HolderSet()
        {
            return _holders ?? (_holders = new HashSet<TypeDefinition>(Holders()));
        }

        public static Dictionary<Site, int> Sites()
        {
            Dictionary<string, List<string>> homes = TypeFiles();
            Dictionary<Site, int> found = new Dictionary<Site, int>();
            HashSet<TypeDefinition> holders = HolderSet();
            foreach (TypeDefinition type in AllTypes())
            {
                if (Generated(type))
                {
                    continue;
                }

                foreach (FieldDefinition field in type.Fields)
                {
                    if (field.IsLiteral || (!field.IsStatic && !holders.Contains(type)))
                    {
                        continue;
                    }

                    string member = MemberName(field);
                    if (member == null || !Mutable(field) || Marked(field, type))
                    {
                        continue;
                    }

                    string file = FileOf(homes, type, member);
                    if (file.StartsWith("soc-access/dev/", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    LintSources.Add(found, file, (field.IsStatic ? "static " : string.Empty) + Describe(type) + "." + member);
                }
            }

            return found;
        }

        // ---- holders ----

        /// <summary>The screens, <c>SocAccessMod</c>, and every mod class <c>SocAccessMod</c> holds.</summary>
        private static IEnumerable<TypeDefinition> Holders()
        {
            TypeDefinition mod = AllTypes().Single(t => t.FullName == "SongsOfConquestAccess.SocAccessMod");
            yield return mod;
            HashSet<TypeDefinition> owned = new HashSet<TypeDefinition>();
            foreach (FieldDefinition field in mod.Fields)
            {
                TypeDefinition held = Mod(field.FieldType);
                if (!field.IsStatic && held != null && held.IsClass && !held.IsValueType && owned.Add(held))
                {
                    yield return held;
                }
            }

            foreach (TypeDefinition type in AllTypes())
            {
                if (Derives(type, "Screen") && !owned.Contains(type))
                {
                    yield return type;
                }
            }
        }

        private static bool Derives(TypeDefinition type, string baseName)
        {
            for (TypeReference current = type.BaseType; current != null;)
            {
                TypeDefinition definition = Mod(current);
                if (definition == null)
                {
                    return false;
                }

                if (definition.FullName == "SongsOfConquestAccess.Screens." + baseName)
                {
                    return true;
                }

                current = definition.BaseType;
            }

            return false;
        }

        // ---- what counts ----

        /// <summary>Assigned after construction, or holding something that changes.</summary>
        private static bool Mutable(FieldDefinition field)
        {
            if (Stored().Contains(field))
            {
                return true;
            }

            return Holds(field.FieldType, new HashSet<string>()) && Written(field);
        }

        private static HashSet<FieldDefinition> _stored;

        /// <summary>Every mod field stored to (or its address taken) outside a constructor - any
        /// type's, so an object initialiser in a static constructor is construction too. An
        /// auto-property's backing field is stored by its setter, so a call to the setter outside a
        /// constructor is what counts for it.</summary>
        private static HashSet<FieldDefinition> Stored()
        {
            if (_stored != null)
            {
                return _stored;
            }

            HashSet<FieldDefinition> stored = new HashSet<FieldDefinition>();
            foreach (TypeDefinition type in AllTypes())
            {
                foreach (MethodDefinition method in type.Methods)
                {
                    if (!method.HasBody || method.IsConstructor)
                    {
                        continue;
                    }

                    foreach (Instruction instruction in method.Body.Instructions)
                    {
                        Code code = instruction.OpCode.Code;
                        FieldReference field = instruction.Operand as FieldReference;
                        if (field != null && (code == Code.Stfld || code == Code.Stsfld || code == Code.Ldflda || code == Code.Ldsflda))
                        {
                            // The address of a readonly field is taken to read a struct's member, and
                            // cannot be written through.
                            FieldDefinition definition = field.Resolve();
                            bool addressOnly = code == Code.Ldflda || code == Code.Ldsflda;
                            if (definition != null && !(addressOnly && definition.IsInitOnly)
                                && !(method.IsSetter && MemberName(definition) == method.Name.Substring(4)))
                            {
                                stored.Add(definition);
                            }

                            continue;
                        }

                        MethodReference called = instruction.Operand as MethodReference;
                        MethodDefinition setter = called != null && Mod(called.DeclaringType) != null ? called.Resolve() : null;
                        if (setter != null && setter.IsSetter)
                        {
                            FieldDefinition backing = setter.DeclaringType.Fields.FirstOrDefault(
                                f => f.Name == "<" + setter.Name.Substring(4) + ">k__BackingField");
                            if (backing != null)
                            {
                                stored.Add(backing);
                            }
                        }
                    }
                }
            }

            _stored = stored;
            return stored;
        }

        /// <summary>Whether a readonly field of this type can still change: a collection, a weak
        /// reference, a string builder, or an unmarked mod class with mutable fields.</summary>
        private static bool Holds(TypeReference type, HashSet<string> seen)
        {
            if (type.IsArray || type.IsValueType || type.IsGenericParameter)
            {
                return false;
            }

            string name = type.GetElementType().FullName;
            if (name.StartsWith("System.Collections.", StringComparison.Ordinal)
                || name == "System.Runtime.CompilerServices.ConditionalWeakTable`2"
                || name == "System.WeakReference"
                || name == "System.WeakReference`1"
                || name == "System.Text.StringBuilder")
            {
                return true;
            }

            // A singleton this rule reads on its own is judged at its own fields, not again at every
            // reference to it.
            TypeDefinition definition = Mod(type);
            if (definition == null || definition.IsInterface || !seen.Add(definition.FullName) || MarkedType(definition)
                || HolderSet().Contains(definition))
            {
                return false;
            }

            for (TypeDefinition current = definition; current != null; current = Mod(current.BaseType))
            {
                foreach (FieldDefinition inner in current.Fields)
                {
                    if (inner.IsStatic || inner.IsLiteral)
                    {
                        continue;
                    }

                    if (Stored().Contains(inner) || (Holds(inner.FieldType, seen) && Written(inner)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Whether a readonly field is ever written after construction. Only a collection is
        /// judged by its calls; a mod object with mutable fields is state whoever calls it.</summary>
        private static bool Written(FieldDefinition field)
        {
            if (Mod(field.FieldType) != null)
            {
                return true;
            }

            string collection = field.FieldType.GetElementType().FullName;
            foreach (TypeDefinition type in AllTypes())
            {
                foreach (MethodDefinition method in type.Methods)
                {
                    if (!method.HasBody
                        || (method.IsConstructor && method.IsStatic == field.IsStatic && type == field.DeclaringType))
                    {
                        continue;
                    }

                    IList<Instruction> code = method.Body.Instructions;
                    for (int i = 0; i < code.Count; i++)
                    {
                        FieldReference loaded = code[i].Operand as FieldReference;
                        if (loaded == null
                            || (code[i].OpCode.Code != Code.Ldsfld && code[i].OpCode.Code != Code.Ldfld)
                            || loaded.Resolve() != field)
                        {
                            continue;
                        }

                        if (!ReadAfter(code, i, collection))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool ReadAfter(IList<Instruction> code, int load, string collection)
        {
            for (int j = load + 1; j < code.Count; j++)
            {
                MethodReference called = code[j].Operand as MethodReference;
                if (called == null)
                {
                    continue;
                }

                string declaring = called.DeclaringType.GetElementType().FullName;
                if (declaring == "System.Linq.Enumerable")
                {
                    return true;
                }

                if (declaring == collection || IsBaseCollection(declaring))
                {
                    return Reads.Contains(called.Name);
                }
            }

            return false;
        }

        private static bool IsBaseCollection(string declaring)
        {
            return declaring.StartsWith("System.Collections.Generic.IEnumerable", StringComparison.Ordinal)
                || declaring.StartsWith("System.Collections.Generic.ICollection", StringComparison.Ordinal)
                || declaring.StartsWith("System.Collections.Generic.IReadOnly", StringComparison.Ordinal);
        }

        // ---- marks ----

        private static bool Marked(FieldDefinition field, TypeDefinition type)
        {
            if (HasMark(field.CustomAttributes))
            {
                return true;
            }

            string member = MemberName(field);
            if (member != field.Name)
            {
                PropertyDefinition property = type.Properties.FirstOrDefault(p => p.Name == member);
                if (property != null && HasMark(property.CustomAttributes))
                {
                    return true;
                }
            }

            EventDefinition evt = type.Events.FirstOrDefault(e => e.Name == field.Name);
            if (evt != null && HasMark(evt.CustomAttributes))
            {
                return true;
            }

            // A field of a marked type carries the type's mark, and so does a readonly field holding one.
            for (TypeDefinition declaring = type; declaring != null; declaring = declaring.DeclaringType)
            {
                if (MarkedType(declaring))
                {
                    return true;
                }
            }

            TypeDefinition held = Mod(field.FieldType);
            return field.IsInitOnly && held != null && MarkedType(held);
        }

        private static bool MarkedType(TypeDefinition type)
        {
            return HasMark(type.CustomAttributes);
        }

        private static bool HasMark(IEnumerable<CustomAttribute> attributes)
        {
            foreach (CustomAttribute attribute in attributes)
            {
                string name = attribute.AttributeType.FullName;
                if (name == "SongsOfConquestAccess.Scopes.ScopedAttribute"
                    || name == "SongsOfConquestAccess.Scopes.ModOwnedAttribute")
                {
                    return true;
                }
            }

            return false;
        }

        // ---- names ----

        /// <summary>The member a field is declared as: itself, or the auto-property or event it backs.
        /// Null for the compiler's own fields (cached lambdas, closures).</summary>
        private static string MemberName(FieldDefinition field)
        {
            if (field.Name.StartsWith("<", StringComparison.Ordinal))
            {
                int end = field.Name.IndexOf(">k__BackingField", StringComparison.Ordinal);
                return end > 1 ? field.Name.Substring(1, end - 1) : null;
            }

            return field.Name;
        }

        private static bool Generated(TypeDefinition type)
        {
            for (TypeDefinition current = type; current != null; current = current.DeclaringType)
            {
                if (current.Name.StartsWith("<", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static IEnumerable<TypeDefinition> AllTypes()
        {
            Stack<TypeDefinition> pending = new Stack<TypeDefinition>(Cecil.Types);
            while (pending.Count > 0)
            {
                TypeDefinition type = pending.Pop();
                yield return type;
                foreach (TypeDefinition nested in type.NestedTypes)
                {
                    pending.Push(nested);
                }
            }
        }

        private static TypeDefinition Mod(TypeReference type)
        {
            if (type == null || type.IsArray || type.IsGenericParameter)
            {
                return null;
            }

            TypeReference element = type.GetElementType();
            return element.Scope == Cecil ? element.Resolve() : null;
        }

        private static string Describe(TypeDefinition type)
        {
            string name = type.Name;
            int tick = name.IndexOf('`');
            if (tick >= 0)
            {
                name = name.Substring(0, tick);
            }

            return type.DeclaringType == null ? name : Describe(type.DeclaringType) + "." + name;
        }

        /// <summary>The file that declares the member, among the files that declare its outermost
        /// type (a partial class spans several).</summary>
        private static string FileOf(Dictionary<string, List<string>> homes, TypeDefinition type, string member)
        {
            TypeDefinition outermost = type;
            while (outermost.DeclaringType != null)
            {
                outermost = outermost.DeclaringType;
            }

            string name = outermost.Name;
            int tick = name.IndexOf('`');
            if (tick >= 0)
            {
                name = name.Substring(0, tick);
            }

            List<string> files;
            if (!homes.TryGetValue(name, out files))
            {
                return "soc-access/?";
            }

            Regex declares = new Regex(@"\b" + Regex.Escape(member) + @"\s*(=|;|\{|$)");
            foreach (string file in files)
            {
                foreach (string line in LintSources.Lines(file))
                {
                    if (!LintSources.IsComment(line) && declares.IsMatch(LintSources.Code(line)))
                    {
                        return file;
                    }
                }
            }

            return files[0];
        }

        private static Dictionary<string, List<string>> TypeFiles()
        {
            Dictionary<string, List<string>> files = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string file in LintSources.ModSources())
            {
                foreach (string line in LintSources.Lines(file))
                {
                    if (LintSources.IsComment(line))
                    {
                        continue;
                    }

                    Match declared = TypeDeclaration.Match(LintSources.Code(line));
                    if (!declared.Success)
                    {
                        continue;
                    }

                    List<string> list;
                    if (!files.TryGetValue(declared.Groups[1].Value, out list))
                    {
                        list = new List<string>();
                        files[declared.Groups[1].Value] = list;
                    }

                    if (!list.Contains(file))
                    {
                        list.Add(file);
                    }
                }
            }

            return files;
        }
    }
}
