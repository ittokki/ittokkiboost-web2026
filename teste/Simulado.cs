using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
namespace Ittokkiboost {
  static class Programa { public const string Versao = "teste"; }
  static class S {
    static Linha L(params object[] p) { var l = new Linha(); for (int i = 0; i < p.Length; i += 2) l[(string)p[i]] = p[i + 1]; return l; }
    static Linha P(int gb, string loc, int v, int c, int t = 26) { return L("Capacity", (ulong)gb << 30, "DeviceLocator", loc, "BankLabel", "", "Speed", (uint)v, "ConfiguredClockSpeed", (uint)c, "SMBIOSMemoryType", (uint)t, "Manufacturer", "X", "PartNumber", "Y"); }
    static int falhas = 0;
    static void Caso(string nome, List<Linha> mem, double usa, int slots, string ram, string canal, string acha, string naoAcha) {
      Leitura.Simulador = (ns, c, onde) => {
        switch (c) {
          case "Win32_PhysicalMemory": return mem.Select(m => { var l = new Linha(); foreach (var x in m) l[x.Key] = x.Value; return l; }).ToList();
          case "Win32_PhysicalMemoryArray": return new List<Linha> { L("MemoryDevices", (uint)slots, "MaxCapacity", (uint)(64 << 20)) };
          case "Win32_ComputerSystem": return new List<Linha> { L("TotalPhysicalMemory", (ulong)(usa * 1073741824), "Manufacturer", "Acer", "Model", "Nitro V 15") };
          case "Win32_Processor": return new List<Linha> { L("Name", "AMD Ryzen 7 7735HS", "NumberOfCores", 8u, "NumberOfLogicalProcessors", 16u, "Manufacturer", "AuthenticAMD") };
          case "Win32_OperatingSystem": return new List<Linha> { L("Caption", "Microsoft Windows 11 Home", "TotalVisibleMemorySize", (ulong)(usa * 1048576), "FreePhysicalMemory", (ulong)(usa * 600000)) };
          case "Win32_BIOS": case "Win32_BaseBoard": return new List<Linha> { L("SMBIOSBIOSVersion", "V1", "Manufacturer", "A", "Product", "B") };
          case "Win32_Service": return new List<Linha> { L("Name", "DiagTrack", "StartMode", "Disabled", "State", "Stopped", "DisplayName", "Coleta"), L("Name", "Dhcp", "StartMode", "Auto", "State", "Running", "DisplayName", "DHCP"), L("Name", "SysMain", "StartMode", "Auto", "State", "Running", "DisplayName", "SysMain") };
          case "MSFT_ScheduledTask": return new List<Linha> { L("TaskPath", @"\Microsoft\Windows\Defrag\", "TaskName", "ScheduledDefrag", "State", 3), L("TaskPath", @"\", "TaskName", "Coisa", "State", 1) };
          case "Win32_PerfFormattedData_PerfOS_Processor": return new List<Linha> { L("Name", "_Total", "PercentProcessorTime", 3, "PercentDPCTime", 0, "PercentInterruptTime", 0, "InterruptsPersec", 900), L("Name", "0", "PercentProcessorTime", 4) };
          case "Win32_PerfFormattedData_PerfOS_Memory": return new List<Linha> { L("AvailableMBytes", 9000, "CommittedBytes", 5e9, "CommitLimit", 2e10) };
        }
        return new List<Linha>();
      };
      var r = new Leitura(null); r.Rodar(); r.Analisar();
      var tx = string.Join("\n", r.Ficha.Select(x => x.Key + ": " + x.Value)); var ac = string.Join("\n", r.Achados.Select(x => x.Nivel + " | " + x.Titulo + " | " + x.Texto));
      Func<string, string> f = k => r.Ficha.Where(x => x.Key == k).Select(x => x.Value).FirstOrDefault() ?? "";
      bool ok = f("Memória instalada").StartsWith(ram) && f("Canais de memória").StartsWith(canal) && (acha == "" || ac.Contains(acha)) && (naoAcha == "" || !ac.Contains(naoAcha));
      if (!ok) falhas++;
      Console.WriteLine((ok ? "PASSOU " : "FALHOU ") + nome + "\n   " + f("Memória instalada") + "\n   usa " + f("RAM para o Windows") + "\n   " + f("Canais de memória") + "\n   " + string.Join("\n   ", r.Achados.Where(x => x.Titulo.ToLower().Contains("mem")).Select(x => x.Nivel + " | " + x.Titulo + " | " + x.Texto)));
      File.WriteAllText("/tmp/rel-" + nome.Split(' ')[0] + ".txt", r.Relatorio.ToString().Insert(0, r.TextoAchados()));
      Console.WriteLine("   erros de etapa: " + r.Erros);
    }
    static int Main() {
      Console.OutputEncoding = new UTF8Encoding(false);
      Caso("A 1x16, notebook 7735HS", new List<Linha> { P(16, "DIMM 0", 3200, 3200) }, 15.2, 2, "16 GB", "Single", "single channel", "Pouca memória");
      Caso("B 1x16, Windows usando 8", new List<Linha> { P(16, "DIMM_A2", 3200, 3200) }, 7.9, 4, "16 GB", "Single", "não usa toda", "Pouca memória");
      Caso("I 1x16, 2 GB para o vídeo", new List<Linha> { P(16, "DIMM 0", 3200, 3200) }, 13.9, 2, "16 GB", "Single", "Atenção | O Windows não usa", "Pouca memória");
      Caso("C 2x8 A2+B2", new List<Linha> { P(8, "DIMM_A2", 3200, 3200), P(8, "DIMM_B2", 3200, 3200) }, 15.9, 4, "16 GB", "Dual", "dual channel", "não usa toda");
      Caso("D 2x8 A1+A2 mesmo canal", new List<Linha> { P(8, "ChannelA-DIMM0", 3200, 2133), P(8, "ChannelA-DIMM1", 3200, 2133) }, 15.9, 4, "16 GB", "Single", "abaixo da velocidade", "");
      Caso("E 16+8", new List<Linha> { P(16, "ChannelA-DIMM0", 3200, 1600), P(8, "ChannelB-DIMM0", 3200, 1600) }, 23.9, 2, "24 GB", "Misto", "diferentes", "abaixo da velocidade");
      Caso("F sem lista de pentes", new List<Linha>(), 15.2, 2, "16 GB", "não deu", "", "single channel");
      Caso("G 1x8 de verdade", new List<Linha> { P(8, "DIMM 0", 2666, 2666) }, 7.8, 2, "8 GB", "Single", "Pouca memória", "não usa toda");
      Caso("H DDR5 4 canais de 32", new List<Linha> { P(16, "Controller0-ChannelA-DIMM0", 5600, 5600, 34), P(16, "Controller1-ChannelA-DIMM0", 5600, 5600, 34) }, 31.7, 2, "32 GB", "Dual", "", "não usa toda");
      Console.WriteLine("falhas: " + falhas); return falhas;
    }
  }
}
