using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Ittokkiboost
{
    class Achado { public string Nivel, Titulo, Texto; }

    partial class Leitura
    {
        public readonly List<Achado> Achados = new List<Achado>();
        int mexidos; readonly List<string> listaMexidos = new List<string>();
        readonly Dictionary<string, string> atual = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        static void Bloco(StringBuilder sb, string titulo, Action a)
        {
            if (titulo != null) { sb.AppendLine(); sb.AppendLine("--- " + titulo + " ---"); }
            try { a(); } catch (Exception e) { sb.AppendLine("(não deu para ler: " + e.Message.Trim() + ")"); }
        }

        // ------------------------------------------------------------ registro: valor atual x padrão do Windows
        // grupo | caminho | valor | padrão ("ausente" = a chave não existe no Windows limpo; "varia" = depende do PC)
        const string AJUSTES = @"
Prioridade e multimídia|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile|SystemResponsiveness|20
Prioridade e multimídia|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile|NetworkThrottlingIndex|10
Prioridade e multimídia|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile|NoLazyMode|ausente
Prioridade e multimídia|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile|LazyModeTimeout|ausente
Prioridade e multimídia|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile|AlwaysOn|ausente
Tarefa Games|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games|GPU Priority|8
Tarefa Games|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games|Priority|2
Tarefa Games|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games|Scheduling Category|Medium
Tarefa Games|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games|SFIO Priority|Normal
Tarefa Games|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games|Clock Rate|10000
Tarefa Games|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games|Affinity|0
Tarefa Audio|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Audio|GPU Priority|8
Tarefa Audio|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Audio|Priority|6
Tarefa Audio|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Audio|Scheduling Category|Medium
Tarefa Audio|HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Audio|Clock Rate|10000
Processador|HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl|Win32PrioritySeparation|2;38
Processador|HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl|IRQ8Priority|ausente
Processador|HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling|PowerThrottlingOff|ausente;0
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management|LargeSystemCache|0
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management|DisablePagingExecutive|0
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management|ClearPageFileAtShutdown|0
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management|SecondLevelDataCache|0;ausente
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management|IoPageLockLimit|ausente
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management|FeatureSettingsOverride|ausente
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management|FeatureSettingsOverrideMask|ausente
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management|PagingFiles|varia
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters|EnablePrefetcher|3
Memória|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters|EnableSuperfetch|3;ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters|GlobalMaxTcpWindowSize|ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters|TcpWindowSize|ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters|MaxUserPort|ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters|TcpTimedWaitDelay|ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters|DefaultTTL|ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters|Tcp1323Opts|ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters|SackOpts|ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters|DisableTaskOffload|ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\QoS|Do not use NLA|ausente
Rede|HKLM\SOFTWARE\Policies\Microsoft\Windows\Psched|NonBestEffortLimit|ausente
Rede|HKLM\SYSTEM\CurrentControlSet\Services\Ndu|Start|2
Mouse e teclado|HKLM\SYSTEM\CurrentControlSet\Services\mouclass\Parameters|MouseDataQueueSize|100;ausente
Mouse e teclado|HKLM\SYSTEM\CurrentControlSet\Services\kbdclass\Parameters|KeyboardDataQueueSize|100;ausente
Mouse e teclado|HKCU\Control Panel\Mouse|MouseSpeed|1
Mouse e teclado|HKCU\Control Panel\Mouse|MouseThreshold1|6
Mouse e teclado|HKCU\Control Panel\Mouse|MouseThreshold2|10
Mouse e teclado|HKCU\Control Panel\Mouse|MouseSensitivity|10
Mouse e teclado|HKCU\Control Panel\Mouse|MouseHoverTime|400
Mouse e teclado|HKCU\Control Panel\Keyboard|KeyboardDelay|1
Mouse e teclado|HKCU\Control Panel\Keyboard|KeyboardSpeed|31
Mouse e teclado|HKCU\Control Panel\Accessibility\StickyKeys|Flags|510
Mouse e teclado|HKCU\Control Panel\Accessibility\ToggleKeys|Flags|62
Mouse e teclado|HKCU\Control Panel\Accessibility\Keyboard Response|Flags|126
Visual e resposta|HKCU\Control Panel\Desktop|MenuShowDelay|400
Visual e resposta|HKCU\Control Panel\Desktop|AutoEndTasks|ausente;0
Visual e resposta|HKCU\Control Panel\Desktop|HungAppTimeout|ausente;5000
Visual e resposta|HKCU\Control Panel\Desktop|WaitToKillAppTimeout|ausente;20000
Visual e resposta|HKCU\Control Panel\Desktop|LowLevelHooksTimeout|ausente
Visual e resposta|HKCU\Control Panel\Desktop|ForegroundLockTimeout|varia
Visual e resposta|HKCU\Control Panel\Desktop|DragFullWindows|1
Visual e resposta|HKCU\Control Panel\Desktop|UserPreferencesMask|varia
Visual e resposta|HKCU\Control Panel\Desktop\WindowMetrics|MinAnimate|1
Visual e resposta|HKLM\SYSTEM\CurrentControlSet\Control|WaitToKillServiceTimeout|5000
Visual e resposta|HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects|VisualFXSetting|varia
Visual e resposta|HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced|TaskbarAnimations|1;ausente
Visual e resposta|HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize|EnableTransparency|1
Jogo e gravação|HKCU\System\GameConfigStore|GameDVR_Enabled|varia
Jogo e gravação|HKCU\System\GameConfigStore|GameDVR_FSEBehavior|varia
Jogo e gravação|HKCU\System\GameConfigStore|GameDVR_FSEBehaviorMode|varia
Jogo e gravação|HKCU\System\GameConfigStore|GameDVR_HonorUserFSEBehaviorMode|varia
Jogo e gravação|HKCU\System\GameConfigStore|GameDVR_DXGIHonorFSEWindowsCompatible|varia
Jogo e gravação|HKCU\Software\Microsoft\GameBar|AutoGameModeEnabled|1;ausente
Jogo e gravação|HKCU\Software\Microsoft\GameBar|AllowAutoGameMode|1;ausente
Jogo e gravação|HKCU\Software\Microsoft\GameBar|UseNexusForGameBarEnabled|varia
Jogo e gravação|HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR|AppCaptureEnabled|varia
Jogo e gravação|HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR|HistoricalCaptureEnabled|0;ausente
Jogo e gravação|HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR|AllowGameDVR|ausente
Vídeo|HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers|HwSchMode|varia
Vídeo|HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers|TdrLevel|ausente
Vídeo|HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers|TdrDelay|ausente
Vídeo|HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers|TdrDdiDelay|ausente
Vídeo|HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\Scheduler|EnablePreemption|ausente
Vídeo|HKLM\SOFTWARE\Microsoft\Windows\Dwm|OverlayTestMode|ausente
Vídeo|HKLM\SOFTWARE\Microsoft\DirectX|GetCapsOptimize|ausente
Energia|HKLM\SYSTEM\CurrentControlSet\Control\Power|HibernateEnabled|varia
Energia|HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Power|HiberbootEnabled|1
Energia|HKLM\SYSTEM\CurrentControlSet\Control\Power|EnergyEstimationEnabled|1
Energia|HKLM\SYSTEM\CurrentControlSet\Control\Power|EventProcessorEnabled|1
Energia|HKLM\SYSTEM\CurrentControlSet\Control\Power|PlatformAoAcOverride|ausente
Energia|HKLM\SYSTEM\CurrentControlSet\Control\Power|CsEnabled|varia
Disco|HKLM\SYSTEM\CurrentControlSet\Control\FileSystem|NtfsDisable8dot3NameCreation|2
Disco|HKLM\SYSTEM\CurrentControlSet\Control\FileSystem|NtfsMemoryUsage|0
Disco|HKLM\SYSTEM\CurrentControlSet\Control\FileSystem|NtfsDisableLastAccessUpdate|varia
Disco|HKLM\SYSTEM\CurrentControlSet\Control\FileSystem|RefsDisableLastAccessUpdate|varia
Disco|HKLM\SYSTEM\CurrentControlSet\Control\FileSystem|LongPathsEnabled|varia
Disco|HKLM\SYSTEM\CurrentControlSet\Control\FileSystem|DisableDeleteNotification|0;ausente
Tela azul|HKLM\SYSTEM\CurrentControlSet\Control\CrashControl|AutoReboot|1
Tela azul|HKLM\SYSTEM\CurrentControlSet\Control\CrashControl|CrashDumpEnabled|varia
Tela azul|HKLM\SYSTEM\CurrentControlSet\Control\CrashControl|DisplayDisabled|ausente;0
Segundo plano|HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications|GlobalUserDisabled|0;ausente
Segundo plano|HKCU\Software\Microsoft\Windows\CurrentVersion\Search|BackgroundAppGlobalToggle|varia
Segundo plano|HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy|LetAppsRunInBackground|ausente
Segundo plano|HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy|LetAppsAccessCallHistory|ausente
Segundo plano|HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy|LetAppsAccessContacts|ausente
Segundo plano|HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy|LetAppsAccessEmail|ausente
Segundo plano|HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy|LetAppsAccessMicrophone|ausente
Segundo plano|HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy|LetAppsSyncWithDevices|ausente
Segundo plano|HKLM\SOFTWARE\Policies\Microsoft\Edge|StartupBoostEnabled|ausente
Segundo plano|HKLM\SOFTWARE\Policies\Microsoft\Edge|BackgroundModeEnabled|ausente
Propaganda e coleta|HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection|AllowTelemetry|ausente
Propaganda e coleta|HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection|DoNotShowFeedbackNotifications|ausente
Propaganda e coleta|HKLM\SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo|DisabledByGroupPolicy|ausente
Propaganda e coleta|HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo|Enabled|varia
Propaganda e coleta|HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager|SilentInstalledAppsEnabled|varia
Propaganda e coleta|HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager|SystemPaneSuggestionsEnabled|varia
Propaganda e coleta|HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager|SoftLandingEnabled|varia
Propaganda e coleta|HKCU\Software\Microsoft\Windows\CurrentVersion\PushNotifications|ToastEnabled|1;ausente
Propaganda e coleta|HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced|ShowSyncProviderNotifications|1;ausente
Pesquisa e assistente|HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search|AllowCortana|ausente
Pesquisa e assistente|HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search|DisableWebSearch|ausente
Pesquisa e assistente|HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search|ConnectedSearchUseWeb|ausente
Pesquisa e assistente|HKCU\Software\Policies\Microsoft\Windows\Explorer|DisableSearchBoxSuggestions|ausente
Pesquisa e assistente|HKCU\Software\Policies\Microsoft\Windows\Explorer|DisableNotificationCenter|ausente
Pesquisa e assistente|HKLM\SOFTWARE\Policies\Microsoft\Dsh|AllowNewsAndInterests|ausente
Pesquisa e assistente|HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot|TurnOffWindowsCopilot|ausente
Atualização|HKLM\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization|DODownloadMode|ausente
Atualização|HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU|NoAutoUpdate|ausente
Atualização|HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU|AUOptions|ausente
Atualização|HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate|DeferFeatureUpdates|ausente
Atualização|HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate|TargetReleaseVersion|ausente
Proteção|HKLM\SOFTWARE\Policies\Microsoft\Windows Defender|DisableAntiSpyware|ausente
Proteção|HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection|DisableRealtimeMonitoring|ausente
Proteção|HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard|EnableVirtualizationBasedSecurity|varia
Proteção|HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity|Enabled|varia
Proteção|HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System|EnableLUA|1";

        void Ajustes(StringBuilder sb)
        {
            var r = new List<Linha>();
            foreach (var s in AJUSTES.Split('\n').Select(x => x.Trim()).Where(x => x != ""))
            {
                var p = s.Split('|'); var v = Valor(p[1], p[2]);
                var t = v == null ? "ausente" : v is int ? ((uint)(int)v).ToString() : Texto(v);
                atual[p[1] + "|" + p[2]] = t;
                var pad = p[3].Split(';');
                var sit = p[3] == "varia" ? "" : t == "ausente" || pad.Contains(t, StringComparer.OrdinalIgnoreCase) ? "padrão" : "MEXIDO";
                if (sit == "MEXIDO") { mexidos++; listaMexidos.Add(p[2] + " = " + Cortar(t, 40)); }
                var l = new Linha(); l["Grupo"] = p[0]; l["Ajuste"] = p[2]; l["Atual"] = t; l["Padrão"] = p[3].Replace(";", " ou "); l["Situação"] = sit; r.Add(l);
            }
            sb.AppendLine("Ajustes conferidos: " + r.Count + " | fora do padrão do Windows: " + mexidos);
            sb.AppendLine("Fora do padrão não é sempre ruim: pode ser escolha sua ou de uma otimização anterior.");
            foreach (var g in r.GroupBy(x => x.T("Grupo"))) { sb.AppendLine(); sb.AppendLine("[" + g.Key + "]"); Tabela(sb, g, "Ajuste", "Atual", "Padrão", "Situação"); }
            Dados["ajustes_mexidos"] = listaMexidos;
            Dados["ajustes"] = r.GroupBy(x => x.T("Grupo") + "/" + x.T("Ajuste")).ToDictionary(g => g.Key, g => (object)string.Join(" ; ", g.Select(x => x.T("Atual"))));
        }

        string EthernetEconomica()
        {
            if (!Li("rede").Any(x => x.StartsWith("Cabo"))) return "";
            var ativas = WmiOuVazio(@"root\StandardCimv2", "MSFT_NetAdapter", "InterfaceDescription,State,HardwareInterface,InterfaceOperationalStatus").Where(x => x.T("InterfaceOperationalStatus") == "1" && x.T("HardwareInterface") == "Sim").Select(x => x.T("InterfaceDescription")).ToList();
            using (var k = Abrir(@"HKLM\SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}"))
                if (k != null) foreach (var n in k.GetSubKeyNames().Where(x => Regex.IsMatch(x, @"^\d{4}$"))) try { using (var g = k.OpenSubKey(n)) { var d = Texto(g.GetValue("DriverDesc")); if (Texto(g.GetValue("*EEE")) == "1" && d != "" && ativas.Any(x => x.StartsWith(d))) return d; } } catch { }
            return "";
        }

        string A(string fim) { return atual.Where(x => x.Key.EndsWith(fim, StringComparison.OrdinalIgnoreCase)).Select(x => x.Value).FirstOrDefault() ?? "ausente"; }

        // ------------------------------------------------------------ serviços que mais importam
        const string SERVICOS = @"
Coleta e diagnóstico|DiagTrack:A dmwappushservice:M WerSvc:M PcaSvc:A/M DPS:A WdiServiceHost:M WdiSystemHost:M diagsvc:M DcpSvc:M
Desempenho e extras|SysMain:A WSearch:A MapsBroker:A lfsvc:M RetailDemo:M WbioSrvc:M/A TabletInputService:M TextInputManagementService:M/A EntAppSvc:M defragsvc:M
Xbox|XblAuthManager:M XblGameSave:M XboxGipSvc:M XboxNetApiSvc:M GamingServices:A/M
Rede local|lmhosts:M WMPNetworkSvc:M LanmanServer:A LanmanWorkstation:A fdPHost:M FDResPub:M SSDPSRV:M upnphost:M NcaSvc:M Netlogon:M RasMan:M/A SstpSvc:M TapiSrv:M WwanSvc:M NcdAutoSetup:M icssvc:M SharedAccess:M lltdsvc:M QWAVE:M AJRouter:M
Acesso remoto|TermService:M RemoteRegistry:D UmRdpService:M SessionEnv:M WinRM:M Wecsvc:M
Impressão e periféricos|Spooler:A Fax:M PrintNotify:M StiSvc:M/A bthserv:M BthAvctpSvc:M/A ScDeviceEnum:M
Virtualização|hvhost:M vmickvpexchange:M vmicguestinterface:M vmicshutdown:M vmicheartbeat:M vmcompute:M/A HvHost:M
Sensores e celular|SensorService:M SensorDataService:M SensrSvc:M PhoneSvc:M SmsRouter:M
Outros|TrkWks:A W32Time:M/A CscService:M/D EFS:M BDESVC:M AxInstSV:M AppReadiness:M DsSvc:M WpnService:A
Essenciais|Audiosrv:A AudioEndpointBuilder:A Dhcp:A Dnscache:A nsi:A BFE:A mpssvc:A EventLog:A CryptSvc:A Power:A PlugPlay:M Schedule:A Themes:A UserManager:A ProfSvc:A RpcSs:A WinDefend:A/M wuauserv:M/A UsoSvc:A/M BITS:M/A
Vídeo e anti-cheat|NVDisplay.ContainerLocalSystem:? NvContainerLocalSystem:? AMDExternalEventsUtility:? vgc:? EasyAntiCheat:? EasyAntiCheat_EOS:? BEService:? FACEITService:?";

        List<Linha> servicos;
        List<Linha> ListaServicos() { return servicos ?? (servicos = Wmi(CIM, "Win32_Service", "Name,StartMode,State,DisplayName")); }

        void ServicosConferidos(StringBuilder sb)
        {
            var s = ListaServicos().GroupBy(x => x.T("Name").ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First());
            var nomes = new Dictionary<string, string> { { "Auto", "A" }, { "Manual", "M" }, { "Disabled", "D" } };
            var tr = new Dictionary<string, string> { { "A", "Automático" }, { "M", "Manual" }, { "D", "Desativado" }, { "?", "" } };
            var ess = new List<string>(); int des = 0;
            foreach (var g in SERVICOS.Split('\n').Select(x => x.Trim()).Where(x => x != ""))
            {
                var p = g.Split('|'); var r = new List<Linha>();
                foreach (var i in p[1].Split(' '))
                {
                    int c = i.LastIndexOf(':'); var n = i.Substring(0, c); var pad = i.Substring(c + 1).Split('/');
                    Linha x; if (!s.TryGetValue(n.ToLowerInvariant(), out x) || r.Any(y => y.T("Serviço").Equals(n, StringComparison.OrdinalIgnoreCase))) continue;
                    string m; if (!nomes.TryGetValue(x.T("StartMode"), out m)) m = "?";
                    var l = new Linha(); l["Serviço"] = n; l["Início"] = m == "?" ? x.T("StartMode") : tr[m]; l["Agora"] = x.T("State") == "Running" ? "Rodando" : "Parado"; l["Padrão"] = string.Join(" ou ", pad.Select(y => tr[y]));
                    l["Situação"] = pad[0] == "?" ? "" : pad.Contains(m) ? "padrão" : m == "D" ? "DESATIVADO" : "diferente"; l["Nome completo"] = x.T("DisplayName");
                    if (l.T("Situação") == "DESATIVADO") { des++; if (p[0] == "Essenciais") ess.Add(n); }
                    r.Add(l);
                }
                if (r.Count == 0) continue;
                sb.AppendLine(); sb.AppendLine("[" + p[0] + "]"); Tabela(sb, r, "Serviço", "Início", "Agora", "Padrão", "Situação", "Nome completo");
            }
            Dados["servicos_desligados_da_lista"] = des; Dados["servicos_essenciais_desligados"] = ess;
        }

        // ------------------------------------------------------------ tarefas agendadas da lista
        const string TAREFAS = @"Application Experience\Microsoft Compatibility Appraiser;Application Experience\ProgramDataUpdater;Application Experience\AitAgent;Application Experience\MareBackup;Application Experience\StartupAppTask;Application Experience\PcaPatchDbTask;Customer Experience Improvement Program\Consolidator;Customer Experience Improvement Program\UsbCeip;Customer Experience Improvement Program\KernelCeipTask;DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector;Feedback\Siuf\DmClient;Feedback\Siuf\DmClientOnScenarioDownload;PI\Sqm-Tasks;Diagnosis\Scheduled;DiskCleanup\SilentCleanup;DiskFootprint\Diagnostics;MemoryDiagnostic\ProcessMemoryDiagnosticEvents;MemoryDiagnostic\RunFullMemoryDiagnostic;Power Efficiency Diagnostics\AnalyzeSystem;SystemRestore\SR;Maintenance\WinSAT;Defrag\ScheduledDefrag;Maps\MapsUpdateTask;Maps\MapsToastTask;WindowsUpdate\Automatic App Update;WindowsUpdate\Scheduled Start;CloudExperienceHost\CreateObjectTask;HelloFace\FODCleanupTask;Speech\SpeechModelDownloadTask;PushToInstall\LoginCheck;PushToInstall\Registration;Location\Notifications;Location\WindowsActionDialog;MobilePC\HotStart;Windows Error Reporting\QueueReporting;Windows Defender\Windows Defender Scheduled Scan;Windows Defender\Windows Defender Cache Maintenance;UpdateOrchestrator\Schedule Scan";

        void TarefasTodas(StringBuilder sb)
        {
            var t = Wmi(@"root\Microsoft\Windows\TaskScheduler", "MSFT_ScheduledTask", "TaskPath,TaskName,State");
            foreach (var x in t) { var e = x.T("State"); x["Estado"] = e == "1" ? "Desativada" : e == "2" ? "Na fila" : e == "3" ? "Pronta" : e == "4" ? "Rodando" : e; }
            var d = t.GroupBy(x => (x.T("TaskPath") + x.T("TaskName")).ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First());
            var r = new List<Linha>();
            foreach (var n in TAREFAS.Split(';')) { Linha x; var l = new Linha(); l["Tarefa"] = n; l["Estado"] = d.TryGetValue((@"\Microsoft\Windows\" + n).ToLowerInvariant(), out x) ? x.T("Estado") : "não existe neste Windows"; r.Add(l); }
            sb.AppendLine("Tarefas do Windows que podem pesar ou coletar dados:"); Tabela(sb, r, "Tarefa", "Estado");
            Bloco(sb, "De outros programas", () => Tabela(sb, t.Where(x => !x.T("TaskPath").StartsWith(@"\Microsoft\")).OrderBy(x => x.T("TaskName")), "TaskName", "Estado", "TaskPath"));
            Dados["tarefas_de_programas"] = t.Count(x => !x.T("TaskPath").StartsWith(@"\Microsoft\") && x.T("Estado") != "Desativada");
        }

        // ------------------------------------------------------------ latência
        void Latencia(StringBuilder sb)
        {
            Bloco(sb, null, () =>
            {
                uint mn, mx, at; if (NtQueryTimerResolution(out mn, out mx, out at) == 0) sb.AppendLine("Resolução do temporizador: agora " + (at / 10000.0).ToString("0.###") + " ms | melhor possível " + (mx / 10000.0).ToString("0.###") + " ms | padrão " + (mn / 10000.0).ToString("0.###") + " ms");
                long f; if (QueryPerformanceFrequency(out f)) sb.AppendLine("Relógio de precisão: " + (f / 1e6).ToString("0.###") + " MHz" + (f == 10000000 ? " (normal no Windows atual)" : " (pode indicar relógio forçado)"));
            });
            var am = new List<List<Linha>>();
            for (int i = 0; i < 5; i++) { am.Add(Wmi(CIM, "Win32_PerfFormattedData_PerfOS_Processor", "Name,PercentProcessorTime,PercentDPCTime,PercentInterruptTime,InterruptsPersec,DPCRate")); Thread.Sleep(900); }
            var r = am.SelectMany(x => x).GroupBy(x => x.T("Name")).Select(g =>
            {
                var l = new Linha(); l["Núcleo"] = g.Key == "_Total" ? "Total" : g.Key; l["Uso %"] = Math.Round(g.Average(x => x.N("PercentProcessorTime")), 1); l["DPC %"] = Math.Round(g.Average(x => x.N("PercentDPCTime")), 2);
                l["DPC máx %"] = g.Max(x => x.N("PercentDPCTime")); l["Interrupção %"] = Math.Round(g.Average(x => x.N("PercentInterruptTime")), 2); l["Interrupções/s"] = Math.Round(g.Average(x => x.N("InterruptsPersec"))); return l;
            }).OrderBy(x => x.T("Núcleo") == "Total" ? -1 : x.N("Núcleo")).ToList();
            sb.AppendLine(); sb.AppendLine("Tempo gasto com drivers e interrupções, com o PC em repouso (5 medições):"); Tabela(sb, r, "Núcleo", "Uso %", "DPC %", "DPC máx %", "Interrupção %", "Interrupções/s");
            var tot = r.FirstOrDefault(x => x.T("Núcleo") == "Total"); if (tot != null) { Dados["dpc_total"] = tot.N("DPC %"); Dados["interrupcao_total"] = tot.N("Interrupção %"); }
            Bloco(sb, "Sistema", () => { foreach (var x in Wmi(CIM, "Win32_PerfFormattedData_PerfOS_System", "ContextSwitchesPersec,SystemCallsPersec,Processes,Threads,ProcessorQueueLength")) Campos(sb, x, "ContextSwitchesPersec", "SystemCallsPersec", "Processes", "Threads", "ProcessorQueueLength"); });
        }

        void Interrupcoes(StringBuilder sb)
        {
            var r = new List<Linha>();
            foreach (var d in Wmi(CIM, "Win32_PnPEntity", "Name,PNPClass,DeviceID", "DeviceID LIKE 'PCI%'"))
            {
                var b = @"HKLM\SYSTEM\CurrentControlSet\Enum\" + d.T("DeviceID") + @"\Device Parameters\Interrupt Management\";
                var v = Texto(Valor(b + "MessageSignaledInterruptProperties", "MSISupported"));
                d["Dispositivo"] = d.T("Name"); d["Classe"] = d.T("PNPClass"); d["MSI"] = v == "1" ? "Sim" : v == "0" ? "Não" : "Padrão";
                d["Limite"] = Texto(Valor(b + "MessageSignaledInterruptProperties", "MessageNumberLimit"));
                var pr = Texto(Valor(b + "Affinity Policy", "DevicePriority")); d["Prioridade"] = pr == "3" ? "Alta" : pr == "2" ? "Normal" : pr == "1" ? "Baixa" : pr == "" ? "Padrão" : pr;
                var po = Texto(Valor(b + "Affinity Policy", "DevicePolicy")); d["Afinidade"] = po == "" ? "Padrão" : "Política " + po + " " + Texto(Valor(b + "Affinity Policy", "AssignmentSetOverride"));
                r.Add(d);
            }
            Tabela(sb, r.OrderBy(x => x.T("Classe")).ThenBy(x => x.T("Dispositivo")), "Classe", "Dispositivo", "MSI", "Limite", "Prioridade", "Afinidade");
            var g = r.Where(x => x.T("Classe") == "Display").ToList(); if (g.Count > 0) Dados["msi_video"] = g.Select(x => x.T("Dispositivo") + ": " + x.T("MSI")).ToList();
        }

        // ------------------------------------------------------------ energia em tabela
        void EnergiaCompleta(StringBuilder sb)
        {
            var plano = Comando("powercfg.exe", "/getactivescheme"); sb.AppendLine(plano); sb.AppendLine(Comando("powercfg.exe", "/list"));
            Dados["plano_energia"] = Regex.Match(plano, @"\(([^()]*)\)\s*$").Groups[1].Value; Dados["plano_guid"] = Regex.Match(plano, "[0-9a-f]{8}-[0-9a-f-]{27}").Value;
            var ov = Texto(Valor(@"HKLM\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes", "ActiveOverlayAcPowerScheme"));
            var on = new Dictionary<string, string> { { "ded574b5-45a0-4f42-8737-46345c09c238", "Melhor desempenho" }, { "961cc777-2547-4f9d-8174-7d86181b8a7a", "Melhor eficiência" }, { "00000000-0000-0000-0000-000000000000", "Equilibrado" } };
            sb.AppendLine("Modo de energia na tomada: " + (on.ContainsKey(ov) ? on[ov] : ov == "" ? "padrão" : ov));
            Bloco(sb, "Estados de suspensão", () => sb.AppendLine(Comando("powercfg.exe", "/a")));
            Bloco(sb, "Todos os ajustes do plano ativo, inclusive os ocultos", () =>
            {
                string sub = "", nome = ""; var hex = new List<string>(); var op = new Dictionary<string, string>(); string idx = null; var r = new List<Linha>();
                Action fecha = () =>
                {
                    if (nome != "" && hex.Count >= 2)
                    {
                        Func<string, string> le = h => { var n = Convert.ToInt64(h, 16); string o; return op.TryGetValue(n.ToString("000"), out o) ? o : n == 4294967295 ? "sem limite" : n.ToString(); };
                        var l = new Linha(); l["Grupo"] = Cortar(sub, 34); l["Ajuste"] = Cortar(nome, 80); l["Na tomada"] = le(hex[hex.Count - 2]); l["Na bateria"] = le(hex[hex.Count - 1]); r.Add(l);
                    }
                    nome = ""; hex.Clear(); op.Clear(); idx = null;
                };
                foreach (var b in Comando("powercfg.exe", "/qh scheme_current", 60).Split('\n'))
                {
                    var s = b.TrimEnd(); int rec = s.Length - s.TrimStart().Length; var g = Regex.Match(s, @"([0-9a-fA-F]{8}-[0-9a-fA-F-]{27})\s*\((.*)\)");
                    if (g.Success) { if (rec <= 2) { fecha(); sub = g.Groups[2].Value; } else { fecha(); nome = g.Groups[2].Value; } continue; }
                    var h = Regex.Match(s, @":\s*0x([0-9a-fA-F]{8})\s*$"); if (h.Success) { hex.Add(h.Groups[1].Value); continue; }
                    var i = Regex.Match(s, @":\s*(\d{3})\s*$"); if (i.Success) { idx = i.Groups[1].Value; continue; }
                    if (idx != null) { var c = s.IndexOf(':'); if (c > 0) op[idx] = s.Substring(c + 1).Trim(); idx = null; }
                }
                fecha(); Tabela(sb, r, "Grupo", "Ajuste", "Na tomada", "Na bateria");
                Dados["energia_ajustes"] = r.GroupBy(x => x.T("Ajuste")).ToDictionary(g => g.Key, g => (object)(g.First().T("Na tomada") + " / " + g.First().T("Na bateria")));
            });
            Bloco(sb, "Economia do PCI Express", () =>
            {
                var m = Regex.Matches(Comando("powercfg.exe", "/q scheme_current SUB_PCIEXPRESS ASPM"), @":\s*0x([0-9a-fA-F]{8})\s*$", RegexOptions.Multiline);
                if (m.Count >= 2) { Dados["pcie_aspm"] = Convert.ToInt32(m[m.Count - 2].Groups[1].Value, 16); sb.AppendLine("Na tomada: " + new[] { "desligada", "moderada", "máxima" }[Math.Min(2, (int)Dados["pcie_aspm"])]); }
            });
            Bloco(sb, "Máximo do processador", () =>
            {
                var m = Regex.Matches(Comando("powercfg.exe", "/q scheme_current SUB_PROCESSOR PROCTHROTTLEMAX"), @":\s*0x([0-9a-fA-F]{8})\s*$", RegexOptions.Multiline);
                var n = Regex.Matches(Comando("powercfg.exe", "/q scheme_current SUB_PROCESSOR PROCTHROTTLEMIN"), @":\s*0x([0-9a-fA-F]{8})\s*$", RegexOptions.Multiline);
                if (m.Count >= 2) { Dados["cpu_max_pct"] = Convert.ToInt32(m[m.Count - 2].Groups[1].Value, 16); sb.AppendLine("Estado máximo na tomada: " + Dados["cpu_max_pct"] + "%"); }
                if (n.Count >= 2) sb.AppendLine("Estado mínimo na tomada: " + Convert.ToInt32(n[n.Count - 2].Groups[1].Value, 16) + "%");
            });
        }

        // ------------------------------------------------------------ complementos por área
        void ProcessadorCompleto(StringBuilder sb)
        {
            Processador(sb);
            Bloco(sb, "Máscaras de afinidade", () =>
            {
                var n = Nucleos(); if (n.Count == 0) { sb.AppendLine("(não disponível)"); return; }
                int max = n.Max(x => x.Classe); Func<IEnumerable<Nucleo>, string> masc = q => "0x" + q.Aggregate(0UL, (a, x) => a | (1UL << x.Logico)).ToString("X");
                sb.AppendLine("Todos os lógicos: " + masc(n));
                if (n.Any(x => x.Classe != max)) { sb.AppendLine("Só P-cores: " + masc(n.Where(x => x.Classe == max))); sb.AppendLine("Só E-cores: " + masc(n.Where(x => x.Classe != max))); }
                else sb.AppendLine("CPU não híbrida: todos os núcleos são iguais, afinidade P/E não se aplica");
                sb.AppendLine("Um lógico por núcleo físico: " + masc(n.GroupBy(x => x.Fisico).Select(g => g.OrderBy(x => x.Logico).First())));
                sb.AppendLine("Threads por núcleo (SMT/HT): " + (n.Count > n.Select(x => x.Fisico).Distinct().Count() ? "ligado" : "desligado ou não tem"));
                if (n.Select(x => x.Cache).Distinct().Count() > 1) foreach (var g in n.GroupBy(x => x.Cache)) sb.AppendLine("Bloco de cache " + g.Key + ": " + masc(g));
            });
            Bloco(sb, "Frequência agora, por núcleo", () =>
            {
                var r = Wmi(CIM, "Win32_PerfFormattedData_Counters_ProcessorInformation", "Name,ProcessorFrequency,PercentProcessorPerformance,PercentofMaximumFrequency,ParkingStatus,PercentProcessorUtility").Where(x => !x.T("Name").Contains("_Total")).ToList();
                foreach (var x in r) { x["Núcleo"] = x.T("Name"); x["MHz base"] = x.T("ProcessorFrequency"); x["Desempenho %"] = x.T("PercentProcessorPerformance"); x["Estacionado"] = x.T("ParkingStatus") == "1" ? "Sim" : "Não"; x["Uso %"] = x.T("PercentProcessorUtility"); }
                Tabela(sb, r, "Núcleo", "MHz base", "Desempenho %", "Uso %", "Estacionado"); Dados["nucleos_estacionados"] = r.Count(x => x.T("Estacionado") == "Sim");
            });
        }

        void MemoriaCompleta(StringBuilder sb)
        {
            Memoria(sb);
            Bloco(sb, "Slots", () => { foreach (var x in Wmi(CIM, "Win32_PhysicalMemoryArray")) { double m = x.N("MaxCapacityEx") > 0 ? x.N("MaxCapacityEx") : x.N("MaxCapacity"); sb.AppendLine("Slots na placa: " + x.T("MemoryDevices") + " | máximo suportado: " + Math.Round(m / 1048576) + " GB"); } });
            Bloco(sb, "Uso em detalhe", () =>
            {
                var x = Wmi(CIM, "Win32_PerfFormattedData_PerfOS_Memory").First(); Action<string, string> g = (n, c) => sb.AppendLine(n.PadRight(30) + GB(x.N(c)) + " GB");
                sb.AppendLine("Disponível".PadRight(30) + Math.Round(x.N("AvailableMBytes") / 1024, 1) + " GB"); g("Reservada pelos programas", "CommittedBytes"); g("Limite (RAM + paginação)", "CommitLimit"); g("Em espera (cache)", "StandbyCacheNormalPriorityBytes"); g("Modificada", "ModifiedPageListBytes"); g("Pool não paginado (drivers)", "PoolNonpagedBytes"); g("Pool paginado", "PoolPagedBytes");
                sb.AppendLine("Leituras do disco por falta".PadRight(30) + x.T("PageReadsPersec") + " por segundo"); sb.AppendLine("Faltas de página".PadRight(30) + x.T("PageFaultsPersec") + " por segundo"); Dados["pool_nao_paginado_gb"] = GB(x.N("PoolNonpagedBytes"));
            });
            Bloco(sb, "Compressão de memória", () => sb.AppendLine(Process.GetProcesses().Any(p => p.ProcessName == "Memory Compression") ? "Ligada" : "Desligada ou sem uso"));
        }

        void VideoCompleto(StringBuilder sb)
        {
            Video(sb);
            Bloco(sb, "Ligação dos monitores", () =>
            {
                var t = new Dictionary<string, string> { { "0", "VGA" }, { "4", "DVI" }, { "5", "HDMI" }, { "6", "LVDS" }, { "10", "DisplayPort" }, { "11", "DisplayPort interno" }, { "2147483648", "Tela interna" }, { "-2147483648", "Tela interna" } };
                foreach (var m in Wmi(@"root\wmi", "WmiMonitorConnectionParams", "VideoOutputTechnology,Active")) { var v = m.T("VideoOutputTechnology"); sb.AppendLine((t.ContainsKey(v) ? t[v] : "tipo " + v) + (m.T("Active") == "Sim" ? " (ativo)" : "")); }
            });
            Bloco(sb, "Opções gráficas do Windows", () =>
            {
                var v = Texto(Valor(@"HKCU\Software\Microsoft\DirectX\UserGpuPreferences", "DirectXUserGlobalSettings")); sb.AppendLine("Jogos em janela otimizados: " + (v.Contains("SwapEffectUpgradeEnable=1") ? "ligado" : v.Contains("SwapEffectUpgradeEnable=0") ? "desligado" : "padrão")); sb.AppendLine("Taxa variável (VRR): " + (v.Contains("VRROptimizeEnable=1") ? "ligada" : v.Contains("VRROptimizeEnable=0") ? "desligada" : "padrão")); sb.AppendLine("Agendamento de GPU (HAGS): " + Dados["hags"]);
            });
            Bloco(sb, "Ajustes do driver no registro", () =>
            {
                var f = new Regex("PowerMizer|PerfLevel|DynamicPstate|EnableUlps|PP_|KMD_|DisablePowerContainment|StutterMode|RMHd|Rmvideo|PreferSystemMemory|D3PCLatency|DisablePreemption|EnablePreemption", RegexOptions.IgnoreCase); int n = 0;
                using (var k = Abrir(@"HKLM\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                    foreach (var s in k.GetSubKeyNames().Where(x => Regex.IsMatch(x, @"^\d{4}$"))) using (var g = k.OpenSubKey(s)) foreach (var v in g.GetValueNames().Where(x => f.IsMatch(x)).Take(60)) { n++; sb.AppendLine("  [" + s + "] " + v + " = " + Cortar(Texto(g.GetValue(v)), 60)); }
                if (n == 0) sb.AppendLine("Nenhum ajuste de energia ou latência forçado");
            });
            Bloco(sb, "NVIDIA em detalhe", () =>
            {
                var s = Smi(); if (s == null) { sb.AppendLine("(sem placa NVIDIA)"); return; }
                var c = "name,vbios_version,pstate,clocks.gr,clocks.max.gr,clocks.mem,clocks.max.mem,temperature.gpu,fan.speed,power.draw,power.limit,power.default_limit,power.max_limit,pcie.link.gen.max,pcie.link.gen.current,pcie.link.width.max,pcie.link.width.current,utilization.gpu,memory.used,memory.total,clocks_throttle_reasons.active";
                var v = Comando(s, "--query-gpu=" + c + " --format=csv,noheader").Split('\n')[0].Split(','); var n = c.Split(',');
                if (v.Length == n.Length) for (int i = 0; i < n.Length; i++) sb.AppendLine(n[i].PadRight(34) + v[i].Trim()); else sb.AppendLine(string.Join(",", v));
                if (v.Length == n.Length) { Dados["pcie_largura"] = v[16].Trim(); Dados["pcie_largura_max"] = v[15].Trim(); }
            });
        }

        void ArmazenamentoCompleto(StringBuilder sb)
        {
            Armazenamento(sb);
            Bloco(sb, "Desgaste e temperatura", () =>
            {
                var r = Wmi(@"root\Microsoft\Windows\Storage", "MSFT_StorageReliabilityCounter"); foreach (var x in r) { var d = discos.FirstOrDefault(y => y.T("DeviceId") == x.T("DeviceId")); x["Disco"] = d == null ? x.T("DeviceId") : d.T("FriendlyName"); x["Temp °C"] = x.T("Temperature"); x["Desgaste %"] = x.T("Wear"); x["Horas ligado"] = x.T("PowerOnHours"); x["Erros sem correção"] = x.T("ReadErrorsUncorrected"); }
                Tabela(sb, r, "Disco", "Temp °C", "Desgaste %", "Horas ligado", "Erros sem correção"); if (r.Count > 0) { Dados["disco_desgaste_max"] = r.Max(x => x.N("Wear")); Dados["disco_temp_max"] = r.Max(x => x.N("Temperature")); }
            });
            Bloco(sb, "Formato das partições", () => { var r = Wmi(@"root\Microsoft\Windows\Storage", "MSFT_Disk", "Number,FriendlyName,PartitionStyle,IsBoot,FirmwareVersion"); foreach (var x in r) { x["Estilo"] = x.T("PartitionStyle") == "2" ? "GPT" : x.T("PartitionStyle") == "1" ? "MBR" : "?"; x["Boot"] = x.T("IsBoot"); if (x.T("IsBoot") == "Sim") Dados["disco_boot_estilo"] = x.T("Estilo"); } Tabela(sb, r, "Number", "FriendlyName", "Estilo", "Boot", "FirmwareVersion"); });
            Bloco(sb, "Resposta do disco em repouso", () => Tabela(sb, Wmi(CIM, "Win32_PerfFormattedData_PerfDisk_PhysicalDisk", "Name,PercentDiskTime,CurrentDiskQueueLength,DiskReadsPersec,DiskWritesPersec").Where(x => x.T("Name") != "_Total"), "Name", "PercentDiskTime", "CurrentDiskQueueLength", "DiskReadsPersec", "DiskWritesPersec"));
        }

        void Dispositivos(StringBuilder sb)
        {
            Bloco(sb, "Dispositivos com problema", () => { var r = Wmi(CIM, "Win32_PnPEntity", "Name,PNPClass,ConfigManagerErrorCode", "ConfigManagerErrorCode<>0").Where(x => x.T("ConfigManagerErrorCode") != "45").ToList(); if (r.Count == 0) sb.AppendLine("Nenhum"); else Tabela(sb, r, "Name", "PNPClass", "ConfigManagerErrorCode"); Dados["dispositivos_com_problema"] = r.Where(x => x.T("ConfigManagerErrorCode") != "22").Select(x => x.T("Name")).ToList(); });
            Bloco(sb, "Mouse, teclado e áudio", () => { foreach (var c in new[] { "Win32_PointingDevice", "Win32_Keyboard", "Win32_SoundDevice", "Win32_USBController" }) foreach (var n in WmiOuVazio(CIM, c, "Name").Select(x => x.T("Name")).Distinct()) sb.AppendLine(c.Substring(6).PadRight(16) + n); });
            Bloco(sb, "Drivers principais", () =>
            {
                var r = Wmi(CIM, "Win32_PnPSignedDriver", "DeviceName,DeviceClass,DriverVersion,DriverDate,DriverProviderName").Where(x => Regex.IsMatch(x.T("DeviceClass"), "^(DISPLAY|NET|MEDIA|HDC|SCSIADAPTER|USB|BLUETOOTH|SYSTEM|PROCESSOR|FIRMWARE)$", RegexOptions.IgnoreCase) && x.T("DeviceName") != "" && (x.T("DriverProviderName") != "Microsoft" || Regex.IsMatch(x.T("DeviceClass"), "DISPLAY|NET|HDC|SCSI", RegexOptions.IgnoreCase))).ToList();
                foreach (var x in r) { x["Data"] = DataWmi(x.T("DriverDate")); x["Classe"] = x.T("DeviceClass"); }
                Tabela(sb, r.GroupBy(x => x.T("DeviceName") + x.T("DriverVersion")).Select(g => g.First()).OrderBy(x => x.T("Classe")), "Classe", "DeviceName", "DriverVersion", "Data", "DriverProviderName");
            });
        }

        void SistemaCompleto(StringBuilder sb)
        {
            Bloco(sb, "Versão", () => { const string c = @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion"; foreach (var n in new[] { "ProductName", "EditionID", "DisplayVersion", "BuildLabEx", "InstallationType" }) sb.AppendLine(n.PadRight(18) + Texto(Valor(c, n))); var i = Valor(c, "InstallDate"); if (i is int) sb.AppendLine("Instalado em".PadRight(18) + new DateTime(1970, 1, 1).AddSeconds((int)i).ToLocalTime().ToString("dd/MM/yyyy")); foreach (var n in new[] { "Manufacturer", "Model" }) { var v = Texto(Valor(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\OEMInformation", n)); if (v != "") sb.AppendLine(("OEM " + n).PadRight(18) + v); } });
            Bloco(sb, "Atualizações instaladas", () => Tabela(sb, Wmi(CIM, "Win32_QuickFixEngineering", "HotFixID,Description,InstalledOn"), "HotFixID", "Description", "InstalledOn"));
            Bloco(sb, "Pontos de restauração", () => { var r = Wmi(@"root\default", "SystemRestore", "SequenceNumber,Description,CreationTime"); foreach (var x in r) x["Data"] = DataWmi(x.T("CreationTime")); if (r.Count == 0) sb.AppendLine("Nenhum ponto de restauração"); else Tabela(sb, r, "Data", "Description"); Dados["pontos_restauracao"] = r.Count; });
            Bloco(sb, "Ajustes por programa (compatibilidade e prioridade)", () =>
            {
                int n = 0; using (var k = Abrir(@"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers")) if (k != null) foreach (var v in k.GetValueNames()) { n++; sb.AppendLine("  " + Path.GetFileName(v) + " : " + Texto(k.GetValue(v))); }
                using (var k = Abrir(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options")) if (k != null) foreach (var s in k.GetSubKeyNames()) using (var p = k.OpenSubKey(s + "\\PerfOptions")) if (p != null && p.GetValue("CpuPriorityClass") != null) { n++; sb.AppendLine("  " + s + " : prioridade de CPU " + Texto(p.GetValue("CpuPriorityClass"))); }
                if (n == 0) sb.AppendLine("Nenhum");
            });
        }

        string PastaUsuario(string nome) { var v = Texto(Valor(@"HKCU\Volatile Environment", nome)); return v != "" ? v : Environment.GetEnvironmentVariable(nome) ?? ""; }

        void ConfigJogos(StringBuilder sb)
        {
            var loc = PastaUsuario("LOCALAPPDATA"); bool achou = false;
            var bom = new Regex(@"^(ResolutionSize[XY]|LastUserConfirmedResolutionSize[XY]|FullscreenMode|PreferredFullscreenMode|LastConfirmedFullscreenMode|FrameRateLimit|bUseVSync|bUseDynamicResolution|PreferredRefreshRate|PreferredRHI|PreferredFeatureLevel|LatencyTweak\w*|bMotionBlur|bShowGrass|b\w*Reflex\w*|bRayTracing|DLSSQuality|bUseNanite|sg\.\w+|LowInputLatencyModeIsEnabled|MeshQuality|bAllowMultithreadedRendering)\s*=", RegexOptions.IgnoreCase);
            Action<string, string> ini = (t, a) => Bloco(sb, t, () => { achou = true; foreach (var l in File.ReadAllLines(a).Select(x => x.Trim()).Where(x => bom.IsMatch(x)).Distinct()) sb.AppendLine("  " + Cortar(l, 120)); });
            var f = Path.Combine(loc, @"FortniteGame\Saved\Config\WindowsClient\GameUserSettings.ini"); if (File.Exists(f)) ini("Fortnite", f);
            var v = Path.Combine(loc, @"VALORANT\Saved\Config"); if (Directory.Exists(v)) { var a = Directory.GetDirectories(v).SelectMany(d => new[] { Path.Combine(d, @"Windows\GameUserSettings.ini"), Path.Combine(d, @"WindowsClient\GameUserSettings.ini") }).Where(File.Exists).OrderByDescending(File.GetLastWriteTime).FirstOrDefault(); if (a != null) ini("Valorant", a); }
            var st = Texto(Valor(@"HKCU\Software\Valve\Steam", "SteamPath")).Replace('/', '\\');
            if (st != "" && Directory.Exists(Path.Combine(st, "userdata")))
            {
                var a = Directory.GetDirectories(Path.Combine(st, "userdata")).Select(d => Path.Combine(d, @"730\local\cfg\cs2_video.txt")).Where(File.Exists).OrderByDescending(File.GetLastWriteTime).FirstOrDefault();
                if (a != null) Bloco(sb, "CS2", () => { achou = true; foreach (Match m in Regex.Matches(File.ReadAllText(a), "\"(setting\\.[\\w.]+)\"\\s+\"([^\"]*)\"")) if (!m.Groups[1].Value.Contains("knowndevice")) sb.AppendLine("  " + m.Groups[1].Value + " = " + m.Groups[2].Value); });
            }
            if (!achou) sb.AppendLine("Não achei configuração gráfica de Fortnite, Valorant ou CS2.");
        }

        void RedeCompleta(StringBuilder sb)
        {
            Rede(sb);
            Bloco(sb, "Distribuição entre núcleos (RSS)", () => Tabela(sb, Wmi(@"root\StandardCimv2", "MSFT_NetAdapterRssSettingData", "Name,Enabled,NumberOfReceiveQueues,BaseProcessorNumber,MaxProcessorNumber,MaxProcessors"), "Name", "Enabled", "NumberOfReceiveQueues", "BaseProcessorNumber", "MaxProcessorNumber", "MaxProcessors"));
            Bloco(sb, "Erros e pacotes perdidos na placa", () => { var r = Wmi(@"root\StandardCimv2", "MSFT_NetAdapterStatisticsSettingData", "Name,ReceivedPacketErrors,OutboundPacketErrors,ReceivedDiscardedPackets,OutboundDiscardedPackets"); Tabela(sb, r, "Name", "ReceivedPacketErrors", "OutboundPacketErrors", "ReceivedDiscardedPackets", "OutboundDiscardedPackets"); Dados["rede_erros"] = r.Sum(x => x.N("ReceivedPacketErrors") + x.N("OutboundPacketErrors")); });
            Bloco(sb, "Tamanho do pacote (MTU)", () => sb.AppendLine(Comando("netsh.exe", "int ipv4 show subinterfaces")));
        }

        void RedeTesteCompleto(StringBuilder sb)
        {
            RedeTeste(sb);
            Bloco(sb, "TCP e UDP, restante", () => { sb.AppendLine(Comando("netsh.exe", "int tcp show heuristics")); sb.AppendLine(Comando("netsh.exe", "int udp show global")); });
            Bloco(sb, "Políticas de prioridade de rede (QoS)", () => { int n = 0; using (var k = Abrir(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\QoS")) if (k != null) foreach (var s in k.GetSubKeyNames()) using (var p = k.OpenSubKey(s)) { n++; sb.AppendLine("  " + s + " : " + Path.GetFileName(Texto(p.GetValue("Application Name"))) + " DSCP " + Texto(p.GetValue("DSCP Value"))); } if (n == 0) sb.AppendLine("Nenhuma"); });
        }

        void TravamentosCompleto(StringBuilder sb)
        {
            Travamentos(sb);
            Bloco(sb, "Programas que fecharam ou travaram (14 dias)", () =>
            {
                var c = new Dictionary<string, int>(); var q = new EventLogQuery("Application", PathType.LogName, "*[System[(Provider[@Name='Application Error'] or Provider[@Name='Application Hang']) and (EventID=1000 or EventID=1002) and TimeCreated[timediff(@SystemTime) <= 1209600000]]]");
                using (var r = new EventLogReader(q)) for (var e = r.ReadEvent(); e != null; e = r.ReadEvent()) { var n = e.Properties.Count > 0 ? Texto(e.Properties[0].Value) : "?"; int x; c.TryGetValue(n, out x); c[n] = x + 1; e.Dispose(); }
                if (c.Count == 0) sb.AppendLine("Nenhum"); foreach (var x in c.OrderByDescending(y => y.Value).Take(15)) sb.AppendLine("  " + x.Key + ": " + x.Value + " vez(es)"); Dados["programas_que_travaram"] = c.OrderByDescending(y => y.Value).Take(15).ToDictionary(x => x.Key, x => (object)x.Value);
            });
            Bloco(sb, "Últimos erros do driver de vídeo", () =>
            {
                int n = 0; var q = new EventLogQuery("System", PathType.LogName, "*[System[Provider[@Name='nvlddmkm' or @Name='amdkmdag' or @Name='amdwddmg' or @Name='Display'] and (Level=1 or Level=2 or Level=3) and TimeCreated[timediff(@SystemTime) <= 1209600000]]]") { ReverseDirection = true };
                using (var r = new EventLogReader(q)) for (var e = r.ReadEvent(); e != null && n < 5; e = r.ReadEvent()) { n++; string m = null; try { m = e.FormatDescription(); } catch { } sb.AppendLine("  " + (e.TimeCreated.HasValue ? e.TimeCreated.Value.ToString("dd/MM HH:mm") : "") + " " + e.ProviderName + " " + e.Id + " " + Cortar(Texto(m), 140)); e.Dispose(); }
                if (n == 0) sb.AppendLine("Nenhum");
            });
            Bloco(sb, "Arquivos de tela azul e de travamento de vídeo", () => { var w = Environment.GetFolderPath(Environment.SpecialFolder.Windows); foreach (var p in new[] { "Minidump", @"LiveKernelReports\WATCHDOG" }) { var d = Path.Combine(w, p); var a = Directory.Exists(d) ? Directory.GetFiles(d, "*.dmp") : new string[0]; sb.AppendLine("  " + p + ": " + a.Length + (a.Length > 0 ? ", o mais novo de " + a.Max(x => File.GetLastWriteTime(x)).ToString("dd/MM/yyyy") : "")); } });
        }

        // ------------------------------------------------------------ o que foi encontrado
        static double Num(object o) { try { return o == null ? 0 : Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return 0; } }
        object D(string k) { object v; return Dados.TryGetValue(k, out v) ? v : null; }
        string S(string k) { return Texto(D(k)); }
        List<string> Li(string k) { var v = D(k) as IEnumerable; return v == null || D(k) is string ? new List<string>() : v.Cast<object>().Select(Texto).ToList(); }
        void Acha(string nivel, string t, string x) { Achados.Add(new Achado { Nivel = nivel, Titulo = t, Texto = x }); }
        const string MM = @"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management";
        const string RUIM = "Corrigir", MEDIO = "Atenção", BOM = "Certo";

        public void Analisar()
        {
            Achados.Clear(); bool note = S("tipo_pc") == "Notebook"; var jogos = string.Join("|", Li("jogos")); bool riot = Regex.IsMatch(jogos, "VALORANT|League of Legends", RegexOptions.IgnoreCase), valorant = Regex.IsMatch(jogos, "VALORANT", RegexOptions.IgnoreCase); bool w11 = Num(D("windows_build")) >= 22000;
            var regras = new Action[] {
                () => { var c = S("ram_canais"); if (c.StartsWith("Single")) Acha(RUIM, "Memória em single channel", c + ". Com dois pentes em canais diferentes, o processador ganha largura de memória e o FPS fica mais estável." + (Num(D("ram_slots")) >= 2 && Num(D("ram_pentes")) == 1 ? " A placa informa " + S("ram_slots") + " slots." : "")); else if (c.StartsWith("Misto")) Acha(MEDIO, "Pentes de memória diferentes", c + ". Só parte da memória trabalha em dual channel."); else if (c.StartsWith("Dual")) Acha(BOM, "Memória em dual channel", c); },
                () => { double g = Num(D("ram_gb")), u = Num(D("ram_windows_gb")), f = g - u; if (g > 0 && u > 0 && f >= Math.Max(1.5, g * 0.12)) Acha(f >= g * 0.25 ? RUIM : MEDIO, "O Windows não usa toda a memória", "Há " + Texto(g) + " GB instalados e o Windows usa " + Texto(u) + " GB. Pode ser memória reservada para o vídeo integrado na BIOS, limite no msconfig ou pente mal encaixado."); double s1 = Num(D("ram_soma_pentes_gb")), b1 = Num(D("ram_bios_gb")); if (s1 > 0 && b1 > 0 && s1 != b1) Acha(MEDIO, "Leituras de memória diferentes", "Os pentes somam " + Texto(s1) + " GB e a BIOS informa " + Texto(b1) + " GB. Vale conferir no Gerenciador de Tarefas."); },
                () => { double g = Num(D("ram_gb")); if (g > 0 && g <= 8) Acha(RUIM, "Pouca memória", "O PC tem " + g + " GB. Jogos atuais costumam pedir 16 GB."); },
                () => { double v = Num(Regex.Match(S("ram_mhz"), @"\d+").Value), n = Num(D("ram_mhz_modulo")); if (v > 0 && n > v + 60) Acha(note ? MEDIO : RUIM, "Memória abaixo da velocidade", "Está em " + v + " MHz e o módulo informa " + n + " MHz. " + (note ? "Em notebook, a placa pode ser o limite." : "O perfil XMP, EXPO ou DOCP da BIOS pode estar desligado.")); },
                () => { foreach (var t in telasLidas) { if (t.N("HzMaximo") >= t.N("HzAtual") + 10) Acha(S("energia").Contains("BATERIA") ? MEDIO : RUIM, "Monitor abaixo da taxa máxima", "Está em " + t.T("HzAtual") + " Hz e aceita " + t.T("HzMaximo") + " Hz em " + t.T("Resolucao") + "."); else if (t.N("HzAtual") >= 100) Acha(BOM, "Monitor na taxa máxima", t.T("Resolucao") + " a " + t.T("HzAtual") + " Hz"); } },
                () => { var ded = placasLidas.Where(x => x.Tipo == "Dedicada").ToList(); var p = telasLidas.FirstOrDefault(x => x.T("Principal") == "Sim"); if (!note && ded.Count > 0 && p != null && placasLidas.Any(x => x.Tipo == "Integrada" && x.Nome == p.T("Placa"))) Acha(RUIM, "Monitor ligado na placa-mãe", "A tela principal sai pelo vídeo integrado (" + p.T("Placa") + "). O cabo deve ir na placa de vídeo (" + ded[0].Nome + ")."); },
                () => { if (S("energia").Contains("BATERIA")) Acha(RUIM, "Notebook na bateria", "Na bateria o desempenho cai bastante. Repita o diagnóstico na tomada, com o carregador original."); },
                () => { double m = Num(D("cpu_max_pct")); if (m > 0 && m < 100) Acha(RUIM, "Processador limitado pelo plano de energia", "O estado máximo na tomada está em " + m + "%."); else if (S("plano_guid") == "a1841308-3541-4fab-bc81-f71556f20b4a") Acha(RUIM, "Plano de economia de energia ativo", "Este plano segura o processador."); },
                () => { var r = S("resize_bar"); if (r == "desligado" && placasLidas.Any(x => Regex.IsMatch(x.Nome, @"RTX [3-9]0\d\d|RTX 50\d\d"))) Acha(MEDIO, "Re-Size BAR desligado", "A placa aceita. Alguns jogos ganham um pouco, outros não mudam. Liga na BIOS, com o Windows em modo UEFI."); else if (r == "ligado") Acha(BOM, "Re-Size BAR ligado", "Confirmado pela placa de vídeo."); },
                () => { double a = Num(D("pcie_largura")), m = Num(D("pcie_largura_max")); if (!note && a > 0 && m > 0 && a < m) Acha(MEDIO, "Placa de vídeo com menos pistas", "Está em x" + a + " de x" + m + ". Pode ser economia em repouso ou encaixe no slot errado. Confirme com o jogo aberto."); },
                () => { var d = S("disco_windows"); if (d.StartsWith("HD")) Acha(RUIM, "Windows instalado em HD", "Um SSD muda a velocidade do PC inteiro e reduz engasgos de carregamento."); else if (d.StartsWith("SSD")) Acha(BOM, "Windows no SSD", d); foreach (var x in (discos ?? new List<Linha>()).Where(y => y.T("Saude") == "ATENÇÃO" || y.T("Saude") == "RUIM")) Acha(RUIM, "Disco com problema de saúde", x.T("FriendlyName") + ". Faça uma cópia dos seus arquivos antes de qualquer ajuste."); if (Num(D("disco_desgaste_max")) >= 80) Acha(MEDIO, "SSD com desgaste alto", S("disco_desgaste_max") + "% da vida útil usada."); },
                () => { foreach (var v in volumesLidos) if (v.N("TotalGB") > 0 && v.T("Letra") == Environment.SystemDirectory.Substring(0, 2) && v.N("LivreGB") / v.N("TotalGB") < 0.15) Acha(MEDIO, "Disco do Windows quase cheio", "Restam " + v.T("LivreGB") + " GB de " + v.T("TotalGB") + " GB em " + v.T("Letra") + "."); },
                () => { if (A("|DisableDeleteNotification") == "1" && S("disco_windows").StartsWith("SSD")) Acha(MEDIO, "TRIM desligado", "O SSD perde velocidade com o tempo."); if (atual.ContainsKey(MM + "|PagingFiles") && atual[MM + "|PagingFiles"].Trim() == "") Acha(MEDIO, "Arquivo de paginação desligado", "Alguns jogos fecham sozinhos quando a memória acaba."); },
                () => { var tpm = S("tpm"); bool t2 = tpm.StartsWith("2.0") && !tpm.Contains("desligado"), sbo = S("secure_boot") == "ligado"; if (!Admin || tpm == "" || tpm.StartsWith("não deu")) return; if (t2 && sbo) { Acha(BOM, "TPM 2.0 e Secure Boot ligados", "Prontos para os anti-cheats que exigem."); return; } var f = (t2 ? "" : "TPM 2.0") + (!t2 && !sbo ? " e " : "") + (sbo ? "" : "Secure Boot"); if (riot && w11) Acha(RUIM, f + (f.Contains(" e ") ? " não estão ativos" : " não está ativo"), "O Valorant e o League of Legends exigem os dois no Windows 11." + (S("uefi") == "Sim" ? "" : " O Windows está em modo Legacy: não ligue o Secure Boot antes de converter o disco.")); else if (valorant) Acha(MEDIO, f + (f.Contains(" e ") ? " não estão ativos" : " não está ativo"), "No Windows 10, o Valorant já exige do Ascendente para cima, e mais elos entram em 2027."); else Acha(MEDIO, f + (f.Contains(" e ") ? " não estão ativos" : " não está ativo"), "Alguns anti-cheats exigem."); },
                () => { var t = D("travamentos_14_dias") as Dictionary<string, object>; if (t == null) return; Func<string, double> n = k => t.ContainsKey(k) ? Num(t[k]) : 0; if (n("Erros de hardware (WHEA)") > 0) Acha(RUIM, "Erros de hardware registrados", n("Erros de hardware (WHEA)") + " em 14 dias. Pode ser memória, overclock ou peça com defeito. Resolva antes de otimizar."); if (n("Telas azuis") > 0) Acha(RUIM, "Tela azul recente", n("Telas azuis") + " em 14 dias."); if (n("Desligamentos inesperados") > 1) Acha(MEDIO, "Desligamentos inesperados", n("Desligamentos inesperados") + " em 14 dias. Pode ser queda de luz, fonte ou temperatura."); if (n("Driver de vídeo reiniciado") > 0) Acha(RUIM, "Driver de vídeo reiniciou", n("Driver de vídeo reiniciado") + " em 14 dias."); if (t.Count == 6 && t.Values.Sum(x => Num(x)) == 0) Acha(BOM, "Sem travamentos registrados", "Nenhum erro grave nos últimos 14 dias."); },
                () => { var p = D("programas_que_travaram") as Dictionary<string, object>; if (p == null) return; var m = p.Where(x => Num(x.Value) >= 3).Select(x => x.Key + " (" + x.Value + ")").Take(4).ToList(); if (m.Count > 0) Acha(MEDIO, "Programas fechando sozinhos", string.Join(", ", m) + " nos últimos 14 dias."); },
                () => { var d = Li("dispositivos_com_problema"); if (d.Count > 0) Acha(MEDIO, "Dispositivo com driver faltando ou com erro", string.Join(", ", d.Take(4))); },
                () => { double d = Num(D("dpc_total")); if (d >= 5) Acha(MEDIO, "Drivers ocupando o processador", "Média de " + d.ToString("0.0") + "% em DPC com o PC parado. Pode causar engasgo e estalo no som."); },
                () => { foreach (var s in Li("ping").Where(x => x.StartsWith("Roteador"))) { var m = Regex.Match(s, @"recebidos (\d+)/30 \| média ([\d.,]+) ms \| mín (\d+) ms \| máx (\d+)"); if (!m.Success) continue; int rec = int.Parse(m.Groups[1].Value), mx = int.Parse(m.Groups[4].Value); if (rec < 29 || mx >= 30) Acha(MEDIO, "Conexão instável até o roteador", (30 - rec) + " de 30 pacotes perdidos, pico de " + mx + " ms. O problema está dentro de casa: sinal, cabo ou roteador."); else { var fora = Li("ping").Where(x => !x.StartsWith("Roteador")).Select(x => Regex.Match(x, @"recebidos (\d+)/30")).Where(x => x.Success).Select(x => int.Parse(x.Groups[1].Value)).ToList(); if (fora.Count >= 2 && fora.All(x => x < 29)) Acha(MEDIO, "Perda de pacote fora de casa", "Até o roteador está perfeito. A perda está no provedor."); else Acha(BOM, "Rede interna estável", s); } } },
                () => { foreach (var r in Li("rede")) if (r.StartsWith("Wi-Fi") && !Li("rede").Any(x => x.StartsWith("Cabo"))) Acha(MEDIO, "Internet pelo Wi-Fi", "Cabo costuma dar ping mais estável."); else if (r.StartsWith("Cabo 100 ")) Acha(MEDIO, "Cabo de rede a 100 Mbps", "Pode ser o cabo, a porta ou o roteador."); if (Num(D("rede_erros")) > 100) Acha(MEDIO, "Erros na placa de rede", S("rede_erros") + " pacotes com erro desde que o PC ligou."); },
                () => { if (S("aceleracao_mouse") == "Sim") Acha(MEDIO, "Aceleração do mouse ligada", "Atrapalha a mira em jogos que não usam entrada direta. Mudar altera a sensação da mira."); },
                () => { if (A("GameDVR|HistoricalCaptureEnabled") == "1") Acha(MEDIO, "Gravação em segundo plano ligada", "O Windows grava enquanto você joga. Desligue se não usa os clipes."); if (A("|AutoGameModeEnabled") == "0") Acha(MEDIO, "Modo de Jogo desligado", "O padrão do Windows é ligado."); },
                () => { if (S("hags") == "desligado" && placasLidas.Any(x => Regex.IsMatch(x.Nome, @"RTX [45]0\d\d"))) Acha(MEDIO, "Agendamento de GPU desligado", "O HAGS está desligado, e a geração de quadros do DLSS nesta placa precisa dele ligado."); },
                () => { var m = Li("msi_video").Where(x => x.EndsWith(": Não")).ToList(); if (m.Count > 0) Acha(MEDIO, "Placa de vídeo sem MSI", string.Join(", ", m.Select(x => x.Substring(0, x.Length - 5))) + " usa interrupção por linha, que pode aumentar a latência."); },
                () => { if (!note && Num(D("pcie_aspm")) > 0) Acha(MEDIO, "Economia de energia no PCI Express", "O link está em economia " + (Num(D("pcie_aspm")) == 2 ? "máxima" : "moderada") + " na tomada. Em PC de mesa dá para desligar. O efeito costuma ser pequeno."); },
                () => { var r = EthernetEconomica(); if (r != "") Acha(MEDIO, "Economia de energia na placa de rede", r + " está com EEE ligado. Em alguns roteadores isso causa oscilação no ping."); },
                () => { if (S("hvci_rodando") == "Sim") Acha(MEDIO, "Integridade da Memória ligada", "Pode custar um pouco de FPS, mas protege o Windows e alguns anti-cheats exigem. Não desligue sem conferir os jogos."); },
                () => { var e = Li("servicos_essenciais_desligados"); if (e.Count > 0) Acha(RUIM, "Serviços essenciais desligados", string.Join(", ", e) + ". Podem causar falha de som, rede, atualização ou proteção."); },
                () => { if (A("|NoAutoUpdate") == "1") Acha(MEDIO, "Windows Update bloqueado", "O PC fica sem correções de segurança."); if ((A("|DisableAntiSpyware") == "1" || A("|DisableRealtimeMonitoring") == "1") && Li("antivirus").Count > 0 && Li("antivirus").All(x => Regex.IsMatch(x, "Defender", RegexOptions.IgnoreCase))) Acha(RUIM, "PC sem antivírus", "O Defender foi desligado e não há outro antivírus."); },
                () => { var b = S("boot_forcado"); if (b != "") Acha(MEDIO, "Relógio do Windows forçado", b + ". Foi mudado por algum ajuste e pode piorar a fluidez."); double q; if (double.TryParse(A("|MouseDataQueueSize"), out q) && q < 100 || double.TryParse(A("|KeyboardDataQueueSize"), out q) && q < 100) Acha(MEDIO, "Fila de mouse ou teclado reduzida", "Pode perder movimento ou clique."); if (A("|TdrLevel") == "0") Acha(MEDIO, "Proteção do driver de vídeo desligada", "Um travamento da placa pode congelar o PC inteiro."); },
                () => { if (mexidos + Num(D("servicos_desligados_da_lista")) >= 12) Acha(MEDIO, "Windows já foi modificado", "Fora do padrão: " + mexidos + " ajuste(s) e " + S("servicos_desligados_da_lista") + " serviço(s) desligado(s). Sobra menos ganho por configuração, e vale revisar o que foi mexido."); },
                () => { int n = Li("inicializacao").Count; if (n >= 8) Acha(MEDIO, "Muitos programas iniciando junto", n + " programas abrem com o Windows."); else if (n > 0) Acha(BOM, "Inicialização enxuta", n + " programa(s) abrem com o Windows."); },
                () => { double u = Num(D("ram_em_uso_gb")), g = Num(D("ram_gb")); if (g > 0 && u / g >= 0.55) Acha(MEDIO, "Muita memória usada em repouso", u + " GB de " + g + " GB antes de abrir o jogo."); var p = Li("processos_pesados"); if (p.Count > 0) Acha(MEDIO, "Programa pesando em repouso", string.Join(", ", p)); },
                () => { var g = placasLidas.FirstOrDefault(x => x.Tipo == "Dedicada"); DateTime d; if (g != null && DateTime.TryParseExact(g.Data, new[] { "M-d-yyyy", "MM-dd-yyyy", "M/d/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) && (DateTime.Now - d).TotalDays > 365) Acha(MEDIO, "Driver de vídeo antigo", "O driver é de " + d.ToString("MM/yyyy") + ". Se a placa ainda recebe atualização, vale instalar a mais nova."); },
                () => { var t = D("teste_jogo") as Dictionary<string, object>; if (t != null) foreach (var x in ((IEnumerable)t["leitura"]).Cast<object>().Select(Texto)) Acha(MEDIO, "Teste com o jogo aberto", x); }
            };
            foreach (var r in regras) { try { r(); } catch { } }
            var ord = new[] { RUIM, MEDIO, BOM }; var o2 = Achados.OrderBy(x => Array.IndexOf(ord, x.Nivel)).ToList(); Achados.Clear(); Achados.AddRange(o2);
            Dados["achados"] = Achados.Select(x => new[] { x.Nivel, x.Titulo, x.Texto }).ToList();
        }

        // sempre aparecem: coisa que pode causar perda de dados, defeito ou falta de proteção, e o resultado do teste pedido pela pessoa
        static readonly string[] SEMPRE = { "Erros de hardware registrados", "Disco com problema de saúde", "SSD com desgaste alto", "PC sem antivírus", "Tela azul recente", "Driver de vídeo reiniciou", "Windows Update bloqueado", "Serviços essenciais desligados", "Teste com o jogo aberto" };
        // ajustes técnicos mostrados, por ordem de impacto, com o caminho para conferir ou mudar
        static readonly Dictionary<string, string> TECNICOS = new Dictionary<string, string> {
            { "Processador limitado pelo plano de energia", "Volte para 100% com: powercfg /setacvalueindex scheme_current sub_processor PROCTHROTTLEMAX 100 e depois powercfg /setactive scheme_current." },
            { "Memória abaixo da velocidade", "Fica na BIOS, em XMP, EXPO ou DOCP. Se o PC ficar instável, volte ao automático." },
            { "Memória em single channel", "Para casar, o segundo pente deve ter a mesma capacidade, frequência e latência." },
            { "Relógio do Windows forçado", "O padrão volta com bcdedit /deletevalue e o nome do ajuste, seguido de reinício." },
            { "Re-Size BAR desligado", "Na BIOS: Above 4G Decoding e Re-Size BAR ligados, com CSM desligado." },
            { "Agendamento de GPU desligado", "Fica em Configurações gráficas padrão e pede reinício." },
            { "Placa de vídeo sem MSI", "É uma troca de registro por dispositivo. Faça um ponto de restauração antes." },
            { "TRIM desligado", "Volta com: fsutil behavior set DisableDeleteNotify 0." },
            { "Fila de mouse ou teclado reduzida", "O padrão é 100 nos parâmetros de mouclass e kbdclass." },
            { "Drivers ocupando o processador", "O próximo passo é achar o driver com o LatencyMon." },
            { "Placa de vídeo com menos pistas", "" }, { "Pentes de memória diferentes", "" },
            { "Economia de energia no PCI Express", "Fica no plano de energia, em PCI Express, Gerenciamento de energia do estado do link." },
            { "Economia de energia na placa de rede", "Fica nas propriedades avançadas do adaptador, em Ethernet com eficiência energética." },
            { "Proteção do driver de vídeo desligada", "O padrão volta ao apagar o valor TdrLevel." },
            { "Integridade da Memória ligada", "" } };
        static readonly string[] GRANDES = { "Monitor ligado na placa-mãe", "Monitor abaixo da taxa máxima" };

        public List<Achado> Visiveis()
        {
            var v = Achados.Where(x => SEMPRE.Contains(x.Titulo) || GRANDES.Contains(x.Titulo)).ToList();
            v.AddRange(TECNICOS.Keys.SelectMany(k => Achados.Where(x => x.Titulo == k)).Take(3).Select(x => new Achado { Nivel = "Ajuste", Titulo = x.Titulo, Texto = (x.Texto + " " + TECNICOS[x.Titulo]).Trim() }));
            if (v.Count == 0) v.AddRange(Achados.Where(x => x.Nivel != BOM).Take(1));
            return v;
        }
        public int Guardados() { return Achados.Count(x => x.Nivel != BOM) - Visiveis().Count; }
        public List<string> Certos() { return Achados.Where(x => x.Nivel == BOM).Select(x => x.Titulo).Distinct().ToList(); }

        public string TextoAchados()
        {
            var sb = new StringBuilder(); sb.AppendLine(); sb.AppendLine("==================== O QUE FOI ENCONTRADO ====================");
            foreach (var g in Achados.GroupBy(x => x.Nivel)) { sb.AppendLine(); sb.AppendLine("[" + g.Key.ToUpper() + "] " + g.Count()); foreach (var x in g) sb.AppendLine("  - " + x.Titulo + ": " + x.Texto); }
            sb.AppendLine(); sb.AppendLine("Leitura automática e indicativa. A confirmação vem da análise do relatório."); return sb.ToString();
        }

        [DllImport("ntdll.dll")] static extern int NtQueryTimerResolution(out uint min, out uint max, out uint atual);
        [DllImport("kernel32.dll")] static extern bool QueryPerformanceFrequency(out long f);
    }
}
