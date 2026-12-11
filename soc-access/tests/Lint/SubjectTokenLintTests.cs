using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mono.Cecil;
using Mono.Cecil.Cil;
using SongsOfConquestAccess.Screens;

namespace SongsOfConquestAccess.Tests.Lint
{
    /// <summary>
    /// A SUBJECT TOKEN IS READ FROM THE GAME, NEVER FROM A HOOK.
    ///
    /// The slot that holds a screen's adapter is keyed on the menu object, its presence, the
    /// language and a subject token, and a hot reload starts every slot empty and records the key
    /// read from the game at that moment (adapter-lifetime-plan.md, Reload safety). A token that
    /// reads what a patch wrote is a key a reload cannot rebuild and a missed call leaves wrong:
    /// the same adapter kept for another subject, or a new one built a frame for nothing.
    ///
    /// So: a <c>SubjectToken</c> override on a <c>LiveScreen</c>, the <c>subject</c> function handed
    /// to an <c>AdaptedSource</c>, and every mod method either of them reaches, may not touch a
    /// member marked <see cref="HookWritableAttribute"/> or a static field of a class declared under
    /// <c>soc-access/patches/</c>.
    ///
    /// THE CALLS ARE FOLLOWED IN THE COMPILED MOD, NOT IN ITS TEXT. The rule is transitive, and a
    /// call graph guessed from member names is the collision list <c>HookCalledMemberLintTests</c>
    /// describes; the mod assembly the tests already reference resolves every call, field and
    /// lambda exactly. A call through a virtual or interface member of the mod follows every mod
    /// override of it. A delegate the walk only INVOKES is not followed; one it creates is.
    ///
    /// A site is the root's file and the chain from the root to what it touched, so it does not
    /// move with line numbers. The allowlist is expected to be EMPTY.
    /// </summary>
    [TestClass]
    public class SubjectTokenLintTests
    {
        private const string Allowlist = "subject-tokens.allow";

        private const string Rule =
            "A SubjectToken override, an AdaptedSource's subject function, and every mod member they call may not read a [HookWritable] member or a static field of a class under patches/.\n"
            + "The slot's key is read from the game every frame; a hot reload or a missed hook call cannot rebuild what a patch wrote (adapter-lifetime-plan.md, Reload safety).";

        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly Regex TypeDeclaration = new Regex(
            @"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|private|protected|internal|static|sealed|abstract|partial|readonly|unsafe|new)\s+)*(?:class|struct|interface|enum)\s+(\w+)");

        private static readonly Regex OverrideDeclaration = new Regex(@"\boverride\s+object\s+SubjectToken\s*\(");

        private static readonly Regex SubjectArgument = new Regex(@"\bsubject\s*:");

        private static readonly Assembly Mod = typeof(LiveScreen<>).Assembly;

        private static readonly ModuleDefinition Cecil = ModuleDefinition.ReadModule(Mod.Location);

        [TestMethod]
        public void NoSubjectTokenReadsWhatAHookWrote()
        {
            LintSources.AssertAllowed(Allowlist, Sites(), Rule);
        }

        [TestMethod]
        public void TheAllowlistFileExists()
        {
            LintSources.AssertArmed(Allowlist);
        }

        /// <summary>The walk starts from every root the sources name, or it proves nothing: one
        /// override found per <c>override object SubjectToken(</c> and one subject function per
        /// <c>subject:</c> argument in <c>screens/</c>.</summary>
        [TestMethod]
        public void EveryRootInTheSourcesIsWalked()
        {
            int overrides = 0;
            int subjects = 0;
            foreach (string file in LintSources.Under("soc-access/screens/"))
            {
                foreach (string line in LintSources.Lines(file))
                {
                    if (LintSources.IsComment(line))
                    {
                        continue;
                    }

                    string code = LintSources.Code(line);
                    overrides += OverrideDeclaration.Matches(code).Count;
                    subjects += SubjectArgument.Matches(code).Count;
                }
            }

            int foundOverrides = 0;
            int foundSubjects = 0;
            foreach (Root root in Roots())
            {
                if (root.IsOverride)
                {
                    foundOverrides++;
                }
                else
                {
                    foundSubjects++;
                }
            }

            Assert.AreNotEqual(0, overrides, "no SubjectToken override in screens/: the source count is broken");
            Assert.AreEqual(overrides, foundOverrides, "SubjectToken overrides: sources vs compiled mod");
            Assert.AreEqual(subjects, foundSubjects, "AdaptedSource subject functions: sources vs compiled mod");
        }

