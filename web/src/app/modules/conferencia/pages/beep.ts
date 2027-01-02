let context: AudioContext | undefined;

/** Dois tons graves: algo precisa de atenção. Sem som disponível, fica só o aviso na tela. */
export function beep(): void {
  try {
    context ??= new AudioContext();
    void context.resume();
    for (const start of [0, 0.22]) {
      const oscillator = context.createOscillator();
      const gain = context.createGain();
      oscillator.frequency.value = 220;
      oscillator.type = 'square';
      gain.gain.value = 0.15;
      oscillator.connect(gain).connect(context.destination);
      oscillator.start(context.currentTime + start);
      oscillator.stop(context.currentTime + start + 0.16);
    }
  } catch {
    // Navegador sem áudio.
  }
}
