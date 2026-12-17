// aplica a novidade do diagnóstico no worker.js do site
export function aplicar(src) {
  const troca = (a, b) => { const n = src.split(a).length - 1; if (n !== 1) throw new Error(n + ' ocorrencias de: ' + a.slice(0, 60)); src = src.replace(a, () => b); };
  troca('var __defProp', "import { diagnostico, liberado } from './diagnostico.js';\nvar __defProp");
  troca('      <a href="#sobre">Sobre</a>', '      <!--D--><a href="/diagnostico" class="acc">Diagnóstico grátis</a><!--/D-->\n      <a href="#sobre">Sobre</a>');
  // topo da página: o diagnóstico vira o botão principal
  troca('\n      <div class="hero-ctas">\n        <a class="btn btn-acc" data-wa="Ol\\xE1! Quero avaliar meu setup com a ITTOKKI BOOST." href="#"><svg><use href="#i-wa"/></svg>Falar no WhatsApp</a>\n        <a class="btn btn-ghost" href="#metricas">', `
      <div class="hero-ctas">
        <a class="btn btn-ghost" data-wa="Olá! Quero avaliar meu setup com a ITTOKKI BOOST." href="#"><svg><use href="#i-wa"/></svg>Falar no WhatsApp</a>
        <a class="btn btn-ghost" href="#metricas">`);
  troca('<span class="acc">mais.</span></h1>\n', `<span class="acc">mais.</span></h1>
      <!--D--><div class="diag">
        <div><b>Diagnóstico grátis do seu PC</b><p>Um aplicativo mostra onde ele perde desempenho, em poucos minutos. Só lê, não muda nada.</p></div>
        <a class="btn btn-acc" href="/diagnostico">Fazer o diagnóstico</a>
      </div><!--/D-->
`);
  troca('/* TELEMETRY PANEL */', `.hero{padding-top:118px}.diag{margin-top:28px;padding:22px 24px;border:1px solid rgba(57,255,136,.45);border-radius:var(--r);background:linear-gradient(180deg,rgba(57,255,136,.1),rgba(57,255,136,.03));display:grid;gap:18px;justify-items:start;max-width:560px}
.diag b{font-size:21px;line-height:1.25}.diag p{color:#b6bccb;font-size:16px;margin-top:6px}.diag+p.lead{font-size:17px;margin-top:26px}.hero .hero-ctas{margin-top:24px}
@media(max-width:980px){.hero{padding-top:104px}.hero .badge{margin-bottom:18px}}
@media(max-width:520px){.diag{padding:18px}.diag .btn{width:100%;justify-content:center}}
@media(min-width:921px) and (max-width:1120px){.nav-links{gap:18px;font-size:13.5px}}
/* TELEMETRY PANEL */`);
  troca('      <details><summary>Preciso formatar o PC?', '      <!--D--><details><summary>O aplicativo de diagnóstico é seguro?</summary><p>Ele só lê: não muda, não instala e não apaga nada. Ele mostra um resumo e a lista do que vai no envio, e nada é enviado sem a sua autorização. Os detalhes estão no <a href="/privacidade" class="acc">aviso de privacidade</a>.</p></details><!--/D-->\n      <details><summary>Preciso formatar o PC?');
  troca('  async fetch(request) {\n    const url = new URL(request.url);', '  async fetch(request, env, ctx) {\n    const url = new URL(request.url);\n    const novo = await diagnostico(request, env, ctx);\n    if (novo) return novo;');
  troca('    return new Response(HTML, { headers: {', "    return new Response(liberado(env) ? HTML : HTML.replace(/<!--D-->[\\s\\S]*?<!--\\/D-->/g, ''), { headers: {");
  return src;
}
