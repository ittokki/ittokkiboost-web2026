using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.Versioning;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("Diagnóstico ITTOKKIBOOST")]
[assembly: AssemblyProduct("Diagnóstico ITTOKKIBOOST")]
[assembly: AssemblyCompany("ITTOKKIBOOST")]
[assembly: AssemblyCopyright("© 2026 ITTOKKIBOOST")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.7.2")]

namespace Ittokkiboost
{
    static class Programa
    {
        public const string Versao = "1.0.0";
        public static string Base = "https://ittokkiboost.srnunes71.workers.dev";

        [STAThread]
        static void Main(string[] args)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            string sid = null, mesa = null; bool rodar = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--rodar") rodar = true;
                else if (args[i] == "--sid" && i + 1 < args.Length) sid = args[++i];
                else if (args[i] == "--mesa" && i + 1 < args.Length) mesa = args[++i];
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Janela(rodar, sid, mesa));
        }
    }

    static class Cor
    {
        public static readonly Color Fundo = ColorTranslator.FromHtml("#08090d"), Cartao = ColorTranslator.FromHtml("#11141c"), Linha = ColorTranslator.FromHtml("#232836"),
            Texto = ColorTranslator.FromHtml("#e9ecf2"), Suave = ColorTranslator.FromHtml("#a3aabb"), Verde = ColorTranslator.FromHtml("#39ff88"), Escuro = ColorTranslator.FromHtml("#04140b"),
            Aviso = ColorTranslator.FromHtml("#ffb13c");
    }

    class Botao : Button
    {
        readonly bool cheio; bool sobre;
        public Botao(string t, bool cheio)
        {
            this.cheio = cheio; Text = t; FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold); Size = new Size(210, 46); TabStop = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            MouseEnter += (s, e) => { sobre = true; Invalidate(); }; MouseLeave += (s, e) => { sobre = false; Invalidate(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Parent == null ? Cor.Fundo : Parent.BackColor);
            var r = new RectangleF(1, 1, Width - 3, Height - 3);
            using (var c = Desenho.Arredondado(r, Height * 0.24f))
            {
                var f = !Enabled ? Cor.Linha : cheio ? (sobre ? ControlPaint.Light(Cor.Verde, .4f) : Cor.Verde) : Cor.Fundo;
                using (var b = new SolidBrush(f)) g.FillPath(b, c);
                if (!cheio || !Enabled) using (var p = new Pen(sobre && Enabled ? Cor.Verde : Cor.Linha, 1.5f)) g.DrawPath(p, c);
                if (Focused && Enabled) using (var p = new Pen(cheio ? Cor.Texto : Cor.Verde, 2f)) g.DrawPath(p, c);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, !Enabled ? Cor.Suave : cheio ? Cor.Escuro : Cor.Texto, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    static class Desenho
    {
        public static GraphicsPath Arredondado(RectangleF r, float raio)
        {
            float d = raio * 2; var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
    }

    class Barra : Control
    {
        double v; public double Valor { get { return v; } set { v = Math.Max(0, Math.Min(1, value)); Invalidate(); } }
        public Barra() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); TabStop = false; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Cor.Fundo);
            using (var c = Desenho.Arredondado(new RectangleF(0, 0, Width - 1, Height - 1), (Height - 1) / 2f)) using (var b = new SolidBrush(Cor.Linha)) g.FillPath(b, c);
            float w = (float)((Width - 1) * v); if (w < Height) w = v > 0 ? Height : 0; if (w <= 0) return;
            using (var c = Desenho.Arredondado(new RectangleF(0, 0, w, Height - 1), (Height - 1) / 2f)) using (var b = new SolidBrush(Cor.Verde)) g.FillPath(b, c);
        }
    }

    class Janela : Form
    {
        readonly string sid, mesa;
        Leitura leitura; string relatorio = "", dados = "{}";
        Panel pagina; bool iniciou; CancellationTokenSource parar;
        readonly string id = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        const int L = 48, W = 664;

        public Janela(bool rodar, string sid, string mesa)
        {
            this.sid = sid; this.mesa = mesa;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Diagnóstico ITTOKKIBOOST"; BackColor = Cor.Fundo; ForeColor = Cor.Texto; Font = new Font("Segoe UI", 10.5f);
            ClientSize = new Size(760, 640); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            try { using (var s = Recurso("icone.ico")) Icon = new Icon(s); } catch { }
            var logo = new PictureBox { Left = L, Top = 26, Width = 180, Height = 64, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Cor.Fundo, AccessibleName = "ittokki boost" };
            try { logo.Image = Image.FromStream(Recurso("logo.png")); } catch { }
            Controls.Add(logo);
            Inicio();
            ResumeLayout(false); PerformLayout();
            Load += (s, e) => { iniciou = true; if (rodar) Rodando(); };
            FormClosing += (s, e) => { if (parar != null) parar.Cancel(); };
        }

        static Stream Recurso(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }

        Panel Nova()
        {
            SuspendLayout();
            if (pagina != null) { Controls.Remove(pagina); pagina.Dispose(); }
            pagina = new Panel { BackColor = Cor.Fundo };
            return pagina;
        }
        void Mostrar()
        {
            float f; using (var g = Graphics.FromHwnd(IntPtr.Zero)) f = g.DpiX / 96f;
            pagina.SetBounds(0, 104, 760, 536);
            if (iniciou && f != 1f) pagina.Scale(new SizeF(f, f));
            Controls.Add(pagina); ResumeLayout(true);
            var b = pagina.Controls.OfType<Control>().FirstOrDefault(c => c is TextBox) ?? pagina.Controls.OfType<Botao>().FirstOrDefault();
            if (b != null) b.Select();
        }

        Label Rotulo(string t, int y, float tam = 10.5f, Color? cor = null, bool negrito = false, int x = L, int w = W, int h = 0)
        {
            var l = new Label { Text = t, Left = x, Top = y, Font = new Font("Segoe UI", tam, negrito ? FontStyle.Bold : FontStyle.Regular), ForeColor = cor ?? Cor.Texto, UseMnemonic = false, BackColor = Color.Transparent };
            l.AutoSize = false;
            if (h == 0) { float f; using (var g = Graphics.FromHwnd(IntPtr.Zero)) f = g.DpiX / 96f; h = (int)Math.Ceiling(TextRenderer.MeasureText(t.Length == 0 ? "X" : t, l.Font, new Size((int)(w * f) - 8, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height / f) + 6; }
            l.Size = new Size(w, h);
            pagina.Controls.Add(l); return l;
        }
        Botao Acao(string t, bool cheio, int x, int y, int w, EventHandler a) { var b = new Botao(t, cheio) { Left = x, Top = y, Width = w }; b.Click += a; pagina.Controls.Add(b); return b; }
        LinkLabel Ligacao(string t, int x, int y, Action a)
        {
            var l = new LinkLabel { Text = t, Left = x, Top = y, AutoSize = true, LinkColor = Cor.Verde, ActiveLinkColor = Cor.Texto, VisitedLinkColor = Cor.Verde, Font = new Font("Segoe UI", 9.75f), BackColor = Color.Transparent };
            l.LinkClicked += (s, e) => a(); pagina.Controls.Add(l); return l;
        }
        static void Abrir(string url) { try { Process.Start(url); } catch { } }

        // ---------------------------------------------------------------- telas

        void Inicio()
        {
            Nova();
            Rotulo("Diagnóstico do seu PC", 14, 22, null, true);
            Rotulo("Este aplicativo olha peças, Windows, drivers, energia e rede para mostrar onde o seu PC perde desempenho.", 64, 11, Cor.Suave);
            var itens = new[] { "Só lê. Não muda, não instala e não apaga nada.", "Leva cerca de 2 minutos, com os jogos fechados.", "Você vê o relatório antes. Só é enviado se você autorizar." };
            for (int i = 0; i < itens.Length; i++) { Rotulo("✓", 138 + i * 38, 12, Cor.Verde, true, L, 28); Rotulo(itens[i], 138 + i * 38, 11, null, false, L + 30, W - 30); }
            Rotulo("O Windows vai pedir permissão de administrador, necessária para ler BIOS, TPM e energia.", 272, 10, Cor.Suave);
            Acao("Começar", true, L, 330, 220, (s, e) => Comecar());
            Ligacao("Aviso de privacidade", L + 244, 343, () => Abrir(Programa.Base + "/privacidade"));
            Rotulo("Versão " + Programa.Versao, 486, 9, Cor.Suave);
            Mostrar();
        }

        void Comecar()
        {
            if (Leitura.EhAdmin()) { Rodando(); return; }
            try
            {
                var s = WindowsIdentity.GetCurrent().User; var m = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--rodar --sid " + s + " --mesa \"" + m + "\"") { UseShellExecute = true, Verb = "runas" });
                Close();
            }
            catch { Rodando(); }
        }

        void Rodando()
        {
            Nova();
            Rotulo("Lendo o seu PC", 14, 22, null, true);
            var passo = Rotulo("Preparando", 72, 11, Cor.Suave, false, L, W, 28);
            var barra = new Barra { Left = L, Top = 112, Width = W, Height = 14 }; pagina.Controls.Add(barra);
            var pct = Rotulo("0%", 138, 11, Cor.Verde, true, L, 100, 28);
            Rotulo("Deixe os jogos fechados até terminar.", 186, 10.5f, Cor.Suave);
            if (!Leitura.EhAdmin()) Rotulo("Sem a permissão de administrador, algumas partes do relatório vão ficar vazias.", 222, 10, Cor.Aviso);
            Mostrar();
            leitura = new Leitura(sid);
            leitura.Passo += (i, n, t) => Tela(() => { passo.Text = t; barra.Valor = i / (double)n; pct.Text = (int)(100.0 * i / n) + "%"; });
            Task.Run(() =>
            {
                try { leitura.Rodar(); Fechar(); Tela(PerguntaJogo); }
                catch (Exception e) { Tela(() => Falhou(e.Message)); }
            });
        }

        void Fechar()
        {
            relatorio = leitura.Limpar(leitura.Relatorio.ToString(), mesa == null ? null : NomeDaPasta(mesa));
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            leitura.Dados["ficha"] = leitura.Ficha.Select(x => new[] { x.Key, x.Value }).ToList();
            dados = leitura.Limpar(js.Serialize(leitura.Dados), mesa == null ? null : NomeDaPasta(mesa));
        }
        static string NomeDaPasta(string m)
        {
            var p = m.Split('\\'); int i = Array.FindIndex(p, x => x.Equals("Users", StringComparison.OrdinalIgnoreCase));
            return i >= 0 && i + 1 < p.Length ? p[i + 1] : null;
        }

        void Tela(Action a) { if (IsDisposed) return; try { if (InvokeRequired) BeginInvoke(a); else a(); } catch { } }

        void PerguntaJogo()
        {
            Nova();
            Rotulo("Quer medir com o jogo aberto?", 14, 22, null, true);
            Rotulo("É opcional e leva 3 minutos. Mostra se quem segura o seu FPS é o processador, a placa de vídeo ou a memória.", 66, 11, Cor.Suave);
            var p = new[] { "Clique em Medir e abra o seu jogo.", "Entre numa partida ou no treino em até 1 minuto.", "Jogue 2 minutos. O PC apita quando terminar." };
            for (int i = 0; i < p.Length; i++) { Rotulo((i + 1).ToString(), 142 + i * 38, 12, Cor.Verde, true, L, 28); Rotulo(p[i], 142 + i * 38, 11, null, false, L + 30, W - 30); }
            Rotulo("O aplicativo não toca no jogo: só lê os contadores de uso do Windows.", 268, 10, Cor.Suave);
            Acao("Medir com o jogo", true, L, 330, 220, (s, e) => Medindo());
            Acao("Pular", false, L + 236, 330, 140, (s, e) => Revisar());
            Mostrar();
        }

        void Medindo()
        {
            Nova();
            var tit = Rotulo("Abra o seu jogo", 14, 22, null, true);
            var sub = Rotulo("A medição começa sozinha. Pode minimizar esta janela.", 72, 11, Cor.Suave, false, L, W, 28);
            var num = Rotulo("60", 130, 54, Cor.Verde, true, L, 300, 110);
            var barra = new Barra { Left = L, Top = 256, Width = W, Height = 14 }; pagina.Controls.Add(barra);
            parar = new CancellationTokenSource(); var tk = parar.Token; bool pulou = false;
            Acao("Cancelar o teste", false, L, 330, 220, (s, e) => { pulou = true; parar.Cancel(); });
            Mostrar();
            Task.Run(() =>
            {
                for (int i = 60; i > 0 && !tk.IsCancellationRequested; i--) { int n = i; Tela(() => { num.Text = n.ToString(); barra.Valor = (60 - n) / 60.0; }); tk.WaitHandle.WaitOne(1000); }
                if (!tk.IsCancellationRequested)
                {
                    Apito(660, 200);
                    Tela(() => { tit.Text = "Medindo"; sub.Text = "Pode jogar normal."; });
                    try { leitura.TesteJogo(120, n => Tela(() => { num.Text = n.ToString(); barra.Valor = (120 - n) / 120.0; }), tk); } catch { }
                    Apito(880, 250); Apito(1175, 350);
                    if (!pulou) Fechar();
                }
                Tela(() => { if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); Revisar(); });
            });
        }
        static void Apito(int f, int ms) { try { Console.Beep(f, ms); } catch { } }

        TextBox Campo(string rotulo, int x, int y, int w, int max)
        {
            Rotulo(rotulo, y, 9.75f, Cor.Suave, false, x, w);
            var t = new TextBox { Left = x, Top = y + 23, Width = w, MaxLength = max, BackColor = Cor.Cartao, ForeColor = Cor.Texto, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 11), AccessibleName = rotulo };
            pagina.Controls.Add(t); return t;
        }
        CheckBox Marca(string t, int y, int h)
        {
            var c = new CheckBox { Text = t, Left = L, Top = y, Width = W, Height = h, ForeColor = Cor.Texto, Font = new Font("Segoe UI", 10), CheckAlign = ContentAlignment.TopLeft, TextAlign = ContentAlignment.TopLeft, UseMnemonic = false, BackColor = Cor.Fundo };
            pagina.Controls.Add(c); return c;
        }

        string vNome = "", vContato = "", vJogo = "", vQueixa = "";

        void Revisar()
        {
            parar = null; Nova();
            Rotulo("Relatório pronto", 4, 20, null, true);
            Rotulo("Envie para a ITTOKKIBOOST analisar e responder, ou só salve no seu PC.", 46, 10.5f, Cor.Suave);
            var ver = Acao("Ver o relatório completo", false, L, 80, 250, (s, e) => VerRelatorio()); ver.Height = 40;
            int m = (W - 20) / 2;
            var nome = Campo("Nome ou apelido", L, 134, m, 60); var contato = Campo("Instagram ou WhatsApp para a resposta", L + m + 20, 134, m, 80);
            var jogo = Campo("Jogo que você mais joga", L, 200, m, 60); var queixa = Campo("O que incomoda? (opcional)", L + m + 20, 200, m, 300);
            nome.Text = vNome; contato.Text = vContato; jogo.Text = vJogo; queixa.Text = vQueixa;
            var aceite = Marca("Autorizo o envio deste relatório (peças, configurações do Windows, programas e jogos instalados) e do meu contato para a ITTOKKIBOOST analisar o meu PC e me responder.", 274, 60);
            var idade = Marca("Tenho 18 anos ou mais, ou um responsável está autorizando comigo.", 338, 28);
            Ligacao("Ler o aviso de privacidade", L + 17, 370, () => Abrir(Programa.Base + "/privacidade"));
            var erro = Rotulo("", 400, 10, Cor.Aviso, false, L, W, 40);
            Botao enviar = null, salvar = null;
            Action ver2 = () => enviar.Enabled = aceite.Checked && idade.Checked && nome.Text.Trim() != "" && contato.Text.Trim().Length >= 4;
            enviar = Acao("Autorizar e enviar", true, L, 446, 240, (s, e) =>
            {
                vNome = nome.Text.Trim(); vContato = contato.Text.Trim(); vJogo = jogo.Text.Trim(); vQueixa = queixa.Text.Trim();
                enviar.Enabled = salvar.Enabled = false; enviar.Text = "Enviando"; erro.Text = "";
                Task.Run(() =>
                {
                    string falha = Enviar();
                    Tela(() =>
                    {
                        if (falha == null) { Enviado(); return; }
                        enviar.Text = "Tentar de novo"; enviar.Enabled = salvar.Enabled = true; erro.Text = falha;
                    });
                });
            });
            salvar = Acao("Só salvar no PC", false, L + 256, 446, 200, (s, e) => Salvar(erro));
            aceite.CheckedChanged += (s, e) => ver2(); idade.CheckedChanged += (s, e) => ver2(); nome.TextChanged += (s, e) => ver2(); contato.TextChanged += (s, e) => ver2();
            ver2(); Mostrar();
        }

        void VerRelatorio()
        {
            using (var f = new Form { Text = "Relatório completo", BackColor = Cor.Fundo, ClientSize = new Size(Width + 160, Height), StartPosition = FormStartPosition.CenterParent, Icon = Icon, MinimizeBox = false })
            {
                var t = new TextBox { Multiline = true, ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both, Dock = DockStyle.Fill, BackColor = Cor.Cartao, ForeColor = Cor.Texto, BorderStyle = BorderStyle.None, Font = new Font("Consolas", 10), MaxLength = int.MaxValue, Text = relatorio };
                f.Controls.Add(t); f.Shown += (s, e) => t.Select(0, 0); f.ShowDialog(this);
            }
        }

        void Salvar(Label aviso)
        {
            try
            {
                var pasta = mesa != null && Directory.Exists(mesa) ? mesa : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var a = Path.Combine(pasta, "diagnostico_ittokkiboost_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".txt");
                File.WriteAllText(a, relatorio, new UTF8Encoding(true));
                aviso.ForeColor = Cor.Verde; aviso.Text = "Salvo na Área de Trabalho: " + Path.GetFileName(a);
            }
            catch (Exception e) { aviso.ForeColor = Cor.Aviso; aviso.Text = "Não deu para salvar: " + e.Message; }
        }

        string Enviar()
        {
            try
            {
                var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var corpo = Encoding.UTF8.GetBytes(js.Serialize(new Dictionary<string, object> {
                    { "app", "diagnostico" }, { "versao", Programa.Versao }, { "codigo", id }, { "nome", vNome }, { "contato", vContato }, { "jogo", vJogo }, { "queixa", vQueixa },
                    { "autorizado", true }, { "maior_ou_responsavel", true }, { "aviso", "2026-12-17" }, { "autorizado_em", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") },
                    { "relatorio", Convert.ToBase64String(new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(relatorio)).ToArray()) }, { "dados", dados } }));
                var r = (HttpWebRequest)WebRequest.Create(Programa.Base + "/api/diagnostico");
                r.Method = "POST"; r.ContentType = "application/json; charset=utf-8"; r.Timeout = 45000; r.UserAgent = "DiagnosticoIttokkiboost/" + Programa.Versao; r.ContentLength = corpo.Length;
                using (var s = r.GetRequestStream()) s.Write(corpo, 0, corpo.Length);
                using (var x = (HttpWebResponse)r.GetResponse()) return (int)x.StatusCode < 300 ? null : "O envio não foi concluído. Salve no PC e mande pelo WhatsApp.";
            }
            catch (WebException e)
            {
                var h = e.Response as HttpWebResponse;
                if (h != null && (int)h.StatusCode == 429) return "Muitos envios seguidos. Espere alguns minutos e tente de novo.";
                return h == null ? "Sem conexão com o site. Confira a internet, ou salve no PC e mande pelo WhatsApp." : "O site não aceitou o envio. Salve no PC e mande pelo WhatsApp.";
            }
            catch (Exception) { return "O envio não foi concluído. Salve no PC e mande pelo WhatsApp."; }
        }

        void Enviado()
        {
            Nova();
            Rotulo("Diagnóstico enviado", 14, 22, Cor.Verde, true);
            Rotulo("Código: " + id, 72, 13, null, true);
            Rotulo("A resposta vai para " + vContato + ". Se quiser apagar o que enviou, é só chamar e informar esse código.", 114, 11, Cor.Suave);
            Rotulo("Nada foi instalado. Para remover o aplicativo, basta apagar o arquivo que você baixou.", 176, 11, Cor.Suave);
            var aviso = Rotulo("", 396, 10, Cor.Verde, false, L, W, 40);
            Acao("Fechar", true, L, 330, 160, (s, e) => Close());
            Acao("Salvar uma cópia", false, L + 176, 330, 200, (s, e) => Salvar(aviso));
            Mostrar();
        }

        void Falhou(string msg)
        {
            Nova();
            Rotulo("Não deu para terminar", 14, 22, Cor.Aviso, true);
            Rotulo("O diagnóstico parou antes do fim. Nada foi alterado no seu PC.", 72, 11, Cor.Suave); Rotulo(msg, 110, 10, Cor.Suave);
            Acao("Tentar de novo", true, L, 330, 220, (s, e) => Rodando()); Mostrar();
        }
    }
}
