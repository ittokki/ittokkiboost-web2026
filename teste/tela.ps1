$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
$h = [System.Net.HttpListener]::new(); $h.Prefixes.Add('http://127.0.0.1:8799/'); $h.Start()
$rec = $h.GetContextAsync()
function Foto($n) { $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $i = New-Object System.Drawing.Bitmap $b.Width, $b.Height; $g = [System.Drawing.Graphics]::FromImage($i); $g.CopyFromScreen(0, 0, 0, 0, $i.Size); $i.Save("$PWD\tela$n.png"); $g.Dispose() }
$A = [System.Windows.Automation.AutomationElement]; $S = [System.Windows.Automation.TreeScope]
function Achar($nome, $seg = 20) {
  $f = (Get-Date).AddSeconds($seg)
  while ((Get-Date) -lt $f) {
    $w = $A::RootElement.FindFirst($S::Children, [System.Windows.Automation.PropertyCondition]::new($A::ProcessIdProperty, $p.Id))
    if ($w) { $e = $w.FindFirst($S::Descendants, [System.Windows.Automation.PropertyCondition]::new($A::NameProperty, $nome)); if ($e) { return $e } }
    Start-Sleep -Milliseconds 700
  }
  Foto 'erro'; throw "nao achei: $nome"
}
function Clicar($n, $s = 20) { (Achar $n $s).GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 1 }
function Escrever($n, $v) {
  $w = $A::RootElement.FindFirst($S::Children, [System.Windows.Automation.PropertyCondition]::new($A::ProcessIdProperty, $p.Id))
  $c = [System.Windows.Automation.AndCondition]::new([System.Windows.Automation.PropertyCondition]::new($A::NameProperty, $n), [System.Windows.Automation.PropertyCondition]::new($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Edit))
  $w.FindFirst($S::Descendants, $c).GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($v)
}
$p = Start-Process .\teste\tela-teste.exe -PassThru; Start-Sleep 4; Foto 1
Clicar 'Começar'; Start-Sleep 5; Foto 2
$null = Achar 'Pular' 400; Foto 3; Clicar 'Pular'; Foto 4
Escrever 'Nome ou apelido' 'Teste'; Escrever 'Instagram ou WhatsApp para a resposta' '@teste'; Escrever 'Jogo que você mais joga' 'Valorant'
foreach ($n in 'Autorizo o envio deste relatório (peças, configurações do Windows, programas e jogos instalados) e do meu contato para a ITTOKKIBOOST analisar o meu PC e me responder.', 'Tenho 18 anos ou mais, ou um responsável está autorizando comigo.') { (Achar $n).GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle() }
Start-Sleep 1; Foto 5; Clicar 'Autorizar e enviar'
if (-not $rec.Wait(30000)) { Foto 'erro'; throw 'nada recebido' }
$c = $rec.Result; $r = [System.IO.StreamReader]::new($c.Request.InputStream, [Text.Encoding]::UTF8).ReadToEnd(); [IO.File]::WriteAllText("$PWD\recebido.json", $r); $c.Response.StatusCode = 200; $c.Response.Close()
Start-Sleep 2; Foto 6; "recebido: $($r.Length) caracteres"; Stop-Process $p
