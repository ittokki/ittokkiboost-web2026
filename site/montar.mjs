// node montar.mjs <worker.js publicado>  ->  gera worker.js com a novidade
import fs from 'fs'; import { aplicar } from './aplicar.mjs';
fs.writeFileSync(new URL('./worker.js', import.meta.url), aplicar(fs.readFileSync(process.argv[2], 'utf8')).replace(/\n\/\/# sourceMappingURL=.*\n?$/, '\n'));
