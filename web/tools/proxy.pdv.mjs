// Em desenvolvimento, as chamadas da tela do PDV vão para a API dele.
export default {
  '/api': { target: `http://localhost:${process.env.PDV_API_PORT ?? 5122}`, secure: false },
};
