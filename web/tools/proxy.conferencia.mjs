// Em desenvolvimento, as chamadas da tela da Conferência vão para a API dela.
export default {
  '/api': { target: `http://localhost:${process.env.CONFERENCIA_API_PORT ?? 5123}`, secure: false },
};
