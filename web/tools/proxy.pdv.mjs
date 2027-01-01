// Em desenvolvimento, cada chamada vai para a API do serviço dela.
const api = (port) => ({ target: `http://localhost:${port}`, secure: false });

export default {
  '/gerencial/api': api(process.env.GERENCIAL_API_PORT ?? 5121),
  '/pdv/api': api(process.env.PDV_API_PORT ?? 5122),
};
