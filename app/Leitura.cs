using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Ittokkiboost
{
    class Linha : Dictionary<string, object>
    {
        public Linha() : base(StringComparer.OrdinalIgnoreCase) { }
        public string T(string k) { object v; return TryGetValue(k, out v) ? Leitura.Texto(v) : ""; }
        public double N(string k)
        {
            object v;
            if (!TryGetValue(k, out v) || v == null) return 0;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }
        public bool Tem(string k) { object v; return TryGetValue(k, out v) && v != null; }
    }

    class Placa
    {
        public string Nome, Marca, Tipo, Driver, Data;
        public double VramGB;
    }

    class Nucleo { public int Logico, Fisico, Cache, Classe; }

    partial class Leitura
    {
        public readonly StringBuilder Relatorio = new StringBuilder();
        public readonly Dictionary<string, object> Dados = new Dictionary<string, object>();
        public readonly List<KeyValuePair<string, string>> Ficha = new List<KeyValuePair<string, string>>();
        public event Action<int, int, string> Passo;
        public int Erros;
        public bool Admin;

        readonly string sid;
        readonly List<KeyValuePair<string, Action<StringBuilder>>> etapas = new List<KeyValuePair<string, Action<StringBuilder>>>();
        string tipoPC = "?";
        string gateway;
        List<Placa> placasLidas = new List<Placa>(); List<Linha> telasLidas = new List<Linha>(), volumesLidos = new List<Linha>();

        public Leitura(string sidUsuario)
        {
            sid = sidUsuario;
            Admin = EhAdmin();
            Etapa("Resumo do PC", Resumo);
            Etapa("Windows, atualizações e restauração", SistemaCompleto);
            Etapa("Segurança: Secure Boot, TPM, VBS, antivírus", Seguranca);
            Etapa("Processador, núcleos e afinidade", ProcessadorCompleto);
            Etapa("Memória RAM e paginação", MemoriaCompleta);
            Etapa("Placa de vídeo, driver e tela", VideoCompleto);
            Etapa("Discos e SSD", ArmazenamentoCompleto);
            Etapa("Plano de energia completo", EnergiaCompleta);
            Etapa("Latência: temporizador, DPC e interrupções", Latencia);
            Etapa("MSI Mode, prioridade e afinidade de dispositivos", Interrupcoes);
            Etapa("Configuração de boot", Boot);
            Etapa("Registro: atual e padrão do Windows", Ajustes);
            Etapa("Serviços conferidos", ServicosConferidos);
            Etapa("Tarefas agendadas", TarefasTodas);
            Etapa("Drivers e dispositivos", Dispositivos);
            Etapa("Programas que iniciam com o Windows", Inicializacao);
            Etapa("Processos em repouso", Processos);
            Etapa("Jogos e launchers", Jogos);
            Etapa("Configuração gráfica dos jogos", ConfigJogos);
            Etapa("Placas de rede", RedeCompleta);
            Etapa("TCP, DNS e ping", RedeTesteCompleto);
            Etapa("Travamentos e erros (14 dias)", TravamentosCompleto);
            Etapa("Todos os serviços do Windows", Servicos);
            Etapa("Programas instalados", Programas);
            Etapa("Apps da Microsoft Store", Loja);
        }

        void Etapa(string t, Action<StringBuilder> a) { etapas.Add(new KeyValuePair<string, Action<StringBuilder>>(t, a)); }

        public static bool EhAdmin()
        {
            try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
            catch { return false; }
        }

        public void Rodar()
        {
            var t0 = DateTime.Now;
            Relatorio.AppendLine(new string('=', 64));
            Relatorio.AppendLine("  DIAGNÓSTICO ITTOKKIBOOST");
            Relatorio.AppendLine(new string('=', 64));
            Relatorio.AppendLine("Data: " + t0.ToString("dd/MM/yyyy HH:mm"));
            Relatorio.AppendLine("Administrador: " + SimNao(Admin));
            Relatorio.AppendLine("Versão do aplicativo: " + Programa.Versao);
            for (int i = 0; i < etapas.Count; i++)
            {
                var p = Passo; if (p != null) p(i, etapas.Count, etapas[i].Key);
                Executar(etapas[i].Key, etapas[i].Value);
            }
            var f = Passo; if (f != null) f(etapas.Count, etapas.Count, "Pronto");
            Dados["data"] = t0.ToString("yyyy-MM-ddTHH:mm:ss");
            Dados["versao"] = Programa.Versao;
            Dados["administrador"] = Admin;
            Dados["etapas_com_erro"] = Erros;
            Relatorio.AppendLine();
            Relatorio.AppendLine("Duração: " + (int)(DateTime.Now - t0).TotalSeconds + " s | Etapas com erro: " + Erros);
        }

        void Executar(string titulo, Action<StringBuilder> acao)
        {
            var sb = new StringBuilder();
            try
            {
                Exception falha = null;
                var t = new Thread(() => { try { acao(sb); } catch (Exception e) { falha = e; } });
                t.IsBackground = true;
                t.SetApartmentState(ApartmentState.MTA);
                t.Start();
                if (!t.Join(90000)) { Erros++; Cabecalho(titulo); Relatorio.AppendLine("ERRO: a etapa passou do tempo limite"); return; }
                Cabecalho(titulo);
                Relatorio.Append(sb);
                if (falha != null) { Erros++; Relatorio.AppendLine("ERRO: " + falha.Message); }
            }
            catch (Exception e) { Erros++; Relatorio.AppendLine("ERRO: " + e.Message); }
        }

        void Cabecalho(string titulo)
        {
            Relatorio.AppendLine();
            Relatorio.AppendLine("==================== " + titulo.ToUpper(CultureInfo.GetCultureInfo("pt-BR")) + " ====================");
        }

        // ------------------------------------------------------------ apoio

        public static string Texto(object v)
        {
            if (v == null) return "";
            if (v is bool) return SimNao((bool)v);
            var bytes = v as byte[];
            if (bytes != null) return string.Join(",", bytes.Take(64).Select(b => b.ToString()));
            if (!(v is string))
            {
                var e = v as IEnumerable;
                if (e != null) return string.Join(",", e.Cast<object>().Select(Texto));
            }
            if (v is double) return ((double)v).ToString("0.##", CultureInfo.GetCultureInfo("pt-BR"));
            return Convert.ToString(v, CultureInfo.InvariantCulture).Replace("\r", " ").Replace("\n", " ").Trim();
        }

        static string SimNao(bool b) { return b ? "Sim" : "Não"; }

        public static Func<string, string, string, List<Linha>> Simulador;
        public static List<Linha> Wmi(string ns, string classe, string campos = "*", string onde = null)
        {
            if (Simulador != null) return Simulador(ns, classe, onde);
            var saida = new List<Linha>();
            var q = "SELECT " + campos + " FROM " + classe + (onde == null ? "" : " WHERE " + onde);
            var escopo = new ManagementScope(@"\\.\" + ns);
            var opc = new EnumerationOptions { Timeout = TimeSpan.FromSeconds(75), ReturnImmediately = true, Rewindable = false };
            using (var b = new ManagementObjectSearcher(escopo, new ObjectQuery(q), opc))
            using (var r = b.Get())
                foreach (ManagementBaseObject o in r)
                {
                    var l = new Linha();
                    foreach (PropertyData p in o.Properties) l[p.Name] = p.Value;
                    saida.Add(l);
                    o.Dispose();
                }
            return saida;
        }

        static List<Linha> WmiOuVazio(string ns, string classe, string campos = "*", string onde = null)
        {
            try { return Wmi(ns, classe, campos, onde); } catch { return new List<Linha>(); }
        }

        const string CIM = @"root\cimv2";

        static void Tabela(StringBuilder sb, IEnumerable<Linha> linhas, params string[] cols)
        {
            var ls = linhas.Select(l => cols.Select(c => Cortar(l.T(c), 90)).ToArray()).ToList();
            if (ls.Count == 0) { sb.AppendLine("(nada encontrado)"); return; }
            var w = cols.Select((c, i) => Math.Max(c.Length, ls.Max(x => x[i].Length))).ToArray();
            sb.AppendLine(string.Join("  ", cols.Select((c, i) => c.PadRight(w[i]))).TrimEnd());
            sb.AppendLine(string.Join("  ", w.Select(n => new string('-', n))));
            foreach (var x in ls) sb.AppendLine(string.Join("  ", x.Select((c, i) => c.PadRight(w[i]))).TrimEnd());
        }

        static string Cortar(string s, int n) { return s.Length <= n ? s : s.Substring(0, n - 1) + "…"; }

        static void Campos(StringBuilder sb, Linha l, params string[] cols)
        {
            int w = cols.Max(c => c.Length);
            foreach (var c in cols) sb.AppendLine(c.PadRight(w) + " : " + l.T(c));
        }

        RegistryKey Abrir(string caminho)
        {
            int i = caminho.IndexOf('\\');
            string raiz = caminho.Substring(0, i), resto = caminho.Substring(i + 1);
            if (raiz == "HKCU")
            {
                if (!string.IsNullOrEmpty(sid))
                {
                    var k = RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Registry64).OpenSubKey(sid + "\\" + resto);
                    if (k != null) return k;
                }
                return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64).OpenSubKey(resto);
            }
            return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(resto);
        }

        object Valor(string caminho, string nome)
        {
            try { using (var k = Abrir(caminho)) return k == null ? null : k.GetValue(nome); } catch { return null; }
        }

        void Chave(StringBuilder sb, string caminho)
        {
            try
            {
                using (var k = Abrir(caminho))
                {
                    if (k == null) { sb.AppendLine(caminho + " : (não existe)"); return; }
                    var nomes = k.GetValueNames();
                    if (nomes.Length == 0) { sb.AppendLine(caminho + " : (sem valores)"); return; }
                    sb.AppendLine("[" + caminho + "]");
                    foreach (var n in nomes) sb.AppendLine("  " + (n == "" ? "(padrão)" : n) + " = " + Cortar(Texto(k.GetValue(n, null, RegistryValueOptions.DoNotExpandEnvironmentNames)), 300));
                }
            }
            catch (Exception e) { sb.AppendLine(caminho + " : " + e.Message); }
        }

        public static string Comando(string arquivo, string args, int segundos = 30)
        {
            var cam = Path.IsPathRooted(arquivo) ? arquivo : Path.Combine(Environment.SystemDirectory, arquivo);
            if (!File.Exists(cam)) return "(" + arquivo + " não encontrado)";
            var cp = Encoding.GetEncoding(CultureInfo.InstalledUICulture.TextInfo.OEMCodePage);
            var psi = new ProcessStartInfo(cam, args)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = cp, StandardErrorEncoding = cp
            };
            using (var p = Process.Start(psi))
            {
                var o = p.StandardOutput.ReadToEndAsync();
                var e = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(segundos * 1000)) { try { p.Kill(); } catch { } return "(" + arquivo + " passou do tempo limite)"; }
                Task.WaitAll(new Task[] { o, e }, 3000);
                var s = (o.IsCompleted ? o.Result : "").Trim();
                return s.Length > 0 ? s : (e.IsCompleted ? e.Result : "").Trim();
            }
        }

        static double GB(double bytes) { return Math.Round(bytes / 1073741824.0, 1); }

        // ------------------------------------------------------------ peças

        public static List<Nucleo> Nucleos()
        {
            var lista = new List<Nucleo>();
            uint n;
            GetSystemCpuSetInformation(IntPtr.Zero, 0, out n, IntPtr.Zero, 0);
            if (n == 0) return lista;
            var buf = Marshal.AllocHGlobal((int)n);
            try
            {
                if (!GetSystemCpuSetInformation(buf, n, out n, IntPtr.Zero, 0)) return lista;
                int off = 0;
                while (off < n)
                {
                    int tam = Marshal.ReadInt32(buf, off);
                    if (tam <= 0) break;
                    lista.Add(new Nucleo
                    {
                        Logico = Marshal.ReadByte(buf, off + 14), Fisico = Marshal.ReadByte(buf, off + 15),
                        Cache = Marshal.ReadByte(buf, off + 16), Classe = Marshal.ReadByte(buf, off + 18)
                    });
                    off += tam;
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
            return lista;
        }

        public List<Placa> Placas()
        {
            var presentes = WmiOuVazio(CIM, "Win32_VideoController", "Name,PNPDeviceID");
            var ids = presentes.Select(p => Regex.Match(p.T("PNPDeviceID"), @"VEN_[0-9A-F]{4}&DEV_[0-9A-F]{4}", RegexOptions.IgnoreCase).Value.ToUpperInvariant()).Where(x => x != "").ToList();
            var saida = new List<Placa>();
            const string classe = @"HKLM\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
            using (var k = Abrir(classe))
            {
                if (k == null) return saida;
                foreach (var sub in k.GetSubKeyNames().Where(s => Regex.IsMatch(s, @"^\d{4}$")))
                {
                    try
                    {
                        using (var g = k.OpenSubKey(sub))
                        {
                            var nome = g.GetValue("DriverDesc") as string;
                            if (string.IsNullOrEmpty(nome)) continue;
                            var id = (g.GetValue("MatchingDeviceId") as string ?? "").ToUpperInvariant();
                            var m = Regex.Match(id, @"VEN_[0-9A-F]{4}&DEV_[0-9A-F]{4}").Value;
                            if (ids.Count > 0 && m != "" && !ids.Contains(m)) continue;
                            double vram = 0;
                            var q = g.GetValue("HardwareInformation.qwMemorySize");
                            if (q is long) vram = (long)q;
                            else if (q is byte[] && ((byte[])q).Length >= 8) vram = BitConverter.ToUInt64((byte[])q, 0);
                            if (vram <= 0)
                            {
                                var o = g.GetValue("HardwareInformation.MemorySize");
                                if (o is int) vram = (uint)(int)o;
                                else if (o is byte[] && ((byte[])o).Length >= 4) vram = BitConverter.ToUInt32((byte[])o, 0);
                            }
                            bool ded = Regex.IsMatch(nome, @"NVIDIA|GeForce|Quadro|RTX|GTX|Radeon RX|Radeon Pro|Radeon\(TM\) RX|Arc(\(TM\))? [AB]\d", RegexOptions.IgnoreCase);
                            saida.Add(new Placa
                            {
                                Nome = nome, VramGB = GB(vram), Tipo = ded ? "Dedicada" : "Integrada",
                                Marca = Regex.IsMatch(nome, "NVIDIA|GeForce|Quadro") ? "NVIDIA" : Regex.IsMatch(nome, "AMD|Radeon") ? "AMD" : nome.Contains("Intel") ? "Intel" : "Outra",
                                Driver = g.GetValue("DriverVersion") as string ?? "", Data = g.GetValue("DriverDate") as string ?? ""
                            });
                        }
                    }
                    catch { }
                }
            }
            return saida;
        }

        static List<Linha> Telas()
        {
            var r = new List<Linha>();
            for (uint i = 0; ; i++)
            {
                var d = new DISPLAY_DEVICE(); d.cb = Marshal.SizeOf(d);
                if (!EnumDisplayDevices(null, i, ref d, 0)) break;
                if ((d.StateFlags & 1) == 0) continue;
                var a = new DEVMODE(); a.dmSize = (ushort)Marshal.SizeOf(a);
                if (!EnumDisplaySettings(d.DeviceName, -1, ref a)) continue;
                uint max = a.dmDisplayFrequency;
                var m = new DEVMODE(); m.dmSize = (ushort)Marshal.SizeOf(m);
                for (int j = 0; EnumDisplaySettings(d.DeviceName, j, ref m); j++)
                    if (m.dmPelsWidth == a.dmPelsWidth && m.dmPelsHeight == a.dmPelsHeight && m.dmDisplayFrequency > max) max = m.dmDisplayFrequency;
                var l = new Linha();
                l["Resolucao"] = a.dmPelsWidth + "x" + a.dmPelsHeight;
                l["HzAtual"] = a.dmDisplayFrequency; l["HzMaximo"] = max;
                l["Placa"] = d.DeviceString; l["Principal"] = (d.StateFlags & 4) != 0;
                r.Add(l);
            }
            return r;
        }

        // ------------------------------------------------------------ etapas

        void Item(StringBuilder sb, string nome, string valor)
        {
            if (Regex.Replace(valor ?? "", @"[\s|/().,]|build|núcleos|threads", "").Length == 0) valor = "não deu para ler";
            Ficha.Add(new KeyValuePair<string, string>(nome, valor));
            sb.AppendLine(nome.PadRight(22) + valor);
        }

        static string Tentar(Func<string> f) { try { return f() ?? "?"; } catch { return "?"; } }

        void Resumo(StringBuilder sb)
        {
            var cs = WmiOuVazio(CIM, "Win32_ComputerSystem").FirstOrDefault() ?? new Linha();
            var os = WmiOuVazio(CIM, "Win32_OperatingSystem").FirstOrDefault() ?? new Linha();
            var cpu = WmiOuVazio(CIM, "Win32_Processor").FirstOrDefault() ?? new Linha();
            var mb = WmiOuVazio(CIM, "Win32_BaseBoard", "Manufacturer,Product").FirstOrDefault() ?? new Linha();
            var bios = WmiOuVazio(CIM, "Win32_BIOS", "SMBIOSBIOSVersion,ReleaseDate").FirstOrDefault() ?? new Linha();
            var mem = WmiOuVazio(CIM, "Win32_PhysicalMemory");
            const string cv = @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion";

            var notebook = new HashSet<int> { 8, 9, 10, 11, 12, 14, 18, 21, 31, 32 };
            var ch = WmiOuVazio(CIM, "Win32_SystemEnclosure", "ChassisTypes").FirstOrDefault();
            object tipos = null; if (ch != null) ch.TryGetValue("ChassisTypes", out tipos);
            tipoPC = tipos is IEnumerable && ((IEnumerable)tipos).Cast<object>().Any(x => notebook.Contains(Convert.ToInt32(x))) ? "Notebook" : "PC de mesa";
            Dados["tipo_pc"] = tipoPC;

            Item(sb, "Tipo de PC", tipoPC);
            Item(sb, "Fabricante/modelo", (cs.T("Manufacturer") + " " + cs.T("Model")).Trim());
            Item(sb, "Placa-mãe", (mb.T("Manufacturer") + " " + mb.T("Product")).Trim());
            Item(sb, "BIOS", bios.T("SMBIOSBIOSVersion") + " (" + DataWmi(bios.T("ReleaseDate")) + ")");
            var edicao = Texto(Valor(cv, "DisplayVersion")); if (edicao == "") edicao = Texto(Valor(cv, "ReleaseId"));
            Item(sb, "Windows", os.T("Caption") + " " + edicao + " build " + Texto(Valor(cv, "CurrentBuild")) + "." + Texto(Valor(cv, "UBR")));
            Dados["windows"] = os.T("Caption"); Dados["windows_build"] = Texto(Valor(cv, "CurrentBuild"));

            var uefi = ModoUefi(); var sec = Valor(@"HKLM\SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled");
            var sbTxt = sec == null ? "não suportado" : Texto(sec) == "1" ? "ligado" : "desligado";
            Item(sb, "Boot / Secure Boot", (uefi ? "UEFI" : "Legacy/CSM") + " / " + sbTxt);
            var tpm = Tpm(); Item(sb, "TPM", tpm);
            Dados["uefi"] = uefi; Dados["secure_boot"] = sbTxt; Dados["tpm"] = tpm;

            Item(sb, "Processador", cpu.T("Name") + " | " + cpu.T("NumberOfCores") + " núcleos / " + cpu.T("NumberOfLogicalProcessors") + " threads");
            Dados["cpu"] = cpu.T("Name"); Dados["cpu_nucleos"] = (int)cpu.N("NumberOfCores"); Dados["cpu_threads"] = (int)cpu.N("NumberOfLogicalProcessors");
            var nuc = new List<Nucleo>(); try { nuc = Nucleos(); } catch { }
            bool hib = nuc.Select(x => x.Classe).Distinct().Count() > 1;
            Item(sb, "CPU híbrida (P/E)", nuc.Count == 0 ? "?" : hib ? "Sim" : "Não");
            Dados["cpu_hibrida"] = hib; Dados["cpu_blocos_cache"] = nuc.Select(x => x.Cache).Distinct().Count();

            long kb = 0; try { if (!GetPhysicallyInstalledSystemMemory(out kb)) kb = 0; } catch { }
            double soma = Math.Round(mem.Sum(m => m.N("Capacity")) / 1073741824.0), firmware = Math.Round(kb / 1048576.0), usa = Math.Round(cs.N("TotalPhysicalMemory") / 1073741824.0, 1);
            double total = soma > 0 ? soma : firmware > 0 ? firmware : Math.Ceiling(usa);
            var tipo = mem.Select(m => (int)m.N("SMBIOSMemoryType")).FirstOrDefault();
            var nt = new Dictionary<int, string> { { 24, "DDR3" }, { 26, "DDR4" }, { 30, "LPDDR4" }, { 34, "DDR5" }, { 35, "LPDDR5" } };
            foreach (var m in mem) { double a = m.N("ConfiguredClockSpeed"), b = m.N("Speed"); if (a > 0 && b > 0 && Math.Abs(b - 2 * a) <= b * 0.04) m["ConfiguredClockSpeed"] = b; }
            var vel = string.Join(", ", mem.Where(m => m.N("ConfiguredClockSpeed") > 0).Select(m => m.T("ConfiguredClockSpeed") + " MHz").Distinct());
            var pt = CultureInfo.GetCultureInfo("pt-BR");
            var pentes = mem.Count == 0 ? "" : " (" + string.Join(" + ", mem.Select(m => Math.Round(m.N("Capacity") / 1073741824.0).ToString(pt))) + " GB, " + mem.Count + (mem.Count == 1 ? " pente)" : " pentes)");
            Item(sb, "Memória instalada", total <= 0 ? "não deu para ler" : total.ToString(pt) + " GB " + (nt.ContainsKey(tipo) ? nt[tipo] : "") + pentes + (vel == "" ? "" : " | " + vel));
            Item(sb, "RAM para o Windows", usa <= 0 ? "não deu para ler" : usa.ToString("0.#", pt) + " GB");
            if (soma > 0 && firmware > 0 && soma != firmware) Item(sb, "Conferência da memória", "os pentes somam " + soma.ToString(pt) + " GB e a BIOS informa " + firmware.ToString(pt) + " GB");
            Dados["ram_windows_gb"] = usa; Dados["ram_bios_gb"] = firmware; Dados["ram_soma_pentes_gb"] = soma;
            int slots = (int)WmiOuVazio(CIM, "Win32_PhysicalMemoryArray", "MemoryDevices").Sum(x => x.N("MemoryDevices")); Dados["ram_slots"] = slots;
            var canal = Canais(mem, slots, tipo); Item(sb, "Canais de memória", canal);
            Dados["ram_gb"] = total; Dados["ram_pentes"] = mem.Count; Dados["ram_mhz"] = vel; Dados["ram_canais"] = canal;

            var gp = Placas(); placasLidas = gp;
            double modulo = mem.Select(m => m.N("Speed")).DefaultIfEmpty(0).Min(); Dados["ram_mhz_modulo"] = modulo;
            try { telasLidas = Telas(); } catch { }
            foreach (var g in gp) Item(sb, "Placa de vídeo", g.Nome + " | " + g.Tipo + " | " + g.VramGB.ToString("0.#", CultureInfo.GetCultureInfo("pt-BR")) + " GB | driver " + g.Driver + " (" + g.Data + ")");
            Dados["gpus"] = gp.Select(g => new Dictionary<string, object> { { "nome", g.Nome }, { "tipo", g.Tipo }, { "vram_gb", g.VramGB }, { "driver", g.Driver }, { "data", g.Data } }).ToList();

            Item(sb, "Disco do Windows", Tentar(DiscoSistema));
            var bat = WmiOuVazio(@"root\wmi", "BatteryStatus", "PowerOnline");
            var en = bat.Count == 0 ? "Sem bateria" : bat.Any(b => b.T("PowerOnline") == "Sim") ? "Notebook na tomada" : "Notebook NA BATERIA";
            Item(sb, "Energia", en); Dados["energia"] = en;
            foreach (var t in telasLidas)
                Item(sb, "Tela", t.T("Resolucao") + " a " + t.T("HzAtual") + " Hz (máximo " + t.T("HzMaximo") + " Hz) via " + t.T("Placa"));
            Dados["telas"] = telasLidas.Select(t => new Dictionary<string, object> { { "resolucao", t.T("Resolucao") }, { "hz", t.N("HzAtual") }, { "hz_max", t.N("HzMaximo") }, { "via", t.T("Placa") } }).ToList();
            var mon = WmiOuVazio(@"root\wmi", "WmiMonitorID", "UserFriendlyName").Select(m =>
            {
                object o; m.TryGetValue("UserFriendlyName", out o);
                return o is IEnumerable ? new string(((IEnumerable)o).Cast<object>().Select(x => (char)Convert.ToInt32(x)).Where(c => c != 0).ToArray()).Trim() : "";
            }).Where(x => x != "").ToList();
            Item(sb, "Monitores", mon.Count == 0 ? "?" : string.Join(" ; ", mon));
            sb.AppendLine("Ligado desde".PadRight(22) + DataWmi(os.T("LastBootUpTime"), true));
        }

        static string DataWmi(string s, bool hora = false)
        {
            try { return ManagementDateTimeConverter.ToDateTime(s).ToString(hora ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy"); } catch { return s; }
        }

        static string Canais(List<Linha> mem, int slots, int tipo)
        {
            if (mem.Count == 0) return "não deu para ler";
            var caps = mem.Select(m => Math.Round(m.N("Capacity") / 1073741824.0)).ToList(); var desc = string.Join(" + ", caps) + " GB";
            if (tipo == 27 || tipo == 28 || tipo == 29 || tipo == 30 || tipo == 35) return "Memória soldada (" + desc + "), canais não confirmados";
            if (mem.Count == 1) return "Single channel (1 pente de " + caps[0] + " GB)";
            var locais = mem.Select(m =>
            {
                var l = (m.T("DeviceLocator") + " " + m.T("BankLabel")).ToUpperInvariant(); var c = Regex.Match(l, @"CHANNEL[\s_-]*([A-H0-9])|DIMM[_ ]?([A-H])\d?|\b([A-H])\d\b"); if (!c.Success) return null;
                return Regex.Match(l, @"CONTROLLER\s*\d").Value + c.Groups.Cast<Group>().Skip(1).First(g => g.Success).Value;
            }).ToList();
            int canais = locais.Any(x => x == null) ? 0 : locais.Distinct().Count(); bool mesmo = canais == 1 && slots >= 4;
            if (caps.Distinct().Count() > 1) return "Misto (" + desc + ")" + (mesmo ? ", todos no mesmo canal" : "");
            if (mesmo) return "Single channel (" + desc + " no mesmo canal)";
            return (canais >= 2 || slots == 2 ? "Dual channel (" : "Provável dual channel (") + desc + ")";
        }

        static bool ModoUefi()
        {
            uint t;
            try { if (GetFirmwareType(out t)) return t == 2; } catch { }
            return false;
        }

        static string Tpm()
        {
            try
            {
                var t = Wmi(@"root\cimv2\Security\MicrosoftTpm", "Win32_Tpm").FirstOrDefault();
                if (t == null) return "nenhum detectado";
                return t.T("SpecVersion").Split(',')[0].Trim() + (t.T("IsEnabled_InitialValue") == "Não" ? " (desligado)" : "");
            }
            catch { return EhAdmin() ? "nenhum detectado" : "não deu para ler sem administrador"; }
        }

        string DiscoSistema()
        {
            var letra = Environment.SystemDirectory.Substring(0, 1);
            var d = DiscoDaLetra(letra);
            if (d == null) return "?";
            Dados["disco_windows"] = Midia(d) + " " + Barramento(d);
            return d.T("FriendlyName") + " | " + Midia(d) + " | " + Barramento(d);
        }

        static List<Linha> particoes, discos;
        static void CarregarDiscos()
        {
            if (discos != null) return;
            discos = WmiOuVazio(@"root\Microsoft\Windows\Storage", "MSFT_PhysicalDisk");
            particoes = WmiOuVazio(@"root\Microsoft\Windows\Storage", "MSFT_Partition", "DriveLetter,DiskNumber");
        }
        static Linha DiscoDaLetra(string letra)
        {
            CarregarDiscos();
            var p = particoes.FirstOrDefault(x => { object o; return x.TryGetValue("DriveLetter", out o) && o != null && Convert.ToChar(o).ToString().Equals(letra, StringComparison.OrdinalIgnoreCase); });
            return p == null ? null : discos.FirstOrDefault(d => d.T("DeviceId") == p.T("DiskNumber"));
        }
        static string Midia(Linha d) { switch ((int)d.N("MediaType")) { case 3: return "HD"; case 4: return "SSD"; default: return (int)d.N("BusType") == 17 ? "SSD" : "não informado"; } }
        static string Barramento(Linha d) { switch ((int)d.N("BusType")) { case 17: return "NVMe"; case 11: return "SATA"; case 7: return "USB"; case 8: return "RAID"; case 3: return "ATA"; case 10: return "SAS"; default: return "tipo " + d.T("BusType"); } }

        void Seguranca(StringBuilder sb)
        {
            sb.AppendLine("Modo de boot: " + (ModoUefi() ? "UEFI" : "Legacy/CSM"));
            Chave(sb, @"HKLM\SYSTEM\CurrentControlSet\Control\SecureBoot\State");
            sb.AppendLine("TPM: " + Tpm());
            var dg = WmiOuVazio(@"root\Microsoft\Windows\DeviceGuard", "Win32_DeviceGuard").FirstOrDefault();
            if (dg != null)
            {
                Campos(sb, dg, "VirtualizationBasedSecurityStatus", "SecurityServicesConfigured", "SecurityServicesRunning");
                Dados["hvci_rodando"] = dg.T("SecurityServicesRunning").Split(',').Contains("2");
                Dados["vbs_status"] = dg.T("VirtualizationBasedSecurityStatus");
            }
            Chave(sb, @"HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity");
            foreach (var v in WmiOuVazio(@"root\cimv2\Security\MicrosoftVolumeEncryption", "Win32_EncryptableVolume", "DriveLetter,ProtectionStatus"))
            {
                var s = v.T("ProtectionStatus"); s = s == "1" ? "ligado" : s == "0" ? "desligado" : "desconhecido";
                sb.AppendLine("BitLocker " + v.T("DriveLetter") + " " + s);
                if (v.T("DriveLetter").StartsWith("C")) Dados["bitlocker_c"] = s;
            }
            var mp = WmiOuVazio(@"root\Microsoft\Windows\Defender", "MSFT_MpComputerStatus").FirstOrDefault();
            if (mp != null) Campos(sb, mp, "AMRunningMode", "RealTimeProtectionEnabled", "IsTamperProtected");
            sb.AppendLine("Antivírus registrados:");
            var av = WmiOuVazio(@"root\SecurityCenter2", "AntiVirusProduct", "displayName,productState");
            Tabela(sb, av, "displayName", "productState");
            Dados["antivirus"] = av.Select(a => a.T("displayName")).ToList();
            sb.AppendLine("Recursos opcionais do Windows ligados:");
            Tabela(sb, WmiOuVazio(CIM, "Win32_OptionalFeature", "Name,InstallState", "InstallState=1").Where(f => Regex.IsMatch(f.T("Name"), "VirtualMachinePlatform|Hyper-V|HypervisorPlatform|Subsystem-Linux|Sandbox")), "Name");
        }

        void Processador(StringBuilder sb)
        {
            foreach (var c in Wmi(CIM, "Win32_Processor")) Campos(sb, c, "Name", "NumberOfCores", "NumberOfLogicalProcessors", "MaxClockSpeed", "CurrentClockSpeed", "L2CacheSize", "L3CacheSize", "VirtualizationFirmwareEnabled");
            var n = Nucleos();
            if (n.Count > 0)
            {
                int max = n.Max(x => x.Classe);
                sb.AppendLine("Lógicos de desempenho: " + string.Join(",", n.Where(x => x.Classe == max).Select(x => x.Logico)));
                sb.AppendLine("Lógicos de eficiência: " + string.Join(",", n.Where(x => x.Classe != max).Select(x => x.Logico)));
                foreach (var g in n.GroupBy(x => x.Cache)) sb.AppendLine("Bloco de cache " + g.Key + ": lógicos " + string.Join(",", g.Select(x => x.Logico)));
            }
            Chave(sb, @"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl");
        }

        void Memoria(StringBuilder sb)
        {
            var m = Wmi(CIM, "Win32_PhysicalMemory");
            foreach (var x in m) x["GB"] = Math.Round(x.N("Capacity") / 1073741824.0);
            Tabela(sb, m, "DeviceLocator", "BankLabel", "Manufacturer", "PartNumber", "GB", "Speed", "ConfiguredClockSpeed");
            Dados["ram_partnumber"] = m.Select(x => x.T("PartNumber")).ToList();
            var cs = WmiOuVazio(CIM, "Win32_ComputerSystem", "AutomaticManagedPagefile").FirstOrDefault();
            if (cs != null) sb.AppendLine("Paginação automática: " + cs.T("AutomaticManagedPagefile"));
            Tabela(sb, WmiOuVazio(CIM, "Win32_PageFileUsage"), "Name", "AllocatedBaseSize", "CurrentUsage", "PeakUsage");
            Chave(sb, @"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management");
            Chave(sb, @"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters");
        }

        public static string Smi()
        {
            var a = Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe");
            if (File.Exists(a)) return a;
            a = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"NVIDIA Corporation\NVSMI\nvidia-smi.exe");
            return File.Exists(a) ? a : null;
        }

        void Video(StringBuilder sb)
        {
            foreach (var g in Placas()) sb.AppendLine(g.Nome + " | " + g.Tipo + " | " + g.VramGB + " GB | driver " + g.Driver + " | " + g.Data);
            sb.AppendLine(); sb.AppendLine("Telas:");
            Tabela(sb, Telas(), "Resolucao", "HzAtual", "HzMaximo", "Principal", "Placa");
            var smi = Smi();
            if (smi != null)
            {
                sb.AppendLine(Comando(smi, "--query-gpu=name,driver_version,pstate,temperature.gpu,power.draw,power.limit,clocks.gr,clocks.mem,pcie.link.gen.current,pcie.link.width.current,pcie.link.width.max --format=csv"));
                var bar = Regex.Match(Comando(smi, "-q -d MEMORY"), @"BAR1 Memory Usage\s+Total\s*:\s*(\d+)\s*MiB");
                if (bar.Success)
                {
                    int mb = int.Parse(bar.Groups[1].Value);
                    var r = mb > 256 ? "ligado" : "desligado";
                    sb.AppendLine("Re-Size BAR: " + r + " (BAR1 de " + mb + " MB)");
                    Dados["resize_bar"] = r;
                }
            }
            else sb.AppendLine("Re-Size BAR: não dá para ler nesta placa, conferir no painel do driver");
            var hs = Valor(@"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode");
            Dados["hags"] = hs == null ? "padrão" : Texto(hs) == "2" ? "ligado" : "desligado";
            Chave(sb, @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers");
            Chave(sb, @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\Scheduler");
            Chave(sb, @"HKCU\Software\Microsoft\DirectX\UserGpuPreferences");
            foreach (var t in WmiOuVazio(@"root\wmi", "MSAcpi_ThermalZoneTemperature", "InstanceName,CurrentTemperature"))
                sb.AppendLine("Temperatura ACPI (aproximada, pode não ser a CPU): " + (t.N("CurrentTemperature") / 10 - 273.15).ToString("0.0") + " °C");
        }

        void Boot(StringBuilder sb)
        {
            var b = Comando("bcdedit.exe", "/enum {current}"); sb.AppendLine(b);
            var f = Regex.Matches(b, @"^(useplatformclock|useplatformtick|disabledynamictick|tscsyncpolicy|usefirmwarepcisettings|hypervisorlaunchtype|x2apicpolicy|truncatememory|removememory|numproc)\s+(\S+)", RegexOptions.Multiline | RegexOptions.IgnoreCase).Cast<Match>().ToList();
            sb.AppendLine("Ajustes de relógio e virtualização presentes: " + (f.Count == 0 ? "nenhum" : string.Join(", ", f.Select(x => x.Groups[1].Value + " = " + x.Groups[2].Value))));
            Dados["boot_forcado"] = string.Join(", ", f.Where(x => Regex.IsMatch(x.Groups[1].Value, "useplatform|disabledynamictick", RegexOptions.IgnoreCase) && Regex.IsMatch(x.Groups[2].Value, "yes|sim", RegexOptions.IgnoreCase)).Select(x => x.Groups[1].Value));
        }

        void Armazenamento(StringBuilder sb)
        {
            CarregarDiscos();
            foreach (var d in discos)
            {
                d["Tipo"] = Midia(d); d["Conexao"] = Barramento(d); d["GB"] = Math.Round(d.N("Size") / 1073741824.0);
                switch ((int)d.N("HealthStatus")) { case 0: d["Saude"] = "OK"; break; case 1: d["Saude"] = "ATENÇÃO"; break; case 2: d["Saude"] = "RUIM"; break; default: d["Saude"] = "?"; break; }
            }
            Tabela(sb, discos, "FriendlyName", "Tipo", "Conexao", "Saude", "GB");
            var vols = new List<Linha>();
            foreach (var v in DriveInfo.GetDrives().Where(x => x.DriveType == DriveType.Fixed && x.IsReady))
            {
                var l = new Linha(); var d = DiscoDaLetra(v.Name.Substring(0, 1));
                l["Letra"] = v.Name.Substring(0, 2); l["LivreGB"] = GB(v.TotalFreeSpace); l["TotalGB"] = GB(v.TotalSize);
                l["Disco"] = d == null ? "?" : d.T("FriendlyName") + " (" + Midia(d) + ")";
                vols.Add(l);
            }
            Tabela(sb, vols, "Letra", "LivreGB", "TotalGB", "Disco");
            volumesLidos = vols;
            Dados["volumes"] = vols.Select(l => new Dictionary<string, object> { { "letra", l.T("Letra") }, { "livre_gb", l.N("LivreGB") }, { "total_gb", l.N("TotalGB") }, { "disco", l.T("Disco") } }).ToList();
            sb.AppendLine(Comando("fsutil.exe", "behavior query DisableDeleteNotify"));
            Chave(sb, @"HKLM\SYSTEM\CurrentControlSet\Control\FileSystem");
        }

        void Servicos(StringBuilder sb)
        {
            var s = ListaServicos().OrderBy(x => x.T("Name")).ToList();
            Tabela(sb, s, "Name", "StartMode", "State", "DisplayName");
            Dados["servicos_desativados"] = s.Where(x => x.T("StartMode") == "Disabled").Select(x => x.T("Name")).ToList();
        }

        void Inicializacao(StringBuilder sb)
        {
            var r = new List<Linha>();
            foreach (var p in new[] { @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run|Run", @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run|Run", @"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run|Run32" })
            {
                var x = p.Split('|');
                using (var k = Abrir(x[0]))
                {
                    if (k == null) continue;
                    foreach (var n in k.GetValueNames().Where(n => n != ""))
                    {
                        var ap = Valor(x[0].Substring(0, 4) + @"\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\" + x[1], n) as byte[];
                        var l = new Linha();
                        l["Nome"] = n; l["Ligado"] = ap == null || ap.Length == 0 || (ap[0] & 1) == 0;
                        l["Comando"] = Texto(k.GetValue(n));
                        r.Add(l);
                    }
                }
            }
            foreach (var par in new[] { PastaUsuario("APPDATA") + @"\Microsoft\Windows\Start Menu\Programs\Startup|HKCU", Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup) + "|HKLM" })
            {
                var x = par.Split('|'); if (!Directory.Exists(x[0])) continue;
                foreach (var a in Directory.GetFiles(x[0]).Where(f => !f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)))
                {
                    var ap = Valor(x[1] + @"\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder", Path.GetFileName(a)) as byte[];
                    var l = new Linha(); l["Nome"] = Path.GetFileNameWithoutExtension(a); l["Ligado"] = ap == null || ap.Length == 0 || (ap[0] & 1) == 0; l["Comando"] = "pasta Inicializar"; r.Add(l);
                }
            }
            Tabela(sb, r.OrderBy(l => l.T("Nome")), "Nome", "Ligado", "Comando");
            Dados["inicializacao"] = r.Where(l => l.T("Ligado") == "Sim").Select(l => l.T("Nome")).ToList();
        }

        void Loja(StringBuilder sb)
        {
            using (var k = Abrir(@"HKCU\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages"))
            {
                if (k == null) { sb.AppendLine("(não deu para ler)"); return; }
                foreach (var n in k.GetSubKeyNames().Select(x => x.Split('_')[0]).Distinct().OrderBy(x => x)) sb.AppendLine(n);
            }
        }

        List<Linha> instalados;
        List<Linha> Instalados()
        {
            if (instalados != null) return instalados;
            var r = new List<Linha>();
            foreach (var c in new[] { @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall" })
                using (var k = Abrir(c))
                {
                    if (k == null) continue;
                    foreach (var s in k.GetSubKeyNames())
                        using (var x = k.OpenSubKey(s))
                        {
                            var n = x == null ? null : x.GetValue("DisplayName") as string;
                            if (string.IsNullOrEmpty(n)) continue;
                            var l = new Linha(); l["Nome"] = n; l["Versao"] = Texto(x.GetValue("DisplayVersion")); l["Empresa"] = Texto(x.GetValue("Publisher")); r.Add(l);
                        }
                }
            return instalados = r.GroupBy(l => l.T("Nome")).Select(g => g.First()).OrderBy(l => l.T("Nome")).ToList();
        }

        void Programas(StringBuilder sb) { Tabela(sb, Instalados(), "Nome", "Versao", "Empresa"); }

        void Jogos(StringBuilder sb)
        {
            var nomes = new List<string>();
            var f = new Regex(@"Steam|Riot|VALORANT|League of Legends|Epic Games|Battle\.net|EA app|Ubisoft|Rockstar|GOG|Roblox|Minecraft|Fortnite|Counter-Strike|Call of Duty|Garena|BlueStacks|LDPlayer|MuMu|GameLoop|FACEIT|Discord|OBS|Streamlabs|Afterburner|RivaTuner|NVIDIA App|GeForce Experience|AMD Software|Adrenalin|Arc Control|Razer|G HUB|iCUE|SteelSeries|HyperX|Wallpaper Engine|Overwolf|Medal", RegexOptions.IgnoreCase);
            Tabela(sb, Instalados().Where(l => f.IsMatch(l.T("Nome"))), "Nome", "Versao");
            sb.AppendLine("--- Steam ---");
            var steam = Texto(Valor(@"HKCU\Software\Valve\Steam", "SteamPath")).Replace('/', '\\');
            if (steam == "") sb.AppendLine("Steam não encontrada");
            else
            {
                var libs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { steam };
                var vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdf)) foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"(.+?)\"")) libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                foreach (var l in libs)
                {
                    var d = Path.Combine(l, "steamapps"); if (!Directory.Exists(d)) continue;
                    var disco = DiscoDaLetra(l.Substring(0, 1));
                    foreach (var a in Directory.GetFiles(d, "appmanifest_*.acf"))
                    {
                        var m = Regex.Match(File.ReadAllText(a), "\"name\"\\s+\"(.+?)\"");
                        if (m.Success) { nomes.Add(m.Groups[1].Value); sb.AppendLine("  " + m.Groups[1].Value + "   [" + l.Substring(0, 2) + (disco == null ? "" : " " + Midia(disco)) + "]"); }
                    }
                }
            }
            sb.AppendLine("--- Epic ---");
            var ep = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests");
            if (Directory.Exists(ep))
                foreach (var a in Directory.GetFiles(ep, "*.item"))
                {
                    var m = Regex.Match(File.ReadAllText(a), "\"DisplayName\"\\s*:\\s*\"(.+?)\"");
                    if (m.Success) { nomes.Add(m.Groups[1].Value); sb.AppendLine("  " + m.Groups[1].Value); }
                }
            else sb.AppendLine("Epic não encontrada");
            sb.AppendLine("--- Riot ---");
            foreach (var v in DriveInfo.GetDrives().Where(x => x.DriveType == DriveType.Fixed && x.IsReady))
            {
                var d = Path.Combine(v.Name, "Riot Games");
                if (Directory.Exists(d)) foreach (var s in Directory.GetDirectories(d).Select(Path.GetFileName)) { nomes.Add(s); sb.AppendLine("  " + s + "   [" + v.Name.Substring(0, 2) + "]"); }
            }
            Dados["jogos"] = nomes.Distinct().ToList();
            Dados["aceleracao_mouse"] = A("Mouse|MouseSpeed") != "0" && A("Mouse|MouseSpeed") != "ausente";
        }

        void Processos(StringBuilder sb)
        {
            var os = Wmi(CIM, "Win32_OperatingSystem", "TotalVisibleMemorySize,FreePhysicalMemory").First();
            int qtd = Process.GetProcesses().Length; double uso = Math.Round((os.N("TotalVisibleMemorySize") - os.N("FreePhysicalMemory")) / 1048576.0, 1);
            sb.AppendLine("Processos abertos: " + qtd); sb.AppendLine("RAM em uso: " + uso + " GB");
            Dados["processos"] = qtd; Dados["ram_em_uso_gb"] = uso;
            var p = ProcessosPerf();
            Dados["processos_pesados"] = p.Where(x => x.N("CPU") >= 10 && !Regex.IsMatch(x.T("Name"), "^(System|WmiPrvSE|Diagnostico|svchost|MsMpEng|dwm|Registry|Memory Compression|TiWorker|TrustedInstaller|explorer|csrss)", RegexOptions.IgnoreCase)).OrderByDescending(x => x.N("CPU")).Take(4).Select(x => x.T("Name") + " (" + x.T("CPU") + "% de um núcleo)").ToList();
            sb.AppendLine("--- 20 que mais usam CPU (% de um núcleo) ---");
            Tabela(sb, p.OrderByDescending(x => x.N("CPU")).Take(20), "Name", "CPU", "RAM_MB");
            sb.AppendLine("--- 20 que mais usam RAM ---");
            Tabela(sb, p.OrderByDescending(x => x.N("RAM_MB")).Take(20), "Name", "RAM_MB", "CPU");
        }

        static List<Linha> ProcessosPerf()
        {
            var p = Wmi(CIM, "Win32_PerfFormattedData_PerfProc_Process", "Name,PercentProcessorTime,WorkingSetPrivate").Where(x => x.T("Name") != "_Total" && x.T("Name") != "Idle").ToList();
            foreach (var x in p) { x["CPU"] = x.N("PercentProcessorTime"); x["RAM_MB"] = Math.Round(x.N("WorkingSetPrivate") / 1048576.0); }
            return p;
        }

        void Rede(StringBuilder sb)
        {
            var a = Wmi(@"root\StandardCimv2", "MSFT_NetAdapter", "Name,InterfaceDescription,MediaConnectState,TransmitLinkSpeed,NdisPhysicalMedium,Virtual,HardwareInterface").Where(x => x.T("HardwareInterface") == "Sim").ToList();
            foreach (var x in a)
            {
                x["Tipo"] = x.T("NdisPhysicalMedium") == "9" ? "Wi-Fi" : x.T("NdisPhysicalMedium") == "14" ? "Cabo" : x.T("NdisPhysicalMedium") == "10" ? "Bluetooth" : "Outro";
                x["Ligada"] = x.T("MediaConnectState") == "1"; x["Mbps"] = x.T("Ligada") == "Sim" ? Math.Round(x.N("TransmitLinkSpeed") / 1e6) : 0;
            }
            Tabela(sb, a, "Name", "InterfaceDescription", "Tipo", "Ligada", "Mbps");
            var ativas = a.Where(x => x.T("Ligada") == "Sim" && x.T("Tipo") != "Bluetooth").ToList();
            Dados["rede"] = ativas.Select(x => x.T("Tipo") + " " + x.T("Mbps") + " Mbps (" + x.T("InterfaceDescription") + ")").ToList();
            Ficha.Add(new KeyValuePair<string, string>("Rede", ativas.Count == 0 ? "?" : string.Join(" ; ", ativas.Select(x => x.T("Tipo") + ", " + x.T("Mbps") + " Mbps"))));
            var av = WmiOuVazio(@"root\StandardCimv2", "MSFT_NetAdapterAdvancedPropertySettingData", "Name,DisplayName,DisplayValue,RegistryKeyword");
            foreach (var x in ativas)
            {
                sb.AppendLine("--- Opções avançadas: " + x.T("Name") + " ---");
                Tabela(sb, av.Where(y => y.T("Name") == x.T("Name") && y.T("RegistryKeyword") != "NetworkAddress"), "DisplayName", "DisplayValue", "RegistryKeyword");
            }
            var wl = Comando("netsh.exe", "wlan show interfaces");
            foreach (var l in wl.Split('\n').Where(l => Regex.IsMatch(l, @"^\s*(Tipo de r|Radio type|Banda|Band|Canal|Channel|Sinal|Signal|Taxa|Receive rate|Transmit rate|Estado|State)", RegexOptions.IgnoreCase))) sb.AppendLine(l.TrimEnd());
        }

        void RedeTeste(StringBuilder sb)
        {
            sb.AppendLine(Comando("netsh.exe", "int tcp show global"));
            sb.AppendLine(Comando("netsh.exe", "int tcp show supplemental"));
            Chave(sb, @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\QoS");
            using (var k = Abrir(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\QoS"))
                if (k != null) foreach (var s in k.GetSubKeyNames()) sb.AppendLine("Política de QoS: " + s);
            using (var k = Abrir(@"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces"))
                if (k != null) foreach (var s in k.GetSubKeyNames()) using (var x = k.OpenSubKey(s))
                        if (x != null && (x.GetValue("TcpAckFrequency") != null || x.GetValue("TCPNoDelay") != null))
                            sb.AppendLine("Nagle mexido em uma interface: TcpAckFrequency=" + Texto(x.GetValue("TcpAckFrequency")) + " TCPNoDelay=" + Texto(x.GetValue("TCPNoDelay")));
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback))
            {
                var ip = n.GetIPProperties();
                var dns = ip.DnsAddresses.Where(d => d.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Select(d => d.ToString()).ToList();
                if (dns.Count > 0) sb.AppendLine("DNS em " + n.Name + ": " + string.Join(", ", dns));
                var g = ip.GatewayAddresses.FirstOrDefault(x => x.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && x.Address.ToString() != "0.0.0.0");
                if (g != null && gateway == null) gateway = g.Address.ToString();
            }
            sb.AppendLine("--- Ping (30 pacotes) ---");
            var alvos = new List<KeyValuePair<string, string>>();
            if (gateway != null) alvos.Add(new KeyValuePair<string, string>("Roteador", gateway));
            alvos.Add(new KeyValuePair<string, string>("8.8.8.8", "8.8.8.8")); alvos.Add(new KeyValuePair<string, string>("1.1.1.1", "1.1.1.1"));
            var res = alvos.Select(a => Task.Run(() => TestePing(a.Key, a.Value))).ToArray(); Task.WaitAll(res);
            foreach (var r in res) sb.AppendLine(r.Result);
            Dados["ping"] = res.Select(r => r.Result).ToList();
        }

        static string TestePing(string nome, string alvo)
        {
            var t = new List<long>();
            using (var p = new Ping())
                for (int i = 0; i < 30; i++) { try { var r = p.Send(alvo, 1000); if (r.Status == IPStatus.Success) t.Add(r.RoundtripTime); } catch { } Thread.Sleep(150); }
            if (t.Count == 0) return nome + ": sem resposta";
            return nome + ": recebidos " + t.Count + "/30 | média " + t.Average().ToString("0.0") + " ms | mín " + t.Min() + " ms | máx " + t.Max() + " ms | variação " + (t.Count < 2 ? 0 : t.Zip(t.Skip(1), (a, b) => Math.Abs(a - b)).Average()).ToString("0.0") + " ms";
        }

        static int Eventos(string filtro)
        {
            int n = 0;
            var q = new EventLogQuery("System", PathType.LogName, "*[System[" + filtro + " and TimeCreated[timediff(@SystemTime) <= 1209600000]]]");
            using (var r = new EventLogReader(q)) for (var e = r.ReadEvent(); e != null && n < 5000; e = r.ReadEvent()) { n++; e.Dispose(); }
            return n;
        }

        void Travamentos(StringBuilder sb)
        {
            var d = new Dictionary<string, object>();
            foreach (var x in new[] {
                "Desligamentos inesperados|Provider[@Name='Microsoft-Windows-Kernel-Power'] and (EventID=41)",
                "Telas azuis|Provider[@Name='Microsoft-Windows-WER-SystemErrorReporting'] and (EventID=1001)",
                "Erros de hardware (WHEA)|Provider[@Name='Microsoft-Windows-WHEA-Logger'] and (Level=1 or Level=2 or Level=3)",
                "Driver de vídeo reiniciado|(EventID=4101) and (Level=2 or Level=3)",
                "Erros do driver NVIDIA|Provider[@Name='nvlddmkm'] and (Level=1 or Level=2 or Level=3)",
                "Erros do driver AMD|Provider[@Name='amdkmdag' or @Name='amdwddmg'] and (Level=1 or Level=2 or Level=3)" })
            {
                var p = x.Split('|'); string r;
                try { var n = Eventos(p[1]); r = n.ToString(); d[p[0]] = n; } catch { r = "não deu para ler"; }
                sb.AppendLine(p[0] + ": " + r);
            }
            Dados["travamentos_14_dias"] = d;
        }

        // ------------------------------------------------------------ teste com o jogo aberto

        public void TesteJogo(int segundos, Action<int> restante, CancellationToken parar)
        {
            var am = new List<Linha>();
            var vramTotal = Placas().Where(p => p.Tipo == "Dedicada").Select(p => p.VramGB).DefaultIfEmpty(0).Max();
            var smi = Smi(); var fim = DateTime.Now.AddSeconds(segundos);
            while (DateTime.Now < fim && !parar.IsCancellationRequested)
            {
                restante((int)Math.Ceiling((fim - DateTime.Now).TotalSeconds));
                var l = new Linha(); l["Hora"] = DateTime.Now.ToString("HH:mm:ss");
                try
                {
                    var c = Wmi(CIM, "Win32_PerfFormattedData_PerfOS_Processor", "Name,PercentProcessorTime");
                    l["CPU"] = c.Where(x => x.T("Name") == "_Total").Select(x => x.N("PercentProcessorTime")).FirstOrDefault();
                    l["Nucleo"] = c.Where(x => x.T("Name") != "_Total").Select(x => x.N("PercentProcessorTime")).DefaultIfEmpty(0).Max();
                }
                catch { }
                try
                {
                    var g = Wmi(CIM, "Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine", "Name,UtilizationPercentage").Where(x => x.T("Name").EndsWith("engtype_3D"));
                    var s = g.GroupBy(x => Regex.Replace(x.T("Name").Split(new[] { "_phys_" }, StringSplitOptions.None)[0], @"^pid_\d+_", "")).Select(x => x.Sum(y => y.N("UtilizationPercentage"))).ToList();
                    if (s.Count > 0) l["GPU"] = Math.Min(100, s.Max());
                }
                catch { }
                try { var v = Wmi(CIM, "Win32_PerfFormattedData_GPUPerformanceCounters_GPUAdapterMemory", "DedicatedUsage"); if (v.Count > 0) l["VRAM_GB"] = Math.Round(v.Max(x => x.N("DedicatedUsage")) / 1073741824.0, 2); } catch { }
                try { l["RAMLivreGB"] = Math.Round(Wmi(CIM, "Win32_PerfFormattedData_PerfOS_Memory", "AvailableMBytes").First().N("AvailableMBytes") / 1024, 2); } catch { }
                try { l["Disco"] = Math.Max(0, 100 - Wmi(CIM, "Win32_PerfFormattedData_PerfDisk_PhysicalDisk", "PercentIdleTime", "Name='_Total'").First().N("PercentIdleTime")); } catch { }
                if (smi != null)
                    try { var q = Comando(smi, "--query-gpu=temperature.gpu,clocks.gr --format=csv,noheader,nounits", 5).Split('\n')[0].Split(','); l["GPU_C"] = double.Parse(q[0].Trim(), CultureInfo.InvariantCulture); l["GPU_MHz"] = double.Parse(q[1].Trim(), CultureInfo.InvariantCulture); } catch { }
                am.Add(l);
                parar.WaitHandle.WaitOne(2000);
            }
            if (am.Count < 5) return;
            Cabecalho("Teste com o jogo aberto");
            Func<string, double[]> col = k => am.Where(x => x.Tem(k)).Select(x => x.N(k)).ToArray();
            Func<double[], string, string> r2 = (v, u) => v.Length == 0 ? "não disponível" : "média " + Math.Round(v.Average(), 1) + u + " | máx " + Math.Round(v.Max(), 1) + u;
            var cpu = col("CPU"); var nuc = col("Nucleo"); var gpu = col("GPU"); var vram = col("VRAM_GB"); var ram = col("RAMLivreGB"); var disco = col("Disco"); var temp = col("GPU_C"); var mhz = col("GPU_MHz");
            var sb = Relatorio;
            sb.AppendLine("Amostras: " + am.Count);
            sb.AppendLine("Processador total:   " + r2(cpu, "%")); sb.AppendLine("Núcleo mais usado:   " + r2(nuc, "%"));
            sb.AppendLine("Placa de vídeo (3D): " + r2(gpu, "%"));
            sb.AppendLine("Memória de vídeo:    " + (vram.Length == 0 ? "não disponível" : "máx " + vram.Max() + " GB de " + vramTotal + " GB"));
            sb.AppendLine("RAM livre:           " + (ram.Length == 0 ? "não disponível" : "mínimo " + ram.Min() + " GB"));
            sb.AppendLine("Disco ocupado:       " + r2(disco, "%"));
            if (temp.Length > 0) sb.AppendLine("GPU: temperatura " + r2(temp, " °C") + " | clock " + r2(mhz, " MHz"));
            var leitura = Veredito(cpu, nuc, gpu, vram, vramTotal, ram, disco);
            sb.AppendLine("--- Leitura rápida (indicativa, sem medir FPS) ---"); foreach (var x in leitura) sb.AppendLine(x);
            try { sb.AppendLine("--- Processos no fim do teste ---"); Tabela(sb, ProcessosPerf().OrderByDescending(x => x.N("CPU")).Take(10), "Name", "CPU", "RAM_MB"); } catch { }
            sb.AppendLine("--- Amostras ---"); Tabela(sb, am, "Hora", "CPU", "Nucleo", "GPU", "VRAM_GB", "RAMLivreGB", "Disco", "GPU_C", "GPU_MHz");
            Func<double[], object> md = v => v.Length == 0 ? null : (object)Math.Round(v.Average(), 1);
            Dados["teste_jogo"] = new Dictionary<string, object> { { "cpu_media", md(cpu) }, { "nucleo_media", md(nuc) }, { "gpu_media", md(gpu) }, { "vram_max_gb", vram.Length == 0 ? null : (object)vram.Max() }, { "ram_livre_min_gb", ram.Length == 0 ? null : (object)ram.Min() }, { "gpu_temp_max", temp.Length == 0 ? null : (object)temp.Max() }, { "leitura", leitura } };
            Ficha.Add(new KeyValuePair<string, string>("Teste com o jogo", leitura[0]));
        }

        public static List<string> Veredito(double[] cpu, double[] nuc, double[] gpu, double[] vram, double vramTotal, double[] ram, double[] disco)
        {
            var r = new List<string>();
            double g = gpu.Length == 0 ? -1 : gpu.Average(), n = nuc.Length == 0 ? 0 : nuc.Average(), c = cpu.Length == 0 ? 0 : cpu.Average();
            if (g < 0) r.Add("Uso da placa de vídeo não disponível neste Windows.");
            else if (g >= 90) r.Add("Placa de vídeo no limite: ela segura o FPS.");
            else if (n >= 85 || c >= 85) r.Add("Processador perto do limite e placa de vídeo com folga: provável limite no processador.");
            else r.Add("Placa de vídeo com folga: pode ser limite do processador, limite de FPS ou V-Sync. Só o FPS confirma.");
            if (ram.Length > 0 && ram.Min() < 1) r.Add("RAM quase cheia durante o jogo (menos de 1 GB livre).");
            if (vram.Length > 0 && vramTotal > 0 && vram.Max() >= vramTotal * 0.95) r.Add("Memória de vídeo cheia: textura alta demais para a placa.");
            if (disco.Length > 0 && disco.Count(x => x >= 95) >= disco.Length * 0.2) r.Add("Disco ocupado em 95% ou mais em boa parte do teste.");
            return r;
        }

        // ------------------------------------------------------------ privacidade

        public string Limpar(string txt, params string[] extras)
        {
            var nomes = new List<string> { Environment.UserName, Environment.MachineName };
            try { nomes.Add(Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))); } catch { }
            nomes.AddRange(extras.Where(x => x != null));
            foreach (Match m in Regex.Matches(txt, @"(?<=[A-Za-z]:\\Users\\)[^\\\r\n""<>|:*?]+")) nomes.Add(m.Value.Trim());
            var comuns = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Public", "Default", "All Users", "Default User" };
            foreach (var n in nomes.Where(n => !string.IsNullOrEmpty(n) && !comuns.Contains(n)).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(n => n.Length))
            {
                txt = Regex.Replace(txt, @"(?<=[A-Za-z]:\\+Users\\+)" + Regex.Escape(n), "<oculto>", RegexOptions.IgnoreCase);
                if (n.Length >= 4) txt = Regex.Replace(txt, @"(?<!\w)" + Regex.Escape(n) + @"(?!\w)", "<oculto>", RegexOptions.IgnoreCase);
            }
            if (gateway != null) txt = txt.Replace(gateway, "<roteador>");
            txt = Regex.Replace(txt, @"S-1-(5-21|12-1)-[\d-]+", "<conta>");
            txt = Regex.Replace(txt, @"\b[\w.+-]+@[\w-]+\.[\w.-]+\b", "<email>");
            txt = Regex.Replace(txt, @"\b(?:[0-9A-F]{2}[-:]){5}[0-9A-F]{2}\b", "<mac>", RegexOptions.IgnoreCase);
            return txt;
        }

        // ------------------------------------------------------------ Windows

        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetSystemCpuSetInformation(IntPtr info, uint len, out uint ret, IntPtr proc, uint flags);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetPhysicallyInstalledSystemMemory(out long kb);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetFirmwareType(out uint tipo);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string dev, uint i, ref DISPLAY_DEVICE d, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string dev, int modo, ref DEVMODE d);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public uint dmFields;
            public int dmPositionX, dmPositionY;
            public uint dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public ushort dmLogPixels;
            public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public uint dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }
    }
}
