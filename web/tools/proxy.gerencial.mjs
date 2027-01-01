// O endereço de sempre (4200) atende as duas telas: o que é do PDV é passado ao servidor dele.
import apis from './proxy.pdv.mjs';

export default {
  ...apis,
  '/pdv': {
    target: `http://localhost:${process.env.PDV_WEB_PORT ?? 4201}`,
    secure: false,
    ws: true,
  },
};
