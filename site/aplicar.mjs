// aplica a novidade do diagnóstico no worker.js do site
export function aplicar(src) {
  const troca = (a, b) => { const n = src.split(a).length - 1; if (n !== 1) throw new Error(n + ' ocorrencias de: ' + a.slice(0, 60)); src = src.replace(a, () => b); };
  troca('var __defProp', "import { diagnostico, reenviar, liberado } from './diagnostico.js';\nvar __defProp");
  troca('      <a href="#sobre">Sobre</a>', '      <!--D--><a href="/diagnostico" class="acc">Diagnóstico grátis</a><!--/D-->\n      <a href="#sobre">Sobre</a>');
  troca('<!-- SOBRE -->', `<!--D--><section id="diagnostico" style="padding-bottom:0">
  <div class="wrap"><div class="cta-box reveal" style="text-align:left;padding:48px;display:grid;gap:28px">
    <div><h2 style="margin:0">Novo: faça o diagnóstico do seu PC de graça.</h2>
    <p class="lead" style="margin:16px 0 0">Baixe o aplicativo, espere cerca de 2 minutos e veja o relatório. Ele só lê, não muda nada. Se você autorizar, a gente analisa e responde.</p></div>
    <div class="hero-ctas" style="margin:0;justify-content:flex-start"><a class="btn btn-acc" href="/diagnostico">Fazer o diagnóstico</a></div>
  </div></div>
</section><!--/D-->

<!-- SOBRE -->`);
  troca('      <details><summary>Preciso formatar o PC?', '      <!--D--><details><summary>O aplicativo de diagnóstico é seguro?</summary><p>Ele só lê: não muda, não instala e não apaga nada. Você vê o relatório antes, e nada é enviado sem a sua autorização. Os detalhes estão no <a href="/privacidade" class="acc">aviso de privacidade</a>.</p></details><!--/D-->\n      <details><summary>Preciso formatar o PC?');
  troca('  async fetch(request) {\n    const url = new URL(request.url);', '  async scheduled(ev, env, ctx) { ctx.waitUntil(reenviar(env)); },\n  async fetch(request, env, ctx) {\n    const url = new URL(request.url);\n    const novo = await diagnostico(request, env, ctx);\n    if (novo) return novo;');
  troca('    return new Response(HTML, { headers: {', "    return new Response(liberado(env) ? HTML : HTML.replace(/<!--D-->[\\s\\S]*?<!--\\/D-->/g, ''), { headers: {");
  return src;
}
