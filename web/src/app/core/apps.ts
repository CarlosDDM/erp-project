/**
 * Os dois serviços, no mesmo site. Cada um é uma aplicação separada: passar de um para o outro carrega a
 * página de novo, e um pode estar parado enquanto o outro funciona.
 */
export const APPS = {
  pdv: {
    name: 'PDV',
    url: '/pdv/',
    status: '/pdv/api/status',
    stillWorks: 'O Gerencial continua funcionando.',
  },
  gerencial: {
    name: 'Gerencial',
    url: '/gerencial/inicio',
    status: '/gerencial/api/status',
    stillWorks: 'O PDV continua vendendo normalmente.',
  },
};

export type OtherApp = keyof typeof APPS;

/** O serviço respondeu? Endereço de um serviço parado devolve erro, e não o "Healthy" esperado. */
export async function isUp(app: OtherApp): Promise<boolean> {
  try {
    const response = await fetch(APPS[app].status, {
      cache: 'no-store',
      signal: AbortSignal.timeout(5000),
    });
    return response.ok && (await response.text()) === 'Healthy';
  } catch {
    return false;
  }
}
