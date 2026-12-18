// Red Life Scout - F7 grava a lista de classes/variaveis do jogo (veiculo, combustivel, telefone, chave...)
// Somente leitura: nao altera nada no jogo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using MelonLoader;
using MelonLoader.Utils;

[assembly: MelonInfo(typeof(RedLifeScout.Scout), "Red Life Scout", "1.0.0", "Voce")]
[assembly: MelonGame(null, null)]

namespace RedLifeScout
{
    public class Scout : MelonMod
    {
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        private bool _prev;

        private static readonly string[] Keys =
        {
            "vehicle","car","truck","fuel","petrol","gas","phone","telephone","dial","ring","call",
            "wash","dirt","clean","lock","key","wallet","money","shop","store","market","map",
            "language","locali","notif","subtitle","player"
        };
        private static readonly string[] SkipAsm =
        {
            "System","Microsoft","mscorlib","netstandard","MelonLoader","0Harmony","Il2CppInterop",
            "Mono.","Newtonsoft","Unity.","UnityEngine","Il2CppSystem","Il2Cppmscorlib","Cpp2IL","AsmResolver","Iced","Tomlet","Semver","Bhaptics"
        };

        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("Red Life Scout carregado. Aperte F7 dentro do jogo (com um save aberto).");
        }

        public override void OnUpdate()
        {
            bool d = (GetAsyncKeyState(0x76) & 0x8000) != 0;   // F7
            if (d && !_prev)
            {
                try { Run(); } catch (Exception e) { LoggerInstance.Error("Erro: " + e); }
            }
            _prev = d;
        }

        private static Type[] SafeTypes(Assembly a)
        {
            try { return a.GetTypes(); }
            catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null).ToArray(); }
            catch { return new Type[0]; }
        }

        private void Run()
        {
            string dir = Path.Combine(MelonEnvironment.UserDataDirectory, "RedLife");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "scout.txt");
            var sb = new StringBuilder();
            sb.AppendLine("RED LIFE SCOUT  " + DateTime.Now);
            int types = 0;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string an = asm.GetName().Name ?? "";
                if (SkipAsm.Any(s => an.StartsWith(s, StringComparison.OrdinalIgnoreCase))) continue;
                foreach (var t in SafeTypes(asm))
                {
                    string tn = t.FullName ?? t.Name;
                    if (tn.Contains("<") || tn.Contains("+<")) continue;
                    string low = tn.ToLowerInvariant();
                    if (!Keys.Any(k => low.Contains(k))) continue;
                    types++;
                    sb.AppendLine();
                    sb.AppendLine("[" + an + "] " + tn);
                    try
                    {
                        var flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                        int n = 0;
                        foreach (var m in t.GetMembers(flags))
                        {
                            if (m.Name.StartsWith("NativeFieldInfoPtr") || m.Name.StartsWith("NativeMethodInfoPtr") ||
                                m.Name.StartsWith("NativeClassPtr") || m.Name.StartsWith("get_") || m.Name.StartsWith("set_") ||
                                m.Name.StartsWith(".")) continue;
                            if (m.MemberType != MemberTypes.Field && m.MemberType != MemberTypes.Property && m.MemberType != MemberTypes.Method) continue;
                            string typ = "";
                            if (m is FieldInfo f) typ = f.FieldType.Name;
                            else if (m is PropertyInfo p) typ = p.PropertyType.Name;
                            else if (m is MethodInfo mi) typ = mi.ReturnType.Name + "(" + string.Join(",", mi.GetParameters().Select(x => x.ParameterType.Name)) + ")";
                            sb.AppendLine("    " + m.MemberType + " " + m.Name + " : " + typ);
                            if (++n >= 120) { sb.AppendLine("    ... (cortado)"); break; }
                        }
                    }
                    catch { sb.AppendLine("    (nao foi possivel ler os membros)"); }
                }
            }
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            LoggerInstance.Msg("Scout: " + types + " classes gravadas em " + path);
        }
    }
}