        public static Dictionary<Site, int> Sites()
        {
            HashSet<string> patchTypes = PatchTypes();
            Dictionary<string, string> homes = TypeFiles();
            Dictionary<Site, int> found = new Dictionary<Site, int>();
            foreach (Root root in Roots())
            {
                string home;
                string file = homes.TryGetValue(Outermost(root.Home).Name, out home) ? home : "soc-access/?";
                foreach (string violation in Walk(root, patchTypes))
                {
                    LintSources.Add(found, file, violation);
                }
            }

            return found;
        }

        private sealed class Root
        {
            public MethodBase Method;

            public Type Home;

            public string Name;

            public bool IsOverride;
        }

        /// <summary>Every <c>SubjectToken</c> override, and every function handed to an
        /// <c>AdaptedSource</c> constructor as its last argument, <c>subject</c>.</summary>
        private static List<Root> Roots()
        {
            List<Root> roots = new List<Root>();
            foreach (Type type in Mod.GetTypes())
            {
                foreach (MethodInfo method in type.GetMethods(All))
                {
                    if (method.Name == "SubjectToken" && IsLiveScreenOverride(method))
                    {
                        roots.Add(new Root
                        {
                            Method = method,
                            Home = type,
                            Name = Describe(method),
                            IsOverride = true,
                        });
                    }
                }

                foreach (MethodBase method in Bodies(type))
                {
                    foreach (MethodBase subject in SubjectFunctions(method))
                    {
                        roots.Add(new Root
                        {
                            Method = subject,
                            Home = type,
                            Name = "subject of " + Describe(method),
                            IsOverride = false,
                        });
                    }
                }
            }

            return roots;
        }

        private static bool IsLiveScreenOverride(MethodInfo method)
        {
            MethodInfo root = method.GetBaseDefinition();
            Type declaring = root.DeclaringType;
            return root != method
                && declaring.IsGenericType
                && declaring.GetGenericTypeDefinition() == typeof(LiveScreen<>);
        }

        /// <summary>The subject functions this method hands to <c>AdaptedSource</c> constructors.
        /// <c>subject</c> is the constructor's last parameter, so it is the last value pushed before
        /// the <c>newobj</c>: a <c>ldnull</c> when it is left out, else the most recent delegate of the
        /// subject's shape (<c>Func&lt;T, object&gt;</c>) built since the previous constructor, and the method that delegate was
        /// built over. A subject the IL does not show being built (a field, a parameter) fails here
        /// rather than going unread.</summary>
        private static IEnumerable<MethodBase> SubjectFunctions(MethodBase method)
        {
            List<Instruction> code = Decode(method);
            int since = 0;
            for (int i = 0; i < code.Count; i++)
            {
                ConstructorInfo constructor = code[i].Operand as ConstructorInfo;
                if (code[i].Code != Code.Newobj || constructor == null || !IsAdaptedSource(constructor.DeclaringType))
                {
                    continue;
                }

                if (i > 0 && code[i - 1].Code == Code.Ldnull)
                {
                    since = i + 1;
                    continue;
                }

                MethodBase function = null;
                for (int j = i - 1; j >= since && function == null; j--)
                {
                    if (code[j].BuildsObjectFunction
                        && j > 0 && (code[j - 1].Code == Code.Ldftn || code[j - 1].Code == Code.Ldvirtftn))
                    {
                        function = (MethodBase)code[j - 1].Operand;
                    }
                }

                Assert.IsNotNull(function, Describe(method) + ": an AdaptedSource subject this lint cannot follow to its method; build it as a lambda or a method group at the call.");
                since = i + 1;
                yield return function;
            }
        }

        private static bool IsAdaptedSource(Type type)
        {
            return type != null && type.IsGenericType && type.GetGenericTypeDefinition() == typeof(AdaptedSource<,>);
        }

        /// <summary>Every mod method the root reaches, breadth first, and each forbidden thing one of
        /// them touches, named by the shortest chain that reaches it.</summary>
        private static List<string> Walk(Root root, HashSet<string> patchTypes)
        {
            List<string> violations = new List<string>();
            Dictionary<MethodBase, string> chains = new Dictionary<MethodBase, string>();
            Queue<MethodBase> queue = new Queue<MethodBase>();
            chains[root.Method] = root.Name;
            queue.Enqueue(root.Method);
            while (queue.Count > 0)
            {
                MethodBase method = queue.Dequeue();
                string chain = chains[method];
                foreach (Instruction instruction in Decode(method))
                {
                    FieldInfo field = instruction.Operand as FieldInfo;
                    if (field != null)
                    {
                        string why = Forbidden(field, patchTypes);
                        if (why != null)
                        {
                            violations.Add(chain + " -> " + Describe(field) + " (" + why + ")");
                        }

                        continue;
                    }

                    MethodBase callee = instruction.Operand as MethodBase;
                    if (callee == null || callee.Module != Mod.ManifestModule)
                    {
                        continue;
                    }

                    callee = Definition(callee);
                    MemberInfo marked = Marked(callee);
                    if (marked != null)
                    {
                        violations.Add(chain + " -> " + Describe(marked) + " ([HookWritable])");
                        continue;
                    }

                    foreach (MethodBase target in Targets(callee, instruction.Code))
                    {
                        if (!chains.ContainsKey(target))
                        {
                            chains[target] = chain + " -> " + Describe(target);
                            queue.Enqueue(target);
                        }
                    }
                }
            }

            return violations;
        }

