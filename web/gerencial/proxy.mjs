// Em desenvolvimento, as chamadas da tela do Gerencial vão para a API dele.
export default {
  '/api': { target: `http://localhost:${process.env.GERENCIAL_API_PORT ?? 5121}`, secure: false },
};
