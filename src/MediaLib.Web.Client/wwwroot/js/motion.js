// MediaLib — système de motion cinématique (GSAP + ScrollTrigger + Lenis vendored).
// ADR 0013 : amélioration progressive. La classe `motion-enabled` sur <html> (posée par le
// script inline de <head> quand prefers-reduced-motion: no-preference) masque via CSS les
// éléments [data-hero-item], [data-motion-visual], [data-reveal], [data-reveal-item] et
// .page-header ; ce fichier les révèle. Sans JS, avec reduced-motion, ou si GSAP ne charge
// pas, on retire la classe et le contenu reste visible.
//
// Contrat de markup : data-motion-hero, data-hero-item, data-motion-visual, data-parallax,
// data-parallax-section, data-reveal, data-reveal-group, data-reveal-item, data-magnetic,
// data-motion-shell, data-lenis-prevent, #scroll-progress.
(function () {
  'use strict';

  var racine = document.documentElement;
  var reduceMotion = window.matchMedia
    && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  // GSAP/ScrollTrigger indisponibles (ou mouvement réduit) : on rend tout visible.
  if (reduceMotion || !window.gsap || !window.ScrollTrigger) {
    racine.classList.remove('motion-enabled');
    return;
  }

  var gsap = window.gsap;
  var ScrollTrigger = window.ScrollTrigger;
  gsap.registerPlugin(ScrollTrigger);
  gsap.defaults({ ease: 'power4.out', duration: 0.9 });

  var pointeurFin = window.matchMedia('(pointer: fine)').matches;
  var ctx = null;
  var bound = new WeakSet();
  var shellAnime = false;
  var lenis = null;

  // Lenis reste vivant pendant toute la session : on ne le recrée pas à chaque navigation
  // Blazor. data-lenis-prevent (sidebar) + zones imbriquées explicites gardent le scroll natif.
  if (window.Lenis) {
    lenis = new window.Lenis({
      lerp: 0.09,
      smoothWheel: true,
      wheelMultiplier: 0.9,
      anchors: true,
      prevent: function (node) {
        return !!(node.closest
          && node.closest('[data-lenis-prevent], .table-wrap, .modal-backdrop, .sidebar'));
      },
    });
    lenis.on('scroll', ScrollTrigger.update);
    gsap.ticker.add(function (time) {
      lenis.raf(time * 1000);
    });
    gsap.ticker.lagSmoothing(0);
  }

  function dejaLie(element) {
    if (bound.has(element)) {
      return true;
    }
    bound.add(element);
    return false;
  }

  // Révélation au défilement (une seule fois) pour un élément isolé.
  function reveler(element, delai) {
    if (dejaLie(element)) {
      return false;
    }
    gsap.fromTo(
      element,
      { y: 34, autoAlpha: 0, filter: 'blur(6px)' },
      {
        y: 0,
        autoAlpha: 1,
        filter: 'blur(0px)',
        duration: 0.95,
        ease: 'power4.out',
        delay: delai || 0,
        clearProps: 'transform,filter',
        scrollTrigger: {
          trigger: element,
          start: 'top 86%',
          once: true,
        },
      }
    );
    return true;
  }

  function lierHero() {
    var hero = document.querySelector('[data-motion-hero]');
    if (!hero || dejaLie(hero)) {
      return;
    }

    var items = hero.querySelectorAll('[data-hero-item]');
    if (items.length) {
      Array.prototype.forEach.call(items, function (item) {
        bound.add(item);
      });
      gsap.fromTo(
        items,
        { y: 30, autoAlpha: 0 },
        {
          y: 0,
          autoAlpha: 1,
          duration: 1,
          ease: 'power4.out',
          stagger: 0.09,
          delay: 0.12,
        }
      );
    }

    var visuel = hero.querySelector('[data-motion-visual]');
    if (visuel && !dejaLie(visuel)) {
      gsap.fromTo(
        visuel,
        { scale: 0.92, autoAlpha: 0 },
        { scale: 1, autoAlpha: 1, duration: 1.15, ease: 'power4.out', delay: 0.4 }
      );
    }
  }

  function lierRevelations() {
    var compteur = 0;

    Array.prototype.forEach.call(
      document.querySelectorAll('[data-reveal], .page-header'),
      function (element) {
        if (reveler(element)) {
          compteur += 1;
        }
      }
    );

    Array.prototype.forEach.call(
      document.querySelectorAll('[data-reveal-group]'),
      function (groupe) {
        if (dejaLie(groupe)) {
          return;
        }
        var items = groupe.querySelectorAll('[data-reveal-item]');
        if (!items.length) {
          return;
        }

        compteur += items.length;
        Array.prototype.forEach.call(items, function (item) {
          bound.add(item);
        });

        gsap.fromTo(
          items,
          { y: 36, autoAlpha: 0, filter: 'blur(6px)' },
          {
            y: 0,
            autoAlpha: 1,
            filter: 'blur(0px)',
            duration: 0.95,
            ease: 'power4.out',
            stagger: 0.08,
            clearProps: 'transform,filter',
            scrollTrigger: {
              trigger: groupe,
              start: 'top 86%',
              once: true,
            },
          }
        );
      }
    );

    return compteur;
  }

  // Parallaxe douce : la section [data-parallax-section] entraîne ses couches [data-parallax].
  function lierParallaxes() {
    Array.prototype.forEach.call(
      document.querySelectorAll('[data-parallax-section]'),
      function (section) {
        if (dejaLie(section)) {
          return;
        }
        Array.prototype.forEach.call(
          section.querySelectorAll('[data-parallax]'),
          function (couche) {
            if (dejaLie(couche)) {
              return;
            }
            var vitesse = Number(couche.dataset.parallax || 0.08);
            gsap.to(couche, {
              y: function () {
                return -window.innerHeight * vitesse;
              },
              ease: 'none',
              scrollTrigger: {
                trigger: section,
                start: 'top bottom',
                end: 'bottom top',
                scrub: 1.2,
                invalidateOnRefresh: true,
              },
            });
          }
        );
      }
    );
  }

  // Pile de livres du hero : flottement lent continu.
  function lierFlottants() {
    Array.prototype.forEach.call(
      document.querySelectorAll('.book-stack'),
      function (pile) {
        if (dejaLie(pile)) {
          return;
        }
        Array.prototype.forEach.call(pile.querySelectorAll('.book'), function (livre, index) {
          gsap.to(livre, {
            y: -14,
            duration: 2.4 + index * 0.45,
            ease: 'sine.inOut',
            yoyo: true,
            repeat: -1,
            delay: index * 0.35,
          });
        });
      }
    );
  }

  // Boutons magnétiques (pointeur fin uniquement).
  function lierMagnetiques() {
    if (!pointeurFin) {
      return;
    }
    Array.prototype.forEach.call(
      document.querySelectorAll('[data-magnetic]'),
      function (element) {
        if (dejaLie(element)) {
          return;
        }
        var force = Number(element.dataset.magnetic || 0.22);
        var xTo = gsap.quickTo(element, 'x', { duration: 0.45, ease: 'power3.out' });
        var yTo = gsap.quickTo(element, 'y', { duration: 0.45, ease: 'power3.out' });

        element.addEventListener('pointermove', function (event) {
          var rect = element.getBoundingClientRect();
          xTo((event.clientX - rect.left - rect.width / 2) * force);
          yTo((event.clientY - rect.top - rect.height / 2) * force);
        });

        element.addEventListener('pointerleave', function () {
          xTo(0);
          yTo(0);
        });
      }
    );
  }

  // Coquille (sidebar + topbar) : entrée unique, la coquille n'est pas re-rendue en navigation.
  function lierCoquille() {
    if (shellAnime) {
      return;
    }
    var coquille = document.querySelector('[data-motion-shell]');
    if (!coquille || dejaLie(coquille)) {
      return;
    }
    shellAnime = true;
    gsap.from(coquille.querySelector('.sidebar'), { x: -24, autoAlpha: 0, duration: 0.8, ease: 'power3.out' });
    gsap.from(coquille.querySelector('.topbar'), { y: -14, autoAlpha: 0, duration: 0.7, ease: 'power3.out', delay: 0.08 });
  }

  function init() {
    lierCoquille();
    lierHero();
    var lies = lierRevelations();
    lierParallaxes();
    lierFlottants();
    lierMagnetiques();
    return lies;
  }

  // Barre de progression de lecture, créée une seule fois hors du contexte réversible.
  function lierProgression() {
    var barre = document.getElementById('scroll-progress');
    if (!barre || dejaLie(barre)) {
      return;
    }
    ScrollTrigger.create({
      start: 0,
      end: 'max',
      onUpdate: function (self) {
        gsap.set(barre, { scaleX: self.progress });
      },
    });
  }

  // Ambiance : les halos dérivent très légèrement avec le défilement.
  function lierAmbiance() {
    Array.prototype.forEach.call(
      document.querySelectorAll('.ambient__glow'),
      function (halo, index) {
        if (dejaLie(halo)) {
          return;
        }
        gsap.to(halo, {
          yPercent: index === 0 ? 18 : -14,
          ease: 'none',
          scrollTrigger: {
            trigger: document.body,
            start: 'top top',
            end: 'max',
            scrub: 1.5,
          },
        });
      }
    );
  }

  function demarrer() {
    racine.classList.add('motion-enabled');
    try {
      ctx = gsap.context(function () {
        lierProgression();
        lierAmbiance();
        init();
      });
      ScrollTrigger.refresh();
    } catch (erreur) {
      // Filet de sécurité : si l'init échoue, on rend le contenu visible plutôt que masqué.
      racine.classList.remove('motion-enabled');
      if (ctx) {
        ctx.revert();
        ctx = null;
      }
    }
  }

  function arreter() {
    if (ctx) {
      ctx.revert();
      ctx = null;
    }
    bound = new WeakSet();
  }

  // Navigation améliorée Blazor : on démonte le contexte GSAP avant le swap de page,
  // on le reconstruit après. Lenis, lui, persiste.
  document.addEventListener('blazor:navigating', arreter);
  document.addEventListener('blazor:navigated', demarrer);

  // Contenu chargé en async (catalogue, détail livre) : on lie les nouveaux éléments à l'apparition.
  var enAttente = false;
  function observerMutations() {
    if (!window.MutationObserver) {
      return;
    }
    var observateur = new MutationObserver(function (mutations) {
      var nouveau = false;
      mutations.forEach(function (mutation) {
        if (mutation.addedNodes && mutation.addedNodes.length) {
          nouveau = true;
        }
      });
      if (!nouveau || !racine.classList.contains('motion-enabled') || !ctx) {
        return;
      }
      if (enAttente) {
        return;
      }
      enAttente = true;
      window.requestAnimationFrame(function () {
        enAttente = false;
        if (!ctx) {
          return;
        }
        if (init() > 0) {
          ScrollTrigger.refresh();
        }
      });
    });
    observateur.observe(document.body, { childList: true, subtree: true });
  }

  window.addEventListener('load', function () {
    ScrollTrigger.refresh();
  });
  if (document.fonts && document.fonts.ready) {
    document.fonts.ready.then(function () {
      ScrollTrigger.refresh();
    });
  }

  demarrer();
  observerMutations();
})();
