const EXE = 'Diagnostico-ITTOKKIBOOST.exe';
const MAX = 1500000;
const DIA = 86400;
const esc = s => String(s == null ? '' : s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const txt = (v, n) => String(v == null ? '' : v).replace(/[\u0000-\u001f\u007f]+/g, ' ').trim().slice(0, n);
const json = (o, s = 200) => new Response(JSON.stringify(o), { status: s, headers: { 'content-type': 'application/json; charset=utf-8', 'cache-control': 'no-store' } });

const CAB = {
  'content-type': 'text/html; charset=utf-8', 'cache-control': 'public, max-age=300', 'x-content-type-options': 'nosniff',
  'referrer-policy': 'strict-origin-when-cross-origin', 'x-frame-options': 'DENY'
};

const CSS = `
:root{--bg:#08090d;--bg2:#0d0f15;--card:#11141c;--line:#232836;--text:#e9ecf2;--muted:#a3aabb;--acc:#39ff88;--warn:#ffb13c;--mono:'JetBrains Mono',ui-monospace,monospace}
*{box-sizing:border-box;margin:0;padding:0}html{scroll-behavior:smooth}
body{background:var(--bg);color:var(--text);font-family:'Space Grotesk',system-ui,sans-serif;line-height:1.6;-webkit-font-smoothing:antialiased}
a{color:inherit}.wrap{max-width:1080px;margin:0 auto;padding:0 24px}
.topo{border-bottom:1px solid var(--line)}.topo .wrap{display:flex;align-items:center;justify-content:space-between;height:72px}
.topo img{height:52px;display:block}.topo a.volta{color:var(--muted);text-decoration:none;font-size:15px;padding:12px 0}.topo a.volta:hover{color:var(--acc)}
h1,h2{line-height:1.12;letter-spacing:-.02em;text-wrap:balance}h1{font-size:clamp(36px,6vw,60px);max-width:15ch}h2{font-size:clamp(26px,3.6vw,36px);margin-bottom:24px}
.lead{color:var(--muted);font-size:19px;max-width:56ch;margin-top:20px}
.abre{padding-top:72px;padding-bottom:64px;display:grid;grid-template-columns:1.15fr 1fr;gap:56px;align-items:center}
.btn{display:inline-flex;align-items:center;justify-content:center;min-height:52px;padding:14px 28px;border-radius:12px;background:var(--acc);color:#04140b;font-weight:700;font-size:17px;text-decoration:none;transition:box-shadow .2s}
.btn:hover{box-shadow:0 10px 40px -8px rgba(57,255,136,.55)}a:focus-visible,summary:focus-visible{outline:2px solid var(--acc);outline-offset:4px;border-radius:6px}
.baixa{margin-top:34px}.dados{color:var(--muted);font-size:14.5px;margin-top:14px}.cel{display:none;color:var(--warn);font-size:15px;margin-top:14px}
.janela{border:1px solid var(--line);border-radius:16px;background:var(--card);padding:30px;box-shadow:0 40px 80px -30px #000}
.janela b{display:block;font-size:22px;margin-bottom:6px}.janela .p{color:var(--muted);font-size:15px;min-height:24px}.trilho{height:12px;border-radius:9px;background:var(--line);overflow:hidden;margin:18px 0 10px}
.trilho i{display:block;height:100%;width:72%;border-radius:9px;background:var(--acc)}.janela .pc{color:var(--acc);font-weight:700;font-size:15px}
.janela ul{list-style:none;margin-top:20px;border-top:1px solid var(--line);padding-top:16px;display:grid;gap:8px;font-size:15px;color:var(--muted)}.janela li{display:flex;justify-content:space-between;gap:16px}.janela li span:last-child{color:var(--text)}
.ex{font-size:13px;color:var(--muted);margin-top:12px}
section{padding:64px 0;border-top:1px solid var(--line)}ol.passos{list-style:none;counter-reset:p;display:grid;gap:22px;max-width:720px}
ol.passos li{counter-increment:p;display:grid;grid-template-columns:44px 1fr;gap:16px}ol.passos li::before{content:counter(p);width:40px;height:40px;border:1px solid var(--acc);border-radius:50%;display:grid;place-items:center;color:var(--acc);font-weight:700}
ol.passos b{display:block;font-size:18px}ol.passos span{color:var(--muted)}
.duas{display:grid;grid-template-columns:1fr 1fr;gap:56px}.duas ul{list-style:none;display:grid;gap:12px;color:#c4cad6}.duas li{padding-left:20px;position:relative}.duas li::before{content:"";position:absolute;left:0;top:11px;width:7px;height:7px;border-radius:2px;background:var(--acc)}
.duas .nao li::before{background:#ff5a5a}h3{font-size:20px;margin-bottom:16px}
.aviso p{max-width:68ch;color:var(--muted)}.aviso p+p{margin-top:14px}.aviso strong{color:var(--text)}code{font-family:var(--mono);font-size:13px;word-break:break-all;color:var(--text)}
.texto{max-width:720px;padding:56px 0 80px;margin:0 auto}.texto h1{font-size:clamp(32px,5vw,46px);max-width:none}.texto h2{font-size:23px;margin:38px 0 10px}.texto p,.texto li{color:#c4cad6;font-size:17px}.texto ul{padding-left:22px;display:grid;gap:6px;margin-top:10px}.texto p+p{margin-top:12px}.texto a,.aviso a{color:var(--acc)}
footer{border-top:1px solid var(--line);padding:32px 0;color:var(--muted);font-size:15px}footer .wrap{display:flex;gap:24px;flex-wrap:wrap;justify-content:space-between}footer a{color:var(--muted);padding:6px 0}footer a:hover{color:var(--acc)}
@media(max-width:860px){.abre,.duas{grid-template-columns:1fr;gap:40px}.abre{padding-top:48px;padding-bottom:48px}section{padding:48px 0}}
@media(max-width:520px){.btn{width:100%}}
@media(prefers-reduced-motion:reduce){*{transition:none!important;scroll-behavior:auto!important}}`;

const pagina = (titulo, desc, corpo, indexar) => `<!DOCTYPE html><html lang="pt-BR"><head><meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>${titulo}</title><meta name="description" content="${desc}">${indexar ? '' : '<meta name="robots" content="noindex">'}
<meta property="og:title" content="${titulo}"><meta property="og:description" content="${desc}"><meta property="og:image" content="https://ittokkiboost.srnunes71.workers.dev/img/og.jpg"><meta name="theme-color" content="#08090d">
<link rel="icon" type="image/svg+xml" href="/img/favicon.svg"><link rel="preconnect" href="https://fonts.googleapis.com"><link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
<link href="https://fonts.googleapis.com/css2?family=Space+Grotesk:wght@400;500;700&family=JetBrains+Mono:wght@400&display=swap" rel="stylesheet"><style>${CSS}</style></head><body>
<div class="topo"><div class="wrap"><a href="/" aria-label="ittokki boost, início"><img src="/img/logo.svg" alt="ittokki boost"></a><a class="volta" href="/">Voltar ao site</a></div></div>
${corpo}
<footer><div class="wrap"><span>© 2026 ITTOKKI BOOST</span><span><a href="/privacidade">Aviso de privacidade</a></span><span><a href="https://wa.me/555195376142" target="_blank" rel="noopener">WhatsApp: (51) 9537-6142</a></span></div></footer></body></html>`;

const download = (info, pub) => pagina('Diagnóstico grátis do seu PC | ITTOKKI BOOST', 'Baixe o aplicativo, veja onde o seu PC perde desempenho e fale com a ITTOKKI BOOST. Só leitura, nada é alterado.', `
<main><div class="wrap abre"><div><h1>Descubra o que trava o seu PC.</h1>
<p class="lead">Um aplicativo que lê o seu PC em poucos minutos e já mostra ajustes técnicos na hora. Se você autorizar, o relatório completo vai para a gente analisar com você.</p>
<div class="baixa"><a class="btn" href="/baixar/${EXE}">Baixar o diagnóstico grátis</a>
<p class="dados">Windows 10 e 11 · ${Math.ceil((info.tamanho || 0) / 1024)} KB · versão ${esc(info.versao)} · sem instalação</p>
<p class="cel" id="cel">Você está no celular. Abra esta página no PC que vai ser analisado.</p></div></div>
<div class="janela" aria-hidden="true"><b>Lendo o seu PC</b><div class="p">Placa de vídeo, driver e tela</div><div class="trilho"><i></i></div><div class="pc">72%</div>
<ul><li><span>Processador</span><span>conferido</span></li><li><span>Memória</span><span>conferida</span></li><li><span>Placa de vídeo</span><span>conferindo</span></li></ul><p class="ex">Imagem do aplicativo. O seu resultado aparece nele, depois de rodar.</p></div></div>
<section><div class="wrap"><h2>Como funciona</h2><ol class="passos">
<li><div><b>Baixe e abra no PC</b><span>Feche os jogos antes. O Windows pede permissão de administrador, necessária para ler BIOS, TPM e energia.</span></div></li>
<li><div><b>Espere alguns minutos</b><span>Se quiser, faça também o teste com o jogo aberto, que leva mais 3 minutos.</span></div></li>
<li><div><b>Veja o que ele encontrou</b><span>O aplicativo mostra alguns ajustes técnicos do seu PC e quantos pontos mais ele achou.</span></div></li>
<li><div><b>Envie e pegue a sua chave</b><span>Nada sai do seu PC sem você autorizar. Mande a chave no WhatsApp ou Instagram e a gente olha o seu caso.</span></div></li></ol></div></section>
<section><div class="wrap duas"><div><h3>O que ele lê</h3><ul><li>Processador, memória, placa de vídeo, discos, placa-mãe e monitor</li><li>Mais de 120 ajustes do Windows, comparados com o padrão</li><li>Plano de energia completo, latência e interrupções</li><li>Serviços, tarefas, drivers e o que abre junto com o Windows</li><li>Jogos instalados e a configuração gráfica deles</li><li>Rede, ping, erros e travamentos dos últimos 14 dias</li></ul></div>
<div class="nao"><h3>O que ele não faz</h3><ul><li>Não muda, não instala e não apaga nada</li><li>Não lê senhas, arquivos pessoais, conversas nem navegador</li><li>Não toca nos arquivos do jogo nem no anti-cheat</li><li>Não fica rodando depois que você fecha</li></ul></div></div></section>
<section><div class="wrap aviso"><h2>O Windows mostrou um aviso?</h2>
<p>É esperado. O aplicativo é novo e ainda não tem assinatura digital paga, então o SmartScreen pode dizer que não reconhece o editor. <strong>Só siga em frente se você baixou por este site.</strong> Nesse caso, clique em Mais informações e em Executar assim mesmo.</p>
<p>Para conferir se o arquivo é o original, compare o SHA-256:<br><code>${esc(info.sha256)}</code></p></div></section></main>
<script>if(/Android|iPhone|iPad|Mobile/i.test(navigator.userAgent))document.getElementById('cel').style.display='block'</script>`, pub);

const PRIVACIDADE = pagina('Aviso de privacidade | ITTOKKI BOOST', 'O que o diagnóstico coleta, para que serve, por quanto tempo fica guardado e como pedir para apagar.', `
<main class="wrap"><div class="texto"><h1>Aviso de privacidade</h1><p style="margin-top:16px">Vale para o aplicativo Diagnóstico ITTOKKIBOOST. Atualizado em 17 de dezembro de 2026.</p>
<h2>Quem cuida dos seus dados</h2><p>A ITTOKKI BOOST, serviço de otimização de PC. Contato: WhatsApp (51) 9537-6142 ou Instagram <a href="https://www.instagram.com/ittokkiboost/" target="_blank" rel="noopener">@ittokkiboost</a>.</p>
<h2>O que é enviado</h2><p>Só o que você autorizar na última tela do aplicativo:</p><ul><li>o relatório técnico: peças, versão do Windows, drivers, configurações, plano de energia, serviços, tarefas, programas e jogos instalados, configuração gráfica de jogos, itens de inicialização, erros dos últimos 14 dias e teste de rede;</li><li>o nome ou apelido, o contato, o jogo e a queixa que você escrever.</li></ul>
<p>Antes de mostrar o relatório, o aplicativo troca por marcadores o nome de usuário, o nome do PC, o código da conta, e-mails e o endereço do roteador. O relatório completo é técnico e não aparece no aplicativo: lá você vê um resumo e a lista do que vai no envio. Se quiser uma cópia, peça informando a sua chave. Se não autorizar, nada é enviado.</p>
<h2>Para que serve</h2><p>Para analisar o seu PC e responder você. Seus dados não são vendidos nem usados em anúncios. A base é o seu consentimento, e recusar não impede você de usar o aplicativo e ver o resumo.</p><p>Se você marcar a opção separada, os dados técnicos, sem o seu nome, contato e chave, também podem ser usados para melhorar os diagnósticos e criar programas da ITTOKKI BOOST, inclusive com inteligência artificial. Essa opção não é obrigatória e não muda o atendimento.</p>
<h2>Quem mais tem acesso</h2><p>Fornecedores que fazem o serviço funcionar: Cloudflare (site), Resend (entrega do e-mail), Google (caixa de e-mail) e ferramentas de terceiros usadas na análise técnica do relatório. Alguns ficam fora do Brasil.</p>
<h2>Por quanto tempo</h2><p>Até 90 dias depois do envio, ou menos se você pedir para apagar. Se você contratar o serviço, o relatório fica guardado enquanto durar o atendimento. Os dados técnicos sem identificação, quando você permitiu esse uso, podem ficar por mais tempo.</p>
<h2>Seus direitos</h2><p>Você pode pedir acesso, correção ou exclusão e retirar a autorização quando quiser. Mande a chave que aparece no fim do envio para o nosso WhatsApp ou Instagram. Você também pode recorrer à Autoridade Nacional de Proteção de Dados (ANPD).</p>
<h2>Menores de 18 anos</h2><p>Peça para um responsável ler este aviso e autorizar o envio junto com você.</p></div></main>`, true);

async function enviarEmail(env, p) {
  if (!env.RESEND_API_KEY || !env.EMAIL_DESTINO) return false;
  let ficha = [], achados = [];
  try { const d = JSON.parse(p.dados); if (Array.isArray(d.ficha)) ficha = d.ficha.filter(Array.isArray).slice(0, 40); if (Array.isArray(d.achados)) achados = d.achados.filter(Array.isArray).slice(0, 40).map(x => ['[' + txt(x[0], 12) + '] ' + txt(x[1], 80), txt(x[2], 300)]); } catch {}
  const pc = n => { const f = ficha.find(x => x[0] === n); return f ? txt(f[1], 60).split(' | ')[0] : ''; };
  const linha = (a, b) => `<tr><td style="padding:7px 14px 7px 0;color:#5d6476;vertical-align:top;white-space:nowrap">${esc(a)}</td><td style="padding:7px 0;color:#11141c">${esc(b)}</td></tr>`;
  const base = [['Nome', p.nome], ['Contato', p.contato], ['Jogo', p.jogo], ['Queixa', p.queixa || 'não informou'], ['Chave', p.codigo], ['Pode usar para melhorar o programa', p.melhorar ? 'Sim' : 'Não'], ['Recebido em', p.recebido], ['Autorizado em', p.autorizado_em]];
  const nome = 'diagnostico_' + p.codigo;
  const corpo = {
    from: 'Diagnóstico ITTOKKIBOOST <onboarding@resend.dev>', to: [env.EMAIL_DESTINO],
    subject: txt('Diagnóstico ' + p.codigo + ': ' + p.nome + (pc('Placa de vídeo') ? ' | ' + pc('Placa de vídeo') : '') + (p.jogo ? ' | ' + p.jogo : ''), 180),
    html: `<div style="font-family:Arial,sans-serif;font-size:15px;max-width:680px"><h2 style="margin:0 0 12px">Novo diagnóstico</h2><table style="border-collapse:collapse">${base.map(x => linha(x[0], x[1])).join('')}</table><h3 style="margin:24px 0 8px">O PC</h3><table style="border-collapse:collapse">${ficha.map(x => linha(txt(x[0], 60), txt(x[1], 300))).join('')}</table>${achados.length ? `<h3 style="margin:24px 0 8px">O que foi encontrado</h3>${achados.map(x => `<p style="margin:0 0 10px;color:#11141c"><b>${esc(x[0])}</b><br>${esc(x[1])}</p>`).join('')}` : ''}<p style="color:#5d6476;margin-top:20px">O relatório completo e os dados estão nos anexos.</p></div>`,
    text: base.concat(ficha, achados).map(x => txt(x[0], 60) + ': ' + txt(x[1], 300)).join('\n'),
    attachments: [{ filename: nome + '.txt', content: p.relatorio }, { filename: nome + '.json', content: b64(p.dados) }]
  };
  const r = await fetch('https://api.resend.com/emails', { method: 'POST', headers: { authorization: 'Bearer ' + env.RESEND_API_KEY, 'content-type': 'application/json', 'idempotency-key': p.codigo + '-' + p.recebido.replace(/\D/g, '') }, body: JSON.stringify(corpo) });
  if (!r.ok) { console.log('email', r.status, (await r.text()).slice(0, 300)); return false; }
  return true;
}

function b64(s) { const u = new TextEncoder().encode(s); let o = ''; for (let i = 0; i < u.length; i += 8190) o += btoa(String.fromCharCode.apply(null, u.subarray(i, i + 8190))); return o; }

async function tentar(env, chave, p) { try { if (await enviarEmail(env, p)) { await env.KV.delete(chave); return true; } } catch (e) { console.log('falha', String(e).slice(0, 200)); } return false; }

async function receber(q, env, ctx) {
  if (q.method !== 'POST') return json({ ok: false }, 405);
  if (Number(q.headers.get('content-length') || 0) > MAX) return json({ ok: false, erro: 'grande' }, 413);
  if (env.LIMITE) { const { success } = await env.LIMITE.limit({ key: q.headers.get('cf-connecting-ip') || 'x' }); if (!success) return json({ ok: false, erro: 'limite' }, 429); }
  const t = await q.text(); if (t.length > MAX) return json({ ok: false, erro: 'grande' }, 413);
  let d; try { d = JSON.parse(t); } catch { return json({ ok: false, erro: 'formato' }, 400); }
  if (!d || d.app !== 'diagnostico' || d.autorizado !== true || d.maior_ou_responsavel !== true) return json({ ok: false, erro: 'autorizacao' }, 400);
  const p = { codigo: txt(d.codigo, 8).toUpperCase(), nome: txt(d.nome, 60), contato: txt(d.contato, 80), jogo: txt(d.jogo, 60), queixa: txt(d.queixa, 300), versao: txt(d.versao, 12), aviso: txt(d.aviso, 12), melhorar: d.melhorar === true, autorizado_em: txt(d.autorizado_em, 24), recebido: new Date().toISOString(), relatorio: d.relatorio, dados: d.dados };
  if (!/^[0-9A-F]{8}$/.test(p.codigo) || !p.nome || p.contato.length < 4 || typeof p.relatorio !== 'string' || typeof p.dados !== 'string' || p.relatorio.length < 500 || !/^[A-Za-z0-9+/=]+$/.test(p.relatorio)) return json({ ok: false, erro: 'dados' }, 400);
  const chave = 'fila:' + p.recebido + ':' + p.codigo;
  await env.KV.put(chave, JSON.stringify(p), { expirationTtl: 30 * DIA });
  ctx.waitUntil(tentar(env, chave, p));
  return json({ ok: true, codigo: p.codigo });
}

export const liberado = env => env.LIBERADO === '1';

export async function diagnostico(q, env, ctx) {
  const u = new URL(q.url), c = u.pathname.replace(/\/+$/, '') || '/';
  if (c === '/api/diagnostico') return receber(q, env, ctx);
  if (q.method === 'GET' && (c === '/diagnostico' || (c === '/' && Math.random() < 0.2))) ctx.waitUntil(reenviar(env).catch(() => {}));
  if (c === '/diagnostico') { const info = (await env.KV.get('app:info', 'json')) || {}; return new Response(download(info, liberado(env)), { headers: CAB }); }
  if (c === '/privacidade') return new Response(PRIVACIDADE, { headers: CAB });
  if (c === '/baixar/' + EXE || c === '/baixar') {
    const b = await env.KV.get('app:exe', 'stream'); if (!b) return new Response('Arquivo indisponível', { status: 503 });
    return new Response(b, { headers: { 'content-type': 'application/vnd.microsoft.portable-executable', 'content-disposition': 'attachment; filename="' + EXE + '"', 'cache-control': 'no-cache', 'x-content-type-options': 'nosniff' } });
  }
  return null;
}

export async function reenviar(env) {
  if (!env.RESEND_API_KEY) return;
  const l = await env.KV.list({ prefix: 'fila:', limit: 10 });
  for (const k of l.keys) { const p = await env.KV.get(k.name, 'json'); if (p && !(await tentar(env, k.name, p))) break; }
}