        private static string Forbidden(FieldInfo field, HashSet<string> patchTypes)
        {
            if (field.Module != Mod.ManifestModule)
            {
                return null;
            }

            if (field.IsDefined(typeof(HookWritableAttribute), false))
            {
                return "[HookWritable]";
            }

            if (field.IsStatic && !field.IsLiteral && patchTypes.Contains(Outermost(field.DeclaringType).Name))
            {
                return "a static of a patches/ class";
            }

            return null;
        }

        /// <summary>The member a call names that carries the mark: the method itself, or the property
        /// or event it is an accessor of.</summary>
        private static MemberInfo Marked(MethodBase method)
        {
            if (method.IsDefined(typeof(HookWritableAttribute), false))
            {
                return method;
            }

            if (!method.IsSpecialName || method.DeclaringType == null)
            {
                return null;
            }

            foreach (PropertyInfo property in method.DeclaringType.GetProperties(All))
            {
                if ((property.GetGetMethod(true) == method || property.GetSetMethod(true) == method)
                    && property.IsDefined(typeof(HookWritableAttribute), false))
                {
                    return property;
                }
            }

            return null;
        }

        /// <summary>What a call can land on: the method, and for a virtual or interface call every
        /// mod method that overrides or implements it.</summary>
        private static IEnumerable<MethodBase> Targets(MethodBase callee, Code opCode)
        {
            if (!callee.IsAbstract)
            {
                yield return callee;
            }

            MethodInfo virtualMethod = callee as MethodInfo;
            bool dispatched = opCode == Code.Callvirt || opCode == Code.Ldvirtftn;
            if (virtualMethod == null || !dispatched || !virtualMethod.IsVirtual || virtualMethod.IsFinal)
            {
                yield break;
            }

            Type declaring = virtualMethod.DeclaringType;
            foreach (Type type in Mod.GetTypes())
            {
                if (type == declaring || type.IsInterface)
                {
                    continue;
                }

                if (declaring.IsInterface)
                {
                    if (!Implements(type, declaring))
                    {
                        continue;
                    }

                    InterfaceMapping map = type.GetInterfaceMap(Closed(type, declaring));
                    for (int i = 0; i < map.InterfaceMethods.Length; i++)
                    {
                        if (Definition(map.InterfaceMethods[i]) == virtualMethod
                            && map.TargetMethods[i].DeclaringType == type
                            && map.TargetMethods[i].Module == Mod.ManifestModule)
                        {
                            yield return Definition(map.TargetMethods[i]);
                        }
                    }

                    continue;
                }

                foreach (MethodInfo method in type.GetMethods(All))
                {
                    if (method.IsVirtual && method.Name == virtualMethod.Name
                        && Definition(method.GetBaseDefinition()) == Definition(virtualMethod.GetBaseDefinition())
                        && method != virtualMethod)
                    {
                        yield return method;
                    }
                }
            }
        }

        private static bool Implements(Type type, Type contract)
        {
            return Closed(type, contract) != null;
        }

        private static Type Closed(Type type, Type contract)
        {
            foreach (Type implemented in type.GetInterfaces())
            {
                if (implemented == contract
                    || (implemented.IsGenericType && implemented.GetGenericTypeDefinition() == contract))
                {
                    return implemented;
                }
            }

            return null;
        }

        /// <summary>The definition behind a call into a generic type or a generic method, so a method
        /// is walked once whatever it was instantiated with.</summary>
        private static MethodBase Definition(MethodBase method)
        {
            MethodInfo info = method as MethodInfo;
            if (info != null && info.IsGenericMethod && !info.IsGenericMethodDefinition)
            {
                method = info.GetGenericMethodDefinition();
            }

            Type declaring = method.DeclaringType;
            if (declaring != null && declaring.IsGenericType && !declaring.IsGenericTypeDefinition)
            {
                method = MethodBase.GetMethodFromHandle(method.MethodHandle, declaring.GetGenericTypeDefinition().TypeHandle);
            }

            return method;
        }

        private static IEnumerable<MethodBase> Bodies(Type type)
        {
            if (type.IsInterface)
            {
                yield break;
            }

            foreach (ConstructorInfo constructor in type.GetConstructors(All))
            {
                yield return constructor;
            }

            foreach (MethodInfo method in type.GetMethods(All))
            {
                yield return method;
            }
        }

