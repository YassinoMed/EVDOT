// Thème clair/sombre persisté, avec suivi de la préférence système.
(function () {
  'use strict';

  var CLE = 'medialib-theme';
  var racine = document.documentElement;

  function prefereSombre() {
    return window.matchMedia
      && window.matchMedia('(prefers-color-scheme: dark)').matches;
  }

  function appliquer(sombre) {
    racine.setAttribute('data-theme', sombre ? 'dark' : 'light');
    racine.style.colorScheme = sombre ? 'dark' : 'light';
  }

  function estSombre() {
    var sauvegarde = null;
    try {
      sauvegarde = window.localStorage.getItem(CLE);
    } catch (erreur) {
      sauvegarde = null;
    }

    if (sauvegarde === 'dark') {
      return true;
    }

    if (sauvegarde === 'light') {
      return false;
    }

    return prefereSombre();
  }

  window.mediaLibTheme = {
    init: function () {
      appliquer(estSombre());
    },
    estSombre: function () {
      return estSombre();
    },
    definir: function (sombre) {
      try {
        window.localStorage.setItem(CLE, sombre ? 'dark' : 'light');
      } catch (erreur) {
        // Stockage indisponible : la préférence reste valable pour la session.
      }

      appliquer(sombre);
    },
  };

  appliquer(estSombre());
})();
