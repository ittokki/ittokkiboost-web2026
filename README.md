# ITTOKKIBOOST: site e diagnóstico

- `app/`: código do aplicativo de diagnóstico para Windows (C#, .NET Framework 4.7.2 ou mais novo, já vem no Windows 10 e 11).
- `site/`: Worker do site. `worker.js` é a página principal, `diagnostico.js` tem o download, o aviso de privacidade e o recebimento.
- `montar.sh`: compila o aplicativo e os testes.

O aplicativo publicado fica no KV do Cloudflare, nas chaves `app:exe` e `app:info`.
