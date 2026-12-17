using System; using System.IO; using System.Text; using System.Threading; using System.Web.Script.Serialization;
namespace Ittokkiboost {
  static class Programa { public const string Versao = "teste"; }
  static class T { static void Main(string[] a) {
    Console.OutputEncoding = Encoding.UTF8; var l = new Leitura(null); var t = DateTime.Now; l.Passo += (i, n, s) => { Console.WriteLine(i + "/" + n + " " + s + "  " + (int)(DateTime.Now - t).TotalSeconds + "s"); };
    l.Rodar(); l.TesteJogo(25, n => { }, CancellationToken.None);
    File.WriteAllText("relatorio.txt", l.Limpar(l.Relatorio.ToString()), new UTF8Encoding(true));
    File.WriteAllText("dados.json", l.Limpar(new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(l.Dados)));
    Console.WriteLine("erros: " + l.Erros);
  } }
}
