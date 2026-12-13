// Assistant — défilement du fil de conversation.
// Amélioration progressive : tout échec JS laisse la page pleinement utilisable.

const MARGE_BAS = 96;      // px : tolérance « l'utilisateur est en bas du fil »
const SEUIL_BOUTON = 160;  // px : hauteur de défilement avant d'afficher le bouton

function preferReducedMotion() {
  return !!(
    window.matchMedia
    && window.matchMedia('(prefers-reduced-motion: reduce)').matches
  );
}

function estProcheDuBas(element) {
  return element.scrollHeight - element.scrollTop - element.clientHeight <= MARGE_BAS;
}

/**
 * Suit la position de l'utilisateur dans le fil : mémorise s'il est « en bas »
 * et affiche/masque le bouton de retour en bas. 100 % natif : aucun aller-retour
 * avec le circuit Blazor pendant le défilement.
 */
export function initFilScroll(element, bouton) {
  if (!element || element.dataset.assistantFil === '1') {
    return;
  }

  element.dataset.assistantFil = '1';
  element.__assistantEnBas = true;

  const maj = () => {
    element.__assistantEnBas = estProcheDuBas(element);
    if (!bouton) {
      return;
    }

    const defile = element.scrollHeight > element.clientHeight + SEUIL_BOUTON;
    bouton.classList.toggle('is-visible', defile && !element.__assistantEnBas);
  };

  element.__assistantMajScroll = maj;
  element.addEventListener('scroll', maj, { passive: true });

  const observateur = new ResizeObserver(maj);
  observateur.observe(element);
  element.__assistantObservateur = observateur;

  maj();
}

export function disposeFilScroll(element) {
  if (!element) {
    return;
  }

  if (element.__assistantMajScroll) {
    element.removeEventListener('scroll', element.__assistantMajScroll);
    delete element.__assistantMajScroll;
  }

  if (element.__assistantObservateur) {
    element.__assistantObservateur.disconnect();
    delete element.__assistantObservateur;
  }

  delete element.dataset.assistantFil;
  delete element.__assistantEnBas;
}

/**
 * Fait défiler le fil vers le dernier message.
 * - `forcer` : ignore la position de lecture (nouvelle conversation, envoi de l'utilisateur).
 * - Sinon, ne dérange pas un utilisateur remonté dans l'historique.
 * Double requestAnimationFrame : garantit une hauteur de layout à jour.
 */
export function scrollToEnd(element, forcer = false) {
  if (!element) {
    return;
  }

  if (!forcer && element.__assistantEnBas === false) {
    return;
  }

  const defiler = () => {
    element.scrollTo({
      top: element.scrollHeight,
      behavior: preferReducedMotion() ? 'instant' : 'smooth',
    });
    element.__assistantEnBas = true;
  };

  requestAnimationFrame(() => requestAnimationFrame(defiler));
}

/**
 * Branche la touche Entrée (sans Maj) du champ de saisie sur la soumission Blazor.
 * Idempotent : un marqueur dataset évite de doubler l'écouteur après réhydratation.
 */
export function initQuestionInput(element, dotNetRef) {
  if (!element || element.dataset.assistantInput === '1') {
    return;
  }

  element.dataset.assistantInput = '1';
  const handler = (event) => {
    if (event.key !== 'Enter' || event.shiftKey || event.isComposing) {
      return;
    }

    event.preventDefault();
    dotNetRef.invokeMethodAsync('SoumettreDepuisClavier');
  };

  element.addEventListener('keydown', handler);
  element.assistantKeydownHandler = handler;
}

export function disposeQuestionInput(element) {
  if (!element || !element.assistantKeydownHandler) {
    return;
  }

  element.removeEventListener('keydown', element.assistantKeydownHandler);
  delete element.assistantKeydownHandler;
  delete element.dataset.assistantInput;
}