        // ---- IL ----

        private struct Instruction
        {
            public Code Code;

            /// <summary>The mod's own method or field the instruction names, as reflection sees it, or
            /// null for anything outside the mod.</summary>
            public object Operand;

            /// <summary>A <c>newobj</c> building a <c>Func&lt;T, object&gt;</c>: the subject's shape.</summary>
            public bool BuildsObjectFunction;
        }

        /// <summary>
        /// A method body, read with Mono.Cecil rather than <c>MethodBody</c>: reflection loads every
        /// local's type to hand a body over, and the game's <c>ITooltipable</c> has a default interface
        /// method this runtime refuses to load, so six of the mod's bodies would be unreadable and the
        /// walk would go silent exactly there. Cecil reads metadata without loading anything; a
        /// mod member it names is mapped back to reflection by its metadata token.
        /// </summary>
        private static List<Instruction> Decode(MethodBase method)
        {
            List<Instruction> code = new List<Instruction>();
            MethodDefinition definition = Cecil.LookupToken(method.MetadataToken) as MethodDefinition;
            if (definition == null || !definition.HasBody)
            {
                return code;
            }

            foreach (Mono.Cecil.Cil.Instruction instruction in definition.Body.Instructions)
            {
                object operand = null;
                bool buildsObjectFunction = false;
                MethodReference calls = instruction.Operand as MethodReference;
                FieldReference reads = instruction.Operand as FieldReference;
                if (calls != null)
                {
                    operand = Reflected(calls);
                    GenericInstanceType built = calls.DeclaringType as GenericInstanceType;
                    buildsObjectFunction = instruction.OpCode.Code == Code.Newobj
                        && built != null
                        && built.ElementType.FullName == "System.Func`2"
                        && built.GenericArguments[1].FullName == "System.Object";
                }
                else if (reads != null && IsMod(reads.DeclaringType))
                {
                    FieldDefinition field = reads.Resolve();
                    operand = field == null ? null : Mod.ManifestModule.ResolveField(field.MetadataToken.ToInt32());
                }

                code.Add(new Instruction
                {
                    Code = instruction.OpCode.Code,
                    Operand = operand,
                    BuildsObjectFunction = buildsObjectFunction,
                });
            }

            return code;
        }

        private static MethodBase Reflected(MethodReference reference)
        {
            if (!IsMod(reference.DeclaringType))
            {
                return null;
            }

            MethodDefinition definition = reference.Resolve();
            Assert.IsNotNull(definition, "cannot resolve the mod's own " + reference.FullName);
            return Mod.ManifestModule.ResolveMethod(definition.MetadataToken.ToInt32());
        }

        private static bool IsMod(TypeReference type)
        {
            return type != null && !(type is ArrayType) && type.GetElementType().Scope == Cecil;
        }

        // ---- names ----

        /// <summary>The types declared in a file under <c>soc-access/patches/</c>, by name.</summary>
        private static HashSet<string> PatchTypes()
        {
            HashSet<string> types = new HashSet<string>(StringComparer.Ordinal);
            foreach (string file in LintSources.Under("soc-access/patches/"))
            {
                foreach (string name in Declared(file))
                {
                    types.Add(name);
                }
            }

            return types;
        }

        /// <summary>The file a type is declared in, for the site; the first one for a partial type.</summary>
        private static Dictionary<string, string> TypeFiles()
        {
            Dictionary<string, string> files = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string file in LintSources.ModSources())
            {
                foreach (string name in Declared(file))
                {
                    if (!files.ContainsKey(name))
                    {
                        files[name] = file;
                    }
                }
            }

            return files;
        }

        private static IEnumerable<string> Declared(string file)
        {
            foreach (string line in LintSources.Lines(file))
            {
                if (LintSources.IsComment(line))
                {
                    continue;
                }

                Match declared = TypeDeclaration.Match(LintSources.Code(line));
                if (declared.Success)
                {
                    yield return declared.Groups[1].Value;
                }
            }
        }

        private static Type Outermost(Type type)
        {
            while (type.DeclaringType != null)
            {
                type = type.DeclaringType;
            }

            return type;
        }

        private static string Describe(MemberInfo member)
        {
            string type = member.DeclaringType == null ? string.Empty : Bare(member.DeclaringType) + ".";
            return type + member.Name;
        }

        private static string Bare(Type type)
        {
            string name = type.Name;
            int tick = name.IndexOf('`');
            if (tick >= 0)
            {
                name = name.Substring(0, tick);
            }

            return type.DeclaringType == null ? name : Bare(type.DeclaringType) + "." + name;
        }
    }
}
